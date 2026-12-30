using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Items.Model;
using Players;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Cables.Power;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Interface.Model.State;
using Ships.Parts.WoodPowerGenerator;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Burns fuel from its pipes and gives far more power than the game's own generator.</summary>
    public sealed class IndustrialGenerator : Machine
    {
        public const string PartAsset = "MAIndustrialGenerator";
        public const byte OutSocket = 2, SignalSocket = 3;

        private static bool Allowed(ContentPart part, uint fuel) => !part.Config.Has("fuels") || part.Config.GetIds("fuels").Contains(fuel);

        /// <summary>The best allowed fuel inside, or 0.</summary>
        private static uint Next(ContentPart part, IStoragePart inventory)
        {
            foreach (PowerFuel fuel in PowerFuel.All)
                if (Allowed(part, fuel.Id) && ItemLogic.Count(inventory, fuel.Id) > 0) return fuel.Id;
            return 0;
        }

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            GeneratorState fire = memory.Generator;
            if (fire == null)
            {
                memory.Generator = fire = new GeneratorState { Alight = (uint)part.Config.GetInt("alight", 0), Heat = Mathf.Max(0f, part.Config.GetFloat("heat", 0f)) };
                if (PowerFuel.Of(fire.Alight) == null) fire.Heat = 0f;
            }
            var power = GameRefs.Service<PowerServerTracker>();
            float used = 0f;
            if (fire.Offer > 0f && power != null && power.TryGetGroupFromSocket(new EntityPartSocket(part.ShipId, part.PartId, OutSocket), out PowerGroupServerState group))
                used = Mathf.Clamp01(group.NormalizedGeneratorRate);
            fire.Output = fire.Offer * used;
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return;
            if (fire.Output > 0f)
            {
                IStoragePart after = inventory;
                fire.Burn(fire.Output * deltaTime, () =>
                {
                    uint fuel = Next(part, after);
                    if (fuel != 0) { ItemLogic.Remove(ref after, fuel, 1); memory.Ledger.Used(fuel, 1); }
                    return fuel;
                });
                if (!ReferenceEquals(after, inventory)) part.Ship.UpdatePartState(part.PartId, inventory = after);
            }
            bool off = SignalOff(part, SignalSocket);
            uint next = Next(part, inventory);
            fire.Offer = off ? 0f : fire.Promise(next, deltaTime);
            memory.Working = fire.Output > 1f;
            memory.Watts = 0f;
            memory.Level = used;
            if (!Every(part, memory, deltaTime, 0.5f)) return;

            fire.Save(part.Config);
            part.Config.Set("out", Mathf.RoundToInt(fire.Output));
            part.Config.Set("can", Mathf.RoundToInt(fire.Offer));
            Refuel(part);
            if (off) memory.Say(Lamp.Off, "Disabled by signal");
            else if (fire.Offer <= 0f) memory.Say(Lamp.Waiting, "Waiting for fuel" + (Network.Around(part).Count == 0 ? ". No connected item storage" : ""), "fuel");
            else if (fire.Output <= 1f) memory.Say(Lamp.Idle, "Ready, nothing needs power");
            else memory.Say(Lamp.Running, "Giving " + Kilo(fire.Output) + " of " + Kilo(fire.Offer) + " from " + Materials.Name(fire.Heat > 0f ? fire.Alight : next).ToLowerInvariant());
        }

        internal static string Kilo(float watts) => watts < 1000f ? watts.ToString("0") + " W" : (watts / 1000f).ToString("0.0") + " kW";

        private static void Refuel(ContentPart part)
        {
            Store self = Store.Self(part, PartAsset);
            List<Store> stores = Network.Around(part);
            if (self == null || stores.Count == 0) return;
            int keep = part.Config.GetInt("keep", 20);
            foreach (PowerFuel fuel in PowerFuel.All)
            {
                if (!Allowed(part, fuel.Id)) continue;
                Processor.Fetch(self, stores, fuel.Id, keep, part.Config.GetInt("leave", 0));
                // Only the best fuel there is, so the others stay for whatever else needs them.
                if (self.Count(fuel.Id) > 0) return;
            }
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            IStoragePart inventory = Contents(part);
            float stored = part.Config.GetFloat("heat", 0f), output = part.Config.GetInt("out", 0);
            rows.Add(Line("Giving", Kilo(output) + " of " + Kilo(part.Config.GetInt("can", 0))));
            if (inventory != null) stored += PowerFuel.All.Where(f => Allowed(part, f.Id)).Sum(f => f.Joules * ItemLogic.Count(inventory, f.Id));
            rows.Add(Line("Fuel inside lasts", output <= 0f ? "not in use" : Time(stored / output)));
            rows.Add(new ConfigRow { Section = "Fuel, best first" });
            uint[] fuels = PowerFuel.All.Select(f => f.Id).Where(id => id != Goods.Coal || Materials.HasCoal).ToArray();
            rows.Add(Picker(fuels, id => Allowed(part, id), id =>
            {
                List<uint> chosen = fuels.Where(f => Allowed(part, f)).ToList();
                if (!chosen.Remove(id)) chosen.Add(id);
                part.Config.SetIds("fuels", chosen);
            }, "Burns"));
            foreach (uint id in fuels) rows.Add(Line(Materials.Name(id), Kilo(PowerFuel.Of(id).Watts) + " for " + PowerFuel.Of(id).Seconds.ToString("0.#") + " s"));
            rows.Add(Number(part, "Keep inside", "keep", 20, 1, 100));
            rows.Add(Number(part, "Leave in the chests", "leave", 0, 0, 9000));
        }

        internal static string Time(float seconds) => seconds < 90f ? seconds.ToString("0") + " seconds" : seconds < 5400f ? (seconds / 60f).ToString("0") + " minutes" : (seconds / 3600f).ToString("0.0") + " hours";
    }

    internal static class GeneratorSaving
    {
        public static void Save(this GeneratorState fire, PartConfig config)
        {
            config.Set("alight", (int)fire.Alight);
            config.Set("heat", fire.Heat);
        }
    }

    [HarmonyPatch(typeof(PowerGeneratorUpdaters), nameof(PowerGeneratorUpdaters.WriteProductionCapacity))]
    internal static class IndustrialPower
    {
        private static void Postfix(IShipStateWrite ____ship, PowerServerTracker ____power, float deltaTime)
        {
            foreach (KeyValuePair<ushort, Memory> machine in Machines.On(____ship.Id))
            {
                GeneratorState fire = machine.Value.Generator;
                if (fire == null || fire.Offer <= 0f) continue;
                if (____power.TryGetGroupFromSocket(new EntityPartSocket(____ship.Id, machine.Key, IndustrialGenerator.OutSocket), out PowerGroupServerState group))
                    group.TotalPowerProductionCapacity += fire.Offer * deltaTime;
            }
        }
    }

    /// <summary>Keeps 2,000 of one material.</summary>
    public sealed class StorageSilo : Machine
    {
        public const string PartAsset = "MAStorageSilo";
        /// <summary>The game saves a slot's number in one byte, so ten slots of 200 fit as they are.</summary>
        public const int PerSlot = 200, Capacity = 2000;
        internal const string ByHand = "By hand";

        public static bool Accepts(PartConfig config, IStoragePart state, uint item)
        {
            uint set = (uint)config.GetInt("item", 0);
            if (set != 0 && set != item) return false;
            for (byte i = 0; i < state.SlotCount; i++)
            {
                InventorySlot slot = state.GetSlot(i);
                if (slot.HasItem && slot.Quantity > 0) return slot.ItemId == item;
            }
            return true;
        }

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            Store self = Store.Self(part, PartAsset);
            if (self == null) return;
            uint held = ItemLogic.Kinds(self.State).FirstOrDefault(), set = (uint)part.Config.GetInt("item", 0);
            uint item = held != 0 ? held : set;
            memory.Working = false;
            if (item != 0 && part.Config.GetInt("collect", 0) == 1 && self.Accepts(item))
            {
                int left = 40;
                foreach (Store chest in Network.Around(part))
                {
                    if (left <= 0) break;
                    if (chest.IsChest && chest.Silo == null) left -= Network.Move(chest, self, item, left);
                }
                memory.Working = left < 40;
            }
            int count = item == 0 ? 0 : self.Count(item);
            memory.Level = count / (float)Capacity;
            if (count == 0) memory.Say(Lamp.Idle, set == 0 ? "Empty, takes the first material it gets" : "Empty, waiting for " + Materials.Name(set).ToLowerInvariant());
            else if (set != 0 && held != set) memory.Say(Lamp.Blocked, "Still holds " + Materials.Name(held).ToLowerInvariant() + ". Empty it to store " + Materials.Name(set).ToLowerInvariant(), "wrong material");
            else memory.Say(count >= Capacity ? Lamp.Blocked : Lamp.Running, Materials.Name(item) + ": " + count + " of " + Capacity + (count >= Capacity ? ", full" : ""), count >= Capacity ? "silo full" : "");
        }

        /// <summary>Hands items to the player at the silo, or takes them. The host does both sides, so nothing is made or lost.</summary>
        public override void OnAction(ContentPart part, TrackedPlayerServer player, string action)
        {
            IStoragePart state = Inventory(part);
            if (state == null || player == null) return;
            uint item = ItemLogic.Kinds(state).FirstOrDefault();
            if (action == "take" || action == "takeall")
            {
                int most = Math.Min(ItemLogic.Count(state, item), action == "take" ? ItemMove.MaxStack(item) : Capacity);
                while (most > 0)
                {
                    int given = Hands.Give(player, item, Math.Min(most, ItemMove.MaxStack(item)));
                    if (given <= 0) break;
                    ItemLogic.Remove(ref state, item, given);
                    most -= given;
                }
                part.Ship.UpdatePartState(part.PartId, state);
            }
            else if (action == "put")
            {
                if (item == 0) item = (uint)part.Config.GetInt("item", 0);
                if (item == 0 || !Accepts(part.Config, state, item)) return;
                int carried = Hands.Carries(player, item), added = ItemLogic.Add(ref state, item, carried, PerSlot);
                if (added <= 0) return;
                Hands.Take(player, item, added);
                part.Ship.UpdatePartState(part.PartId, state);
            }
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Label = ByHand, Choices = new[] { "Take a stack", "Take all", "Put in" }, OnChoose = i => ContentActions.Send(part, i == 0 ? "take" : i == 1 ? "takeall" : "put") });
            rows.Add(new ConfigRow { Section = "Store only" });
            uint set = (uint)part.Config.GetInt("item", 0);
            rows.Add(Picker(Materials.Known, id => id == set, id => part.Config.Set("item", (int)(id == set ? 0 : id)), set == 0 ? "First that arrives" : Materials.Name(set)));
            rows.Add(Pick(part, "Collect from chests", "collect", 0, "No", "Yes"));
            rows.Add(new ConfigRow { Note = "A silo must be empty before it can be taken down." });
        }
    }

    /// <summary>Moves items between a player's pockets and a machine, on the host.</summary>
    internal static class Hands
    {
        private static readonly System.Reflection.FieldInfo Operations = AccessTools.Field(typeof(TrackedPlayerServer), "_inventoryOperations");
        private static readonly System.Reflection.FieldInfo Reader = AccessTools.Field(typeof(TrackedPlayerServer), "_networkInventoryReader");

        /// <summary>Returns how many the player had room for.</summary>
        public static int Give(TrackedPlayerServer player, uint item, int count)
            => count <= 0 ? 0 : ((Players.Network.Services.PlayerNetworkInventoryOperations)Operations.GetValue(player)).ServerAddItem(new ItemDrop { ItemId = item, Quantity = (byte)Math.Min(count, 255) });

        public static int Carries(TrackedPlayerServer player, uint item) => ((Players.Inventory.PlayerNetworkInventoryReader)Reader.GetValue(player)).GetItemQuantity(item);

        public static void Take(TrackedPlayerServer player, uint item, int count)
        {
            for (; count > 0; count -= 200) player.RemoveItemsFromInventory(new[] { new ItemDrop { ItemId = item, Quantity = (byte)Math.Min(count, 200) } });
        }
    }

    /// <summary>Takes from IN and fills PRIMARY and SECONDARY by a rule the player picks.</summary>
    public sealed class PrioritySplitter : Machine
    {
        public const string PartAsset = "MAPrioritySplitter";
        private const int PerStep = 10;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            memory.Working = false;
            var input = Network.Group(part.ShipId, part.PartId, 0);
            var first = Network.Group(part.ShipId, part.PartId, 1);
            var second = Network.Group(part.ShipId, part.PartId, 2);
            if (input == null) { memory.Say(Lamp.Idle, "Nothing connected to IN"); return; }
            if (first == null && second == null) { memory.Say(Lamp.Idle, "Nothing connected to PRIMARY or SECONDARY"); return; }
            if (input.Id == first?.Id || input.Id == second?.Id) { memory.Say(Lamp.Blocked, "IN is joined to an output", "wrong pipes"); return; }

            List<Store> sources = Network.ChainedStores(input, part.ShipId, part.PartId);
            List<Store> primary = Without(Network.ChainedStores(first, part.ShipId, part.PartId), sources), secondary = Without(Network.ChainedStores(second, part.ShipId, part.PartId), sources);
            List<uint> filter = part.Config.GetIds("filter");
            var mode = (SplitMode)part.Config.GetInt("mode", 0);
            int reserve = part.Config.GetInt("reserve", 100), left = PerStep;
            bool stuck = false;
            foreach (Store source in sources)
            {
                foreach (uint item in ItemLogic.Kinds(source.State))
                {
                    if (left <= 0) break;
                    if (!source.CanTake(item) || filter.Count > 0 && !filter.Contains(item)) continue;
                    int there = primary.Sum(s => s.IsProducer ? 0 : s.Count(item)), available = Math.Min(left, source.Count(item));
                    Splitting.Plan(mode, available, there, reserve, memory.On, out int toFirst, out bool restToSecond);
                    int moved = toFirst > 0 ? Network.Deliver(source, primary, item, toFirst) : 0;
                    if (restToSecond && moved < available)
                        moved += Network.Deliver(source, secondary, item, mode == SplitMode.Alternate ? available - toFirst : available - moved);
                    // An odd item goes to the other side next time.
                    if (mode == SplitMode.Alternate && available % 2 == 1) memory.On = !memory.On;
                    left -= moved;
                    stuck |= moved == 0;
                }
            }
            memory.Working = left < PerStep;
            if (memory.Working) memory.Say(Lamp.Running, "Splitting");
            else if (stuck) memory.Say(Lamp.Blocked, "Outputs are full", "output full");
            else memory.Say(Lamp.Idle, "Waiting for items");
        }

        private static List<Store> Without(List<Store> stores, List<Store> sources)
        {
            stores.RemoveAll(m => sources.Any(s => ReferenceEquals(s.Part, m.Part)));
            return stores;
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Pick(part, "Rule", "mode", 0, "Primary first", "Take turns", "Overflow"));
            int mode = part.Config.GetInt("mode", 0);
            rows.Add(new ConfigRow { Note = mode == 0 ? "SECONDARY only gets what PRIMARY has no room for." : mode == 1 ? "Both sides get the same amount." : "PRIMARY is kept at the reserve. Everything above it goes to SECONDARY." });
            if (mode == 2) rows.Add(Number(part, "Reserve in PRIMARY", "reserve", 100, 0, 9000));
            rows.Add(new ConfigRow { Section = "Only these (none picked = everything)" });
            rows.Add(Picker(Materials.Known, id => part.Config.GetIds("filter").Contains(id), id =>
            {
                List<uint> filter = part.Config.GetIds("filter");
                if (!filter.Remove(id)) filter.Add(id);
                part.Config.SetIds("filter", filter);
            }, "Materials"));
        }
    }
}
