using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
using Research;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Takes ingredients from its pipes, turns them into something better, and sends that back out.</summary>
    public sealed class Processor : Machine
    {
        public const byte PowerSocket = 2;
        private readonly string _asset;
        private readonly Kind _kind;

        public Processor(string asset) { _asset = asset; _kind = Kind.Of(asset); }

        private Recipe Chosen(ContentPart part) => Recipe.Chosen(_asset, (uint)part.Config.GetInt("make", 0));

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            Recipe recipe = Chosen(part);
            if (!memory.Loaded)
            {
                memory.Loaded = true;
                Tanks.Load(part, memory);
            }
            if (memory.Making != recipe.Choice)
            {
                memory.Making = recipe.Choice;
                memory.Progress = 0f;
                memory.Working = false;
            }
            memory.Watts = _kind.WattsFor(recipe);
            float power = memory.Watts <= 0f ? 1f : memory.Working ? PowerShare(part, PowerSocket) : 0f;
            memory.Share = power;
            if (memory.Working)
            {
                memory.Progress += deltaTime * power / _kind.SecondsFor(recipe);
                if (memory.Progress >= 1f)
                {
                    IStoragePart inventory = Inventory(part);
                    if (inventory != null && Make(part, memory, recipe, ref inventory)) memory.Progress -= 1f;
                    else { memory.Progress = 0f; memory.Working = false; }
                    // Out of ingredients: wait for the next delivery instead of running on empty.
                    if (inventory == null || recipe.Missing(inventory) != 0) { memory.Progress = 0f; memory.Working = false; }
                }
            }
            if (recipe.Fluids.Length > 0) Tanks.Drain(part, memory, recipe, _kind, deltaTime);
            memory.Level = memory.Working ? Mathf.Clamp01(memory.Progress) : 0f;
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            bool wasWorking = memory.Working;
            Tanks.Save(part, memory);
            memory.Working = Plan(part, memory, recipe);
            part.Config.Set("got", Mathf.RoundToInt(memory.Watts * power));
            part.Config.Set("done", memory.Working ? Mathf.RoundToInt(memory.Progress * 100f) : 0);
            if (!memory.Working) return;
            string making = "Making " + Product(recipe);
            if (wasWorking && power < 0.99f)
                memory.Say(power <= 0.05f ? Lamp.NoPower : Lamp.Running, "Requires another " + Mathf.CeilToInt(memory.Watts * (1f - power)) + " W" + (power > 0.05f ? ", " + making.ToLowerInvariant() + " slowly" : ""), "power");
            else memory.Say(Lamp.Running, making + ", " + Mathf.RoundToInt(memory.Progress * 100f) + "%");
        }

        private static string Product(Recipe recipe)
            => recipe.Output != 0 ? Materials.Name(recipe.Output) : string.Join(" and ", recipe.Fluids.Select(f => Materials.Name(f.Id)));

        private bool Make(ContentPart part, Memory memory, Recipe recipe, ref IStoragePart inventory)
        {
            bool[] discard = Tanks.Discards(part, recipe);
            if (recipe.Fluids.Length > 0 && recipe.Blocked(memory.Tanks, _kind, discard) >= 0) return false;
            if (!recipe.TryMake(ref inventory, id => ItemMove.MaxStack(id))) return false;
            recipe.Pour(memory.Tanks, _kind, discard);
            part.Ship.UpdatePartState(part.PartId, inventory);
            foreach (var input in recipe.Inputs) memory.Ledger.Used(input.Id, input.Count);
            memory.Ledger.Made(recipe.Output, recipe.Made);
            foreach (FluidOut fluid in recipe.Fluids) memory.Ledger.Made(fluid.Id, fluid.Amount);
            return true;
        }

        /// <summary>Moves items in and out. Returns true when the machine can work, or says why it cannot.</summary>
        private bool Plan(ContentPart part, Memory memory, Recipe recipe)
        {
            // Also clears out what was left over from making something else.
            PushOut(part, _asset, 40, item => !recipe.Uses(item));
            if (!Researched(recipe)) return Stop(memory, Lamp.Idle, "Research " + Product(recipe) + " first");
            // The Kiln has no power socket, so its signal takes that number.
            if (SignalOff(part, (byte)(memory.Watts > 0f ? 3 : 2))) return Stop(memory, Lamp.Off, "Disabled by signal");
            Store self = Store.Self(part, _asset);
            if (self == null) return Stop(memory, Lamp.Idle, "Starting");
            List<Store> stores = Network.Around(part);
            if (recipe.Output != 0)
            {
                int stop = part.Config.GetInt(recipe.Key("stop"), recipe.Stop);
                int made = self.Count(recipe.Output) + stores.Where(s => s.IsChest).Sum(s => s.Count(recipe.Output));
                if (made >= stop) return Stop(memory, Lamp.Idle, "Production target reached (" + made + ")");
            }
            for (int i = 0; i < recipe.Fluids.Length; i++)
            {
                int stop = part.Config.GetInt("stopf" + i, 0);
                if (stop > 0 && Tanks.Stored(part, recipe.Fluids[i]) >= stop) return Stop(memory, Lamp.Idle, "Production target reached (" + stop + " " + Materials.Name(recipe.Fluids[i].Id) + ")");
            }

            foreach (var input in recipe.Inputs) Fetch(self, stores, input.Id, input.Count * _kind.Rounds(recipe), Leave(part, recipe, input.Id));
            IStoragePart inventory = self.State;
            uint missing = recipe.Missing(inventory);
            if (missing != 0)
            {
                memory.Progress = 0f;
                int leave = Leave(part, recipe, missing), needed = recipe.Needs(missing);
                string text = "Waiting for " + (recipe.Fluids.Length > 0 ? Materials.Name(missing).ToLowerInvariant() : Materials.Amount(needed - ItemLogic.Count(inventory, missing), missing));
                if (stores.Count == 0) text += ". No connected item storage";
                else if (leave > 0 && stores.Any(s => s.IsChest && s.Count(missing) > 0)) text += " (leaving " + leave + " in the chests)";
                return Stop(memory, Lamp.Waiting, text, Materials.Name(missing).ToLowerInvariant());
            }
            if (recipe.Fluids.Length > 0)
            {
                int blocked = recipe.Blocked(memory.Tanks, _kind, Tanks.Discards(part, recipe));
                if (blocked >= 0) return Stop(memory, Lamp.Blocked, Tanks.Problem(part, recipe.Fluids[blocked]), Materials.Name(recipe.Fluids[blocked].Id).ToLowerInvariant() + " output full");
            }
            return recipe.TryMake(ref inventory, id => ItemMove.MaxStack(id)) || Stop(memory, Lamp.Blocked, "Output storage full", "output full");
        }

        private static bool Stop(Memory memory, Lamp lamp, string why, string trouble = "")
        {
            memory.Say(lamp, why, trouble);
            return false;
        }

        internal static void Fetch(Store self, List<Store> stores, uint item, int want, int leave)
        {
            int need = want - self.Count(item);
            if (need <= 0) return;
            int spare = stores.Where(s => s.IsChest).Sum(s => s.Count(item)) - leave;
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
            float watts = _kind.WattsFor(recipe), seconds = _kind.SecondsFor(recipe);
            rows.Add(Line("Progress", part.Config.GetInt("done", 0) + "%"));
            if (watts > 0f) rows.Add(Line("Power", part.Config.GetInt("got", 0) + " of " + watts.ToString("0") + " W"));
            // Things that still need research are left out, so the menu never offers what cannot be made.
            Recipe[] choices = Recipe.Choices(_asset).Where(r => r == recipe || Researched(r) && r.Inputs.All(i => i.Id != Goods.Coal || Materials.HasCoal)).ToArray();
            if (choices.Length > 1)
            {
                rows.Add(new ConfigRow { Section = "Make" });
                rows.Add(recipe.Output != 0
                    ? Picker(choices.Select(r => r.Output), id => id == recipe.Output, id => part.Config.Set("make", (int)id), Product(recipe))
                    : Picker(choices.Select(r => r.Choice), id => id == recipe.Choice, id => part.Config.Set("make", (int)id), "From " + Materials.Name(recipe.Choice)));
            }
            rows.Add(new ConfigRow { Section = "Recipe" });
            IStoragePart inventory = Contents(part);
            foreach (var input in recipe.Inputs)
                rows.Add(Line(Materials.Amount(input.Count, input.Id), (inventory == null ? 0 : ItemLogic.Count(inventory, input.Id)) + " here"));
            if (recipe.Output != 0) rows.Add(Line("Makes " + Materials.Amount(recipe.Made, recipe.Output), (recipe.Made * 60f / seconds).ToString("0.#") + " per minute"));
            foreach (FluidOut fluid in recipe.Fluids) rows.Add(Line("Makes " + fluid.Amount.ToString("0.##") + " " + Materials.Name(fluid.Id), (fluid.Amount * 60f / seconds).ToString("0.#") + " per minute"));
            rows.Add(Line("Takes", seconds.ToString("0.##") + " seconds"));
            if (recipe.Output != 0) rows.Add(Number(part, "Stop when there are", recipe.Key("stop"), recipe.Stop, 1, 9000));
            rows.Add(Number(part, "Leave this much " + Materials.Name(recipe.Inputs[0].Id), recipe.Key("leave"), recipe.Leave, 0, 9000));
            for (int i = 0; i < recipe.Fluids.Length; i++)
            {
                string name = Materials.Name(recipe.Fluids[i].Id);
                rows.Add(new ConfigRow { Section = name + " output" });
                rows.Add(Line("Waiting inside", part.Config.GetFloat("tank" + i, 0f).ToString("0.0") + " of " + _kind.Tank(recipe.Fluids[i]).ToString("0.#")));
                rows.Add(Number(part, "Stop when tanks hold (0 = never)", "stopf" + i, 0, 0, 9000));
                if (recipe.Fluids.Length > 1) rows.Add(Pick(part, "When " + name + " is full", "discard" + i, 0, "Pause", "Throw it away"));
            }
        }
    }

    /// <summary>The small tanks inside a machine that makes fluids. Pipes hold almost nothing, so a round is let out bit by bit.</summary>
    internal static class Tanks
    {
        public static void Load(ContentPart part, Memory memory)
        {
            memory.Tanks = new float[2];
            for (int i = 0; i < 2; i++) memory.Tanks[i] = Mathf.Clamp(part.Config.GetFloat("tank" + i, 0f), 0f, 1000f);
        }

        /// <summary>Written back every time, because a menu a joined player had open sends old numbers along.</summary>
        public static void Save(ContentPart part, Memory memory)
        {
            if (memory.Tanks == null) return;
            for (int i = 0; i < 2; i++)
                if (memory.Tanks[i] > 0f || part.Config.Has("tank" + i)) part.Config.Set("tank" + i, memory.Tanks[i]);
        }

        public static bool[] Discards(ContentPart part, Recipe recipe)
        {
            var discard = new bool[recipe.Fluids.Length];
            if (discard.Length > 1) for (int i = 0; i < discard.Length; i++) discard[i] = part.Config.GetInt("discard" + i, 0) == 1;
            return discard;
        }

        public static void Drain(ContentPart part, Memory memory, Recipe recipe, Kind kind, float deltaTime)
        {
            for (int i = 0; i < recipe.Fluids.Length; i++)
            {
                FluidOut fluid = recipe.Fluids[i];
                if (memory.Tanks[i] <= 0f || !Pipes.TryGet(part, fluid.Socket, out var group)) continue;
                // Twice as fast as it is made, so the tank empties, but evenly enough that a thruster never waits for the next round.
                float most = 2f * fluid.Amount / kind.SecondsFor(recipe) * deltaTime;
                memory.Tanks[i] -= Pipes.Add(group, fluid.Id, Math.Min(memory.Tanks[i], most));
            }
        }

        public static float Stored(ContentPart part, FluidOut fluid) => Pipes.TryGet(part, fluid.Socket, out var group) && group.FluidItemId == fluid.Id ? group.Available : 0f;

        public static string Problem(ContentPart part, FluidOut fluid)
        {
            string name = Materials.Name(fluid.Id);
            if (!Pipes.TryGet(part, fluid.Socket, out var group)) return "Nothing connected to the " + name.ToLowerInvariant() + " output";
            return group.FluidItemId != 0 && group.FluidItemId != fluid.Id ? name + " output has " + Materials.Name(group.FluidItemId).ToLowerInvariant() + " in it" : name + " output blocked, storage full";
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
                item = Fuel.Choose(holding, machine.Asset == Burners.BlastAsset, allowed, id => sources.Any(s => s.CanTake(id) && s.Count(id) > 0));
                if (item == 0) return holding == 0 || slot.Quantity < keep / 2;
            }
            int need = keep - machine.Count(item);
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
