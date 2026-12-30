using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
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
        /// <summary>The Kiln has no power socket, so its signal takes that number.</summary>
        private byte SignalSocket => (byte)(_recipe.Watts > 0f ? 3 : 2);
        private readonly Recipe _recipe;

        public Processor(Recipe recipe) { _recipe = recipe; }

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            float power = _recipe.Watts <= 0f ? 1f : memory.Working ? PowerShare(part, PowerSocket) : 0f;
            if (memory.Working)
            {
                memory.Progress += deltaTime * power / _recipe.Seconds;
                if (memory.Progress >= 1f)
                {
                    memory.Progress = 0f;
                    IStoragePart inventory = Inventory(part);
                    if (inventory != null && _recipe.TryMake(ref inventory, id => ItemMove.MaxStack(id))) part.Ship.UpdatePartState(part.PartId, inventory);
                }
            }
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            bool wasWorking = memory.Working;
            memory.Status = Plan(part, memory);
            memory.Working = memory.Status.Length == 0;
            if (!memory.Working) return;
            memory.Status = wasWorking && power <= 0.001f ? "No power"
                : (wasWorking && power < 0.99f ? "Low power, making " : "Making ") + Materials.Name(_recipe.Output) + ", " + Mathf.RoundToInt(memory.Progress * 100f) + "%";
        }

        /// <summary>Moves items in and out. Returns why the machine cannot work, or nothing when it can.</summary>
        private string Plan(ContentPart part, Memory memory)
        {
            PushOut(part, _recipe.Asset, 20, _recipe.Output);
            if (SignalOff(part, SignalSocket)) return "Turned off by signal";
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return "Not ready";
            List<Store> stores = Network.ChainedStores(Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1), part.ShipId, part.PartId);
            int stop = part.Config.GetInt("stop", 40);
            int made = ItemLogic.Count(inventory, _recipe.Output) + stores.Where(s => s.IsChest).Sum(s => ItemLogic.Count(s.State, _recipe.Output));
            if (made >= stop) return "Enough " + Materials.Name(_recipe.Output) + " (" + made + ")";

            var ship = GameRefs.Service<Ships.Services.ShipsServerTracker>()?.GetShip(part.ShipId);
            if (ship != null)
            {
                var self = new Store { Ship = ship, PartId = part.PartId, State = inventory, Asset = _recipe.Asset };
                foreach (var input in _recipe.Inputs) Fetch(self, stores, input.Id, input.Count * 3, Leave(part, input.Id));
                inventory = self.State;
            }
            uint missing = _recipe.Missing(inventory);
            if (missing != 0)
            {
                memory.Progress = 0f;
                int leave = Leave(part, missing);
                return "Needs " + Materials.Name(missing) + (leave > 0 ? " (leaving " + leave + " in the chests)" : "");
            }
            return _recipe.TryMake(ref inventory, id => ItemMove.MaxStack(id)) ? "" : "Full";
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

        private int Leave(ContentPart part, uint item) => item == _recipe.Inputs[0].Id ? part.Config.GetInt("leave", _recipe.Leave) : 0;

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Label = "Recipe", Value = string.Join(" + ", _recipe.Inputs.Select(i => i.Count + " " + Materials.Name(i.Id))) + " = " + _recipe.Made + " " + Materials.Name(_recipe.Output) });
            rows.Add(Number(part, "Stop when there are", "stop", 40, 1, 1000));
            rows.Add(Number(part, "Leave this much " + Materials.Name(_recipe.Inputs[0].Id), "leave", _recipe.Leave, 0, 1000));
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
