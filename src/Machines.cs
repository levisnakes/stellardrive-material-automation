using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using UnityEngine;
using PartKey = System.ValueTuple<uint, ushort>;

namespace MaterialAutomation
{
    /// <summary>What a machine remembers while the world is open.</summary>
    internal sealed class Memory
    {
        public float Timer;
        public float Progress;
        public uint Making;
        public bool Full;
        public bool Working;
        public bool On;
        public bool Loaded;
        public string Status = "";
        public IReadOnlyList<Rock> Rocks = Array.Empty<Rock>();
        public float RockTimer;
        public TurretState Turret;
    }

    internal static class Machines
    {
        private static readonly Dictionary<PartKey, Memory> All = new Dictionary<PartKey, Memory>();

        public static Memory Of(ContentPart part)
        {
            var key = (part.ShipId, part.PartId);
            if (!All.TryGetValue(key, out Memory memory)) All[key] = memory = new Memory();
            return memory;
        }

        public static bool TryGet(uint ship, ushort part, out Memory memory) => All.TryGetValue((ship, part), out memory);
        public static void Forget(uint ship, ushort part) => All.Remove((ship, part));
        public static void Clear() => All.Clear();
    }

    public abstract class Machine : PartBehaviour
    {
        public override void OnPartRemoved(uint shipId, ushort partId) => Machines.Forget(shipId, partId);

        public override string Status(ContentPart part)
            => Machines.TryGet(part.ShipId, part.PartId, out Memory memory) ? memory.Status : "";

        private protected static bool Every(ContentPart part, Memory memory, float deltaTime, float seconds)
        {
            memory.Timer += deltaTime;
            if (memory.Timer < seconds) return false;
            memory.Timer = 0f;
            // Players who join only get a part's settings from the host, so the status travels with them.
            if (memory.Status.Length > 0) part.Config.Set("status", memory.Status);
            return true;
        }

        /// <summary>The part's own inventory as it is right now.</summary>
        protected static IStoragePart Inventory(ContentPart part)
            => part.Ship.TryGetStatefulPart(part.PartId, out StatefulPart live) ? live.State as IStoragePart : null;

        /// <summary>How much of the power it asks for a machine is getting, from 0 to 1.</summary>
        protected static float PowerShare(ContentPart part, byte socket)
        {
            var power = GameRefs.Service<Ships.Cables.Power.PowerServerTracker>();
            return power != null && power.TryGetGroupFromSocket(new EntityPartSocket(part.ShipId, part.PartId, socket), out Ships.Cables.Power.PowerGroupServerState state)
                ? Mathf.Clamp01(state.NormalizedConsumerRate) : 0f;
        }

        /// <summary>True when a cable is on the signal socket and its value is 0.</summary>
        protected static bool SignalOff(ContentPart part, byte socket)
        {
            var connections = GameRefs.Service<Ships.Cables.ConnectionsServerTracker>();
            var signal = new EntityPartSocket(part.ShipId, part.PartId, socket);
            return connections != null && connections.TryGetSignalConnectionGroupWithSocket(signal, out _) && Math.Abs(connections.GetSocketSignalValue(signal)) < 0.001;
        }

        protected static void AddStatus(ContentPart part, List<ConfigRow> rows)
        {
            string status = Machines.TryGet(part.ShipId, part.PartId, out Memory memory) && memory.Status.Length > 0
                ? memory.Status : part.Config.GetString("status", "");
            if (status.Length > 0) rows.Add(new ConfigRow { Label = "Status", Value = status });
        }

        protected static ConfigRow Number(ContentPart part, string label, string key, int fallback, int min, int max)
        {
            int[] steps = { -10, -1, 1, 10 };
            return new ConfigRow
            {
                // Menus beside an inventory leave out the value of a row that has buttons, so there it goes in the label.
                Label = part.Def != null && part.Def.Menu == "config" ? label + ": " + part.Config.GetInt(key, fallback) : label,
                Value = part.Config.GetInt(key, fallback).ToString(),
                Choices = new[] { "-10", "-1", "+1", "+10" },
                OnChoose = i => part.Config.Set(key, Mathf.Clamp(part.Config.GetInt(key, fallback) + steps[i], min, max))
            };
        }

