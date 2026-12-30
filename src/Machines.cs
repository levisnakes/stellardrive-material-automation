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

namespace MaterialAutomation
{
    /// <summary>What the light on a machine shows.</summary>
    public enum Lamp : byte
    {
        Off = 0, Running = 1, Waiting = 2, Blocked = 3, NoPower = 4, Idle = 5
    }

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

        public Lamp Lamp = Lamp.Idle;
        /// <summary>What is wrong, in a word or two, for the terminal to count alike machines by.</summary>
        public string Trouble = "";
        /// <summary>How full or how far along the machine is, from 0 to 1, for its moving parts and gauges.</summary>
        public float Level;
        /// <summary>Power it asks for while it works, and the socket it asks through.</summary>
        public float Watts;
        public byte PowerSocket = Processor.PowerSocket;
        /// <summary>The part of that power it is getting, from 0 to 1.</summary>
        public float Share;
        /// <summary>Fluids waiting inside the machine until the pipes take them.</summary>
        public float[] Tanks;
        public GeneratorState Generator;
        public FlowState Flow;
        /// <summary>Everything the machine has made and used since the world was opened.</summary>
        public readonly Ledger Ledger = new Ledger();
        /// <summary>Set by machines that give a signal of their own.</summary>
        public bool Signals;
        public double Signal;
        public byte SignalSocket;
        public string Asset;

