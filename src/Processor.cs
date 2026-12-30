using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
using Research;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Cables;
using Ships.Cables.Power;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Interface.Model.Parts.State;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Takes ingredients from its pipes, turns them into something better, and sends that back out.</summary>
    public sealed class Processor : Machine
    {
        public const byte PowerSocket = 2;
        private readonly string _asset;

        public Processor(string asset) { _asset = asset; }

        private Recipe Chosen(ContentPart part) => Recipe.Chosen(_asset, (uint)part.Config.GetInt("make", 0));

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            Recipe recipe = Chosen(part);
            if (memory.Making != recipe.Output)
            {
                memory.Making = recipe.Output;
                memory.Progress = 0f;
                memory.Working = false;
            }
            float power = recipe.Watts <= 0f ? 1f : memory.Working ? PowerShare(part, PowerSocket) : 0f;
            if (memory.Working)
            {
                memory.Progress += deltaTime * power / recipe.Seconds;
                if (memory.Progress >= 1f)
                {
                    memory.Progress = 0f;
                    IStoragePart inventory = Inventory(part);
                    if (inventory != null && recipe.TryMake(ref inventory, id => ItemMove.MaxStack(id))) part.Ship.UpdatePartState(part.PartId, inventory);
                }
            }
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            bool wasWorking = memory.Working;
            memory.Status = Plan(part, memory, recipe);
            memory.Working = memory.Status.Length == 0;
            if (!memory.Working) return;
            memory.Status = wasWorking && power <= 0.001f ? "No power"
                : (wasWorking && power < 0.99f ? "Low power, making " : "Making ") + Materials.Name(recipe.Output) + ", " + Mathf.RoundToInt(memory.Progress * 100f) + "%";
        }

        /// <summary>Moves items in and out. Returns why the machine cannot work, or nothing when it can.</summary>
        private string Plan(ContentPart part, Memory memory, Recipe recipe)
        {
            // Also clears out what was left over from making something else.
            PushOut(part, recipe.Asset, 20, item => !recipe.Uses(item));
            if (!Researched(recipe)) return "Research " + Materials.Name(recipe.Output) + " first";
            // The Kiln has no power socket, so its signal takes that number.
            if (SignalOff(part, (byte)(recipe.Watts > 0f ? 3 : 2))) return "Turned off by signal";
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return "Not ready";
            List<Store> stores = Network.ChainedStores(Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1), part.ShipId, part.PartId);
            int stop = part.Config.GetInt(recipe.Key("stop"), recipe.Stop);
            int made = ItemLogic.Count(inventory, recipe.Output) + stores.Where(s => s.IsChest).Sum(s => ItemLogic.Count(s.State, recipe.Output));
            if (made >= stop) return "Enough " + Materials.Name(recipe.Output) + " (" + made + ")";

            var ship = GameRefs.Service<Ships.Services.ShipsServerTracker>()?.GetShip(part.ShipId);
            if (ship != null)
            {
                var self = new Store { Ship = ship, PartId = part.PartId, State = inventory, Asset = recipe.Asset };
                foreach (var input in recipe.Inputs) Fetch(self, stores, input.Id, input.Count * recipe.Ready, Leave(part, recipe, input.Id));
                inventory = self.State;
            }
            uint missing = recipe.Missing(inventory);
            if (missing != 0)
            {
                memory.Progress = 0f;
                int leave = Leave(part, recipe, missing);
                return "Needs " + Materials.Name(missing) + (leave > 0 ? " (leaving " + leave + " in the chests)" : "");
            }
            return recipe.TryMake(ref inventory, id => ItemMove.MaxStack(id)) ? "" : "Full";
        }

        private static void Fetch(Store self, List<Store> stores, uint item, int want, int leave)
        {
            int need = want - ItemLogic.Count(self.State, item);
            if (need <= 0) return;
            int spare = stores.Where(s => s.IsChest).Sum(s => ItemLogic.Count(s.State, item)) - leave;
            foreach (Store source in stores)
            {
                if (need <= 0) return;
                if (!source.CanTake(item)) continue;
                // What a saw or another machine has just made is free to take. Chests keep their reserve.
                int moved = Network.Move(source, self, item, source.IsChest ? Math.Min(need, Math.Max(0, spare)) : need);
                if (source.IsChest) spare -= moved;
                need -= moved;
            }
        }

        private static int Leave(ContentPart part, Recipe recipe, uint item) => item == recipe.Inputs[0].Id ? part.Config.GetInt(recipe.Key("leave"), recipe.Leave) : 0;

        private static ResearchNetworkedState _research;
        private static bool Researched(Recipe recipe)
        {
            if (recipe.Research == 0) return true;
            if (_research == null) _research = UnityEngine.Object.FindFirstObjectByType<ResearchNetworkedState>();
            return _research != null && _research.IsResearched(recipe.Research);
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            Recipe recipe = Chosen(part);
            // Things that still need research are left out, so the menu never offers what cannot be made.
            Recipe[] choices = Recipe.Choices(_asset).Where(r => r == recipe || Researched(r)).ToArray();
            if (choices.Length > 1)
            {
                rows.Add(new ConfigRow { Section = "Make" });
                rows.Add(new ConfigRow { Value = Materials.Name(recipe.Output), Choices = choices.Select(r => Materials.Name(r.Output)).ToArray(), OnChoose = i => part.Config.Set("make", (int)choices[i].Output) });
            }
            rows.Add(new ConfigRow { Section = "Recipe" });
            rows.Add(new ConfigRow { Value = string.Join(" + ", recipe.Inputs.Select(i => i.Count + " " + Materials.Name(i.Id))) + " = " + recipe.Made + " " + Materials.Name(recipe.Output) });
            rows.Add(Number(part, "Stop when there are", recipe.Key("stop"), recipe.Stop, 1, 1000));
            rows.Add(Number(part, "Leave this much " + Materials.Name(recipe.Inputs[0].Id), recipe.Key("leave"), recipe.Leave, 0, 1000));
        }
    }

    /// <summary>Tops up the game's own machines from chests, saws and processing machines.</summary>
    internal static class Supply
    {
        /// <summary>What a machine runs on when it does not burn fuel.</summary>
        public static uint Basic(Store machine) => machine.State is ElectrolyzerState ? Materials.Ice : Materials.Wood;
        public static bool BurnsFuel(Store machine) => machine.State is WoodThrusterState || machine.State is WoodPowerGeneratorState;

        /// <summary>Returns true when the machine is still short of what it wants. moved counts what went in.</summary>
        public static bool Stock(Store machine, List<Store> sources, int keep, Func<uint, bool> allowed, out int moved)
        {
            moved = 0;
            uint item = Basic(machine);
            if (BurnsFuel(machine))
            {
                InventorySlot slot = machine.State.GetSlot(0);
                uint holding = slot.HasItem && slot.Quantity > 0 ? slot.ItemId : 0;
                item = Fuel.Choose(holding, machine.Asset == Burners.BlastAsset, allowed, id => sources.Any(s => s.CanTake(id) && ItemLogic.Count(s.State, id) > 0));
                if (item == 0) return holding == 0 || slot.Quantity < keep / 2;
            }
            int need = keep - ItemLogic.Count(machine.State, item);
            foreach (Store source in sources)
            {
                if (need <= 0) break;
                if (!source.CanTake(item)) continue;
                int now = Network.Move(source, machine, item, need);
                need -= now;
                moved += now;
            }
            return need > 0;
        }
    }
}