        protected static ConfigRow Picker(IEnumerable<uint> items, Func<uint, bool> chosen, Action<uint> click, string label = null)
        {
            return new ConfigRow
            {
                Label = label,
                Icons = items.Select(id => new ConfigIcon
                {
                    Name = Materials.Name(id),
                    Image = ItemCatalog.Thumbnail(id),
                    State = chosen(id) ? 1 : 0,
                    OnClick = () => click(id)
                }).ToList()
            };
        }

        /// <summary>Pushes a machine's finished items into the chests on its pipes.</summary>
        protected static void PushOut(ContentPart part, string asset, int perItem, Func<uint, bool> which = null)
        {
            var group = Network.Group(part.ShipId, part.PartId, 0);
            if (group == null) group = Network.Group(part.ShipId, part.PartId, 1);
            IStoragePart inventory = Inventory(part);
            if (group == null || inventory == null) return;
            List<uint> kinds = ItemLogic.Kinds(inventory);
            if (which != null) kinds.RemoveAll(k => !which(k));
            if (kinds.Count == 0) return;
            List<Store> stores = Network.ChainedStores(group, part.ShipId, part.PartId);
            var ship = GameRefs.Service<Ships.Services.ShipsServerTracker>()?.GetShip(part.ShipId);
            if (ship == null || stores.Count == 0) return;
            var self = new Store { Ship = ship, PartId = part.PartId, State = inventory, Asset = asset };
            foreach (uint item in kinds)
                Network.SendToChests(self, stores, item, perItem);
        }
    }