        public void Say(Lamp lamp, string status, string trouble = "")
        {
            Lamp = lamp;
            Status = status;
            Trouble = trouble;
        }
    }

    internal static class Machines
    {
        private static readonly Dictionary<uint, Dictionary<ushort, Memory>> Ships = new Dictionary<uint, Dictionary<ushort, Memory>>();
        private static readonly Dictionary<ushort, Memory> None = new Dictionary<ushort, Memory>();

        public static Memory Of(ContentPart part)
        {
            if (!Ships.TryGetValue(part.ShipId, out Dictionary<ushort, Memory> ship)) Ships[part.ShipId] = ship = new Dictionary<ushort, Memory>();
            if (!ship.TryGetValue(part.PartId, out Memory memory))
            {
                // Machines built one after another start at different moments, so they do not all look around in the same tick.
                ship[part.PartId] = memory = new Memory { Timer = part.PartId % 10 * 0.05f, Asset = part.Def?.Asset };
            }
            return memory;
        }

        public static bool TryGet(uint ship, ushort part, out Memory memory)
        {
            memory = null;
            return Ships.TryGetValue(ship, out Dictionary<ushort, Memory> parts) && parts.TryGetValue(part, out memory);
        }

        /// <summary>Every machine on a ship that has run at least once.</summary>
        public static Dictionary<ushort, Memory> On(uint ship) => Ships.TryGetValue(ship, out Dictionary<ushort, Memory> parts) ? parts : None;
        public static IEnumerable<KeyValuePair<uint, Dictionary<ushort, Memory>>> All => Ships;
        public static void Forget(uint ship, ushort part) { if (Ships.TryGetValue(ship, out Dictionary<ushort, Memory> parts)) parts.Remove(part); }
        public static void Clear() => Ships.Clear();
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

        /// <summary>What to show in a menu. A joined player has no ship on the host's side, so the part's own copy is used.</summary>
        protected static IStoragePart Contents(ContentPart part) => part.Ship != null ? Inventory(part) : part.Part?.State as IStoragePart;

        /// <summary>How much of the power it asks for a machine is getting, from 0 to 1.</summary>
        protected static float PowerShare(ContentPart part, byte socket)
        {
            var power = GameRefs.Service<Ships.Cables.Power.PowerServerTracker>();
            return power != null && power.TryGetGroupFromSocket(new EntityPartSocket(part.ShipId, part.PartId, socket), out Ships.Cables.Power.PowerGroupServerState state)
                ? Mathf.Clamp01(state.NormalizedConsumerRate) : 0f;
        }

        /// <summary>True when a cable is on the signal socket and its value is 0.</summary>
        protected static bool SignalOff(ContentPart part, byte socket) => Signal(part, socket, 1.0) == 0.0;

        /// <summary>The signal on a socket, or the given value when nothing is plugged in.</summary>
        protected static double Signal(ContentPart part, byte socket, double without)
        {
            var connections = GameRefs.Service<Ships.Cables.ConnectionsServerTracker>();
            var signal = new EntityPartSocket(part.ShipId, part.PartId, socket);
            if (connections == null || !connections.TryGetSignalConnectionGroupWithSocket(signal, out _)) return without;
            double value = connections.GetSocketSignalValue(signal);
            return Math.Abs(value) < 0.001 ? 0.0 : value;
        }

        protected static void AddStatus(ContentPart part, List<ConfigRow> rows)
        {
            string status = Machines.TryGet(part.ShipId, part.PartId, out Memory memory) && memory.Status.Length > 0
                ? memory.Status : part.Config.GetString("status", "");
            if (status.Length > 0) rows.Add(new ConfigRow { Label = "Status", Value = status });
        }

        /// <summary>A row with text on the left and right. Beside an inventory there is only room for one, so both go in it.</summary>
        protected static ConfigRow Line(string label, string value) => new ConfigRow { Label = label, Value = value };

        protected static ConfigRow Number(ContentPart part, string label, string key, int fallback, int min, int max)
        {
            int[] steps = max > 200 ? new[] { -100, -10, 10, 100 } : new[] { -10, -1, 1, 10 };
            return new ConfigRow
            {
                // Menus beside an inventory leave out the value of a row that has buttons, so there it goes in the label.
                Label = part.Def != null && part.Def.Menu == "config" ? label + ": " + part.Config.GetInt(key, fallback) : label,
                Value = part.Config.GetInt(key, fallback).ToString(),
                Choices = steps.Select(s => s > 0 ? "+" + s : s.ToString()).ToArray(),
                OnChoose = i =>
                {
                    int now = part.Config.GetInt(key, fallback), next = now + steps[i];
                    // From 1, +100 gives 100 and not 101, so round numbers are easy to reach.
                    if (steps[i] > 1 && now < steps[i] && now == min) next = steps[i];
                    part.Config.Set(key, Mathf.Clamp(next, min, max));
                }
            };
        }

        /// <summary>A row of buttons of which one is chosen.</summary>
        protected static ConfigRow Pick(ContentPart part, string label, string key, int fallback, params string[] names)
        {
            int now = Mathf.Clamp(part.Config.GetInt(key, fallback), 0, names.Length - 1);
            return new ConfigRow
            {
                Label = part.Def != null && part.Def.Menu == "config" ? label + ": " + names[now] : label,
                Value = names[now], Choices = names, OnChoose = i => part.Config.Set(key, i)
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
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return;
            List<uint> kinds = ItemLogic.Kinds(inventory);
            if (which != null) kinds.RemoveAll(k => !which(k));
            if (kinds.Count == 0) return;
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            if (group == null) return;
            List<Store> stores = Network.ChainedStores(group, part.ShipId, part.PartId);
            Store self = stores.Count == 0 ? null : Store.Self(part, asset);
            if (self == null) return;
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
            List<Store> stores = Network.Around(part);
            int keep = part.Config.GetInt("keep", 10);
            bool anyMachine = false, short_ = false;
            foreach (Store machine in stores)
            {
                // The mod's own machines fetch what they need themselves.
                anyMachine |= machine.Recipe != null || machine.Asset == IndustrialGenerator.PartAsset;
                if (!machine.IsMachine) continue;
                anyMachine = true;
                string key = FuelKey(machine);
                short_ |= Supply.Stock(machine, stores, keep, id => Allowed(part, key, id), out int moved);
                memory.Working |= moved > 0;
            }
            if (!anyMachine) memory.Say(Lamp.Idle, "No machines connected");
            else if (short_) memory.Say(Lamp.Waiting, "Waiting for fuel or ice", "fuel or ice");
            else memory.Say(Lamp.Running, "All machines stocked");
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
            if (input == null) { memory.Say(Lamp.Idle, "Nothing connected to IN"); return; }
            if (match == null && rest == null) { memory.Say(Lamp.Idle, "Nothing connected to MATCH or REST"); return; }
            // Joining IN to an output would send the same items round for ever.
            if (input.Id == match?.Id || input.Id == rest?.Id) { memory.Say(Lamp.Blocked, "IN is joined to an output", "wrong pipes"); return; }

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
            if (memory.Working) memory.Say(Lamp.Running, "Sorting");
            else if (stuck) memory.Say(Lamp.Blocked, "Output is full or not connected", "output full");
            else memory.Say(Lamp.Idle, "Waiting for items");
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
            memory.Signals = true;
            memory.SignalSocket = SignalSocket;
            memory.Signal = memory.On ? 1.0 : 0.0;
            if (part.Config.GetBool("on", false) != memory.On) part.Config.Set("on", memory.On);
            memory.Say(!anyChest ? Lamp.Idle : memory.On ? Lamp.Waiting : Lamp.Running,
                !anyChest ? "No connected item storage" : Materials.Name(item) + ": " + stock + (memory.On ? ", signal on" : ", signal off"));
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Watch" });
            rows.Add(Picker(Materials.Known, id => part.Config.GetInt("item", (int)Materials.Wood) == id, id => part.Config.Set("item", (int)id),
                Materials.Name((uint)part.Config.GetInt("item", (int)Materials.Wood))));
            rows.Add(Number(part, "Signal on below", "low", 20, 1, 9000));
            rows.Add(Number(part, "Signal off at", "high", 100, 1, 9000));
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
            if (chosen.Count == 0) { memory.Say(Lamp.Idle, "Nothing picked to throw out"); return; }
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            List<Store> chests = Network.ChainedStores(group, part.ShipId, part.PartId).Where(s => s.IsChest).ToList();
            if (chests.Count == 0) { memory.Say(Lamp.Idle, "No connected item storage"); return; }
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
                    chests[i].Put(state);
                    extra -= gone;
                    memory.Working = true;
                }
                if (planned > extra) memory.Ledger.Used(item, planned - extra);
                TrashLink.Send(part, item, planned - extra);
            }
            memory.Say(memory.Working ? Lamp.Running : Lamp.Idle, memory.Working ? "Throwing out" : "Nothing over the limit");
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
            rows.Add(Number(part, "Keep this many of each", "keep", 100, 0, 9000));
        }
    }
}