    /// <summary>Keeps fuel and ice stocked in every machine on its pipes, using the chests on the same pipes.</summary>
    public sealed class Feeder : Machine
    {
        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(part, memory, deltaTime, 1f)) return;
            memory.Working = false;
            List<Store> stores = Network.ChainedStores(Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1), part.ShipId, part.PartId);
            int keep = part.Config.GetInt("keep", 10);
            bool anyMachine = false, short_ = false;
            foreach (Store machine in stores)
            {
                if (!machine.IsMachine) continue;
                anyMachine = true;
                string key = FuelKey(machine);
                short_ |= Supply.Stock(machine, stores, keep, id => Allowed(part, key, id), out int moved);
                memory.Working |= moved > 0;
            }
            memory.Status = !anyMachine ? "No machines connected" : short_ ? "Needs more fuel or ice" : "All machines stocked";
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Number(part, "Keep in each machine", "keep", 10, 1, 20));
            foreach (string key in new[] { "thrusters", "generators" })
            {
                rows.Add(new ConfigRow { Section = "Fuel for " + key + ", best first" });
                rows.Add(Picker(Fuel.All.Select(f => f.Id), id => Allowed(part, key, id), id =>
                {
                    List<uint> chosen = Fuel.All.Select(f => f.Id).Where(f => Allowed(part, key, f)).ToList();
                    if (!chosen.Remove(id)) chosen.Add(id);
                    part.Config.SetIds(key, chosen);
                }, "Fuel"));
            }
        }

        private static string FuelKey(Store machine) => machine.State is WoodPowerGeneratorState ? "generators" : "thrusters";
        private static bool Allowed(ContentPart part, string key, uint fuel) => !part.Config.Has(key) || part.Config.GetIds(key).Contains(fuel);
    }

    /// <summary>Takes from the IN pipes. Chosen materials go to MATCH, the rest to REST.</summary>
    public sealed class Sorter : Machine
    {
        private const int PerStep = 5;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            memory.Working = false;
            var input = Network.Group(part.ShipId, part.PartId, 0);
            var match = Network.Group(part.ShipId, part.PartId, 1);
            var rest = Network.Group(part.ShipId, part.PartId, 2);
            if (input == null) { memory.Status = "Nothing connected to IN"; return; }
            if (match == null && rest == null) { memory.Status = "Nothing connected to MATCH or REST"; return; }
            // Joining IN to an output would send the same items round for ever.
            if (input.Id == match?.Id || input.Id == rest?.Id) { memory.Status = "IN is joined to an output"; return; }

            List<Store> sources = Network.ChainedStores(input, part.ShipId, part.PartId);
            List<Store> matchStores = Network.ChainedStores(match, part.ShipId, part.PartId);
            List<Store> restStores = Network.ChainedStores(rest, part.ShipId, part.PartId);
            // One chest wired to both sides would do the same.
            matchStores.RemoveAll(m => sources.Any(s => s.Ship == m.Ship && s.PartId == m.PartId));
            restStores.RemoveAll(m => sources.Any(s => s.Ship == m.Ship && s.PartId == m.PartId));
            List<uint> filter = part.Config.GetIds("filter");
            int left = PerStep;
            bool stuck = false;
            foreach (Store source in sources)
            {
                foreach (uint item in ItemLogic.Kinds(source.State))
                {
                    if (left <= 0) break;
                    if (!source.CanTake(item)) continue;
                    int moved = Network.SendToChests(source, filter.Contains(item) ? matchStores : restStores, item, left);
                    left -= moved;
                    stuck |= moved == 0;
                }
            }
            memory.Working = left < PerStep;
            memory.Status = memory.Working ? "Sorting" : stuck ? "Output is full or not connected" : "Waiting for items";
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Send to MATCH" });
            IEnumerable<uint> items = Materials.Known;
            rows.Add(Picker(items, id => part.Config.GetIds("filter").Contains(id), id =>
            {
                List<uint> filter = part.Config.GetIds("filter");
                if (!filter.Remove(id)) filter.Add(id);
                part.Config.SetIds("filter", filter);
            }, "Materials"));
        }
    }

    /// <summary>Counts one material in the connected chests and gives a signal of 1 when it needs refilling.</summary>
    public sealed class StockMonitor : Machine
    {
        public const byte SignalSocket = 2;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!memory.Loaded)
            {
                memory.Loaded = true;
                memory.On = part.Config.GetBool("on", false);
            }
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            uint item = (uint)part.Config.GetInt("item", (int)Materials.Wood);
            int stock = 0;
            bool anyChest = false;
            foreach (Store store in Network.ChainedStores(group, part.ShipId, part.PartId))
            {
                if (!store.IsChest) continue;
                anyChest = true;
                stock += ItemLogic.Count(store.State, item);
            }
            // With no chest to read, stay off rather than ask for materials for ever.
            memory.On = anyChest && ItemLogic.Refill(memory.On, stock, part.Config.GetInt("low", 20), part.Config.GetInt("high", 100));
            memory.Working = memory.On;
            if (part.Config.GetBool("on", false) != memory.On) part.Config.Set("on", memory.On);
            memory.Status = !anyChest ? "No chest connected" : Materials.Name(item) + ": " + stock + (memory.On ? ", signal on" : ", signal off");
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Watch" });
            rows.Add(Picker(Materials.Known, id => part.Config.GetInt("item", (int)Materials.Wood) == id, id => part.Config.Set("item", (int)id),
                Materials.Name((uint)part.Config.GetInt("item", (int)Materials.Wood))));
            rows.Add(Number(part, "Signal on below", "low", 20, 1, 1000));
            rows.Add(Number(part, "Signal off at", "high", 100, 1, 1000));
        }
    }

    /// <summary>Destroys what there is too much of in the chests on its pipes. Does nothing until the player picks something.</summary>
    public sealed class TrashChute : Machine
    {
        private const int PerStep = 20;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            memory.Working = false;
            List<uint> chosen = part.Config.GetIds("trash");
            if (chosen.Count == 0) { memory.Status = "Nothing picked to throw out"; return; }
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            List<Store> chests = Network.ChainedStores(group, part.ShipId, part.PartId).Where(s => s.IsChest).ToList();
            if (chests.Count == 0) { memory.Status = "No chest connected"; return; }
            int keep = Math.Max(0, part.Config.GetInt("keep", 100));
            foreach (uint item in chosen)
            {
                int extra = ItemLogic.Extra(chests.Sum(c => ItemLogic.Count(c.State, item)), keep, PerStep), planned = extra;
                // The furthest chest first, so the ones close by stay stocked.
                for (int i = chests.Count - 1; i >= 0 && extra > 0; i--)
                {
                    IStoragePart state = chests[i].State;
                    int gone = ItemLogic.Remove(ref state, item, extra);
                    if (gone == 0) continue;
                    chests[i].State = state;
                    chests[i].Save();
                    extra -= gone;
                    memory.Working = true;
                }
                TrashLink.Send(part, item, planned - extra);
            }
            memory.Status = memory.Working ? "Throwing out" : "Nothing over the limit";
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Destroy these for good" });
            rows.Add(Picker(Materials.Known, id => part.Config.GetIds("trash").Contains(id), id =>
            {
                List<uint> chosen = part.Config.GetIds("trash");
                if (!chosen.Remove(id)) chosen.Add(id);
                part.Config.SetIds("trash", chosen);
            }, "Materials"));
            rows.Add(Number(part, "Keep this many of each", "keep", 100, 0, 1000));
        }
    }
}
