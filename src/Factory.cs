using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
using SDModKit.Content;
using SDModKit.Game;
using Ships;
using Ships.Cables;
using Ships.Cables.Fluids;
using Ships.Cables.Model;
using Ships.Cables.Power;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Services;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>
    /// Everything one Control Terminal can see: what hangs on its item and fluid pipes, and the machines on its power cable.
    /// Lives on the host. The parts on the lines are looked up every two seconds, what they hold is always read fresh.
    /// </summary>
    internal sealed class Factory
    {
        private const float Lookup = 2f;

        private sealed class Member
        {
            public PartContext At;
            public TrackedShipServer Ship;
            public StatefulPart Part;
            public string Asset, Name;
            public Memory Memory;
            /// <summary>What the machine had made and used when it was last looked at.</summary>
            public readonly Dictionary<uint, double> Made = new Dictionary<uint, double>(), Used = new Dictionary<uint, double>();
            public int Version = -1;
            /// <summary>The last minute, in steps of five seconds.</summary>
            public readonly float[] Minute = new float[12];
            public float Now;
            public bool Seen;
            public bool Control => Asset != null && Controls.Contains(Asset);
            public bool Alive => Ship.TryGetStatefulPart(At.PartId, out StatefulPart live) && ReferenceEquals(live, Part);
        }

        /// <summary>Parts that steer or keep things. They are listed apart, so they do not count as machines.</summary>
        private static readonly HashSet<string> Controls = new HashSet<string>
        {
            "MAPipeJunction", "MASorter", "MAStockMonitor", "MATrashChute", PrioritySplitter.PartAsset, StorageSilo.PartAsset, BigTank.Industrial, BigTank.Advanced,
            FluidMonitor.PartAsset, FluidValve.PartAsset, FlowMeter.PartAsset, FluidDock.PartAsset, ControlTerminal.PartAsset
        };
        private static readonly Dictionary<ushort, (CableType Type, byte Id)[]> SocketsOf = new Dictionary<ushort, (CableType, byte)[]>();

        private readonly Dictionary<PartContext, Member> _members = new Dictionary<PartContext, Member>();
        private readonly List<Store> _stores = new List<Store>();
        private readonly HashSet<uint> _fluidIds = new HashSet<uint>(), _powerIds = new HashSet<uint>();
        private readonly List<FluidGroupServerState> _fluids = new List<FluidGroupServerState>();
        private readonly List<PowerGroupServerState> _power = new List<PowerGroupServerState>();
        private readonly Dictionary<uint, History> _history = new Dictionary<uint, History>();
        private readonly Dictionary<uint, float> _made = new Dictionary<uint, float>(), _used = new Dictionary<uint, float>();
        private float _lookupIn, _second, _step;
        private int _steps, _slot;
        private float _available, _demand, _given;
        public int Machines => _members.Values.Count(m => !m.Control);
        public int Running => _members.Values.Count(m => !m.Control && LampOf(m) == (byte)Lamp.Running);
        public bool Knows(uint ship, ushort part) => _members.TryGetValue(new PartContext { ShipId = ship, PartId = part }, out Member member) && member.Alive;

        /// <summary>Called every tick by the terminal.</summary>
        public void Tick(ContentPart terminal, float deltaTime)
        {
            if ((_lookupIn -= deltaTime) <= 0f)
            {
                _lookupIn = Lookup;
                Look(terminal);
            }
            _available = _demand = _given = 0f;
            foreach (PowerGroupServerState group in _power)
            {
                _available += group.TotalPowerProductionCapacity / deltaTime;
                _demand += group.TotalPowerNeeded / deltaTime;
                _given += group.TotalPowerTransfer / deltaTime;
            }
            if ((_second += deltaTime) < 1f) return;
            Count(_second);
            _step += _second;
            _second = 0f;
            if (_step < History.Step) return;
            Remember();
            _step = 0f;
        }

        private static (CableType Type, byte Id)[] Sockets(StatefulPart part)
        {
            if (part.Settings == null || part.Settings.part == null) return Array.Empty<(CableType, byte)>();
            if (SocketsOf.TryGetValue(part.Settings.id, out var found)) return found;
            return SocketsOf[part.Settings.id] = part.Settings.part.GetComponentsInChildren<SocketObject>(true).Select(s => (s.Type, s.Id)).ToArray();
        }

        /// <summary>
        /// Walks the item and fluid pipes from the terminal, once per pipe and once per part, so a loop is never counted twice.
        /// Machines on the power cables are listed too, but their own pipes are not followed: those are not this terminal's network.
        /// </summary>
        private void Look(ContentPart terminal)
        {
            var ships = GameRefs.Service<ShipsServerTracker>();
            var connections = GameRefs.Service<ConnectionsServerTracker>();
            var power = GameRefs.Service<PowerServerTracker>();
            foreach (Member member in _members.Values) member.Seen = false;
            _stores.Clear(); _fluidIds.Clear(); _powerIds.Clear(); _fluids.Clear(); _power.Clear();
            if (ships == null || connections == null) return;
            var items = new HashSet<ConnectionGroup>();
            var todo = new Queue<StatefulPart>();
            var home = new Dictionary<StatefulPart, PartContext>();
            var cables = new List<ConnectionGroup>();

            void Visit(PartContext at, bool follow)
            {
                if (at.ShipId == terminal.ShipId && at.PartId == terminal.PartId) return;
                TrackedShipServer ship = ships.GetShip(at.ShipId);
                if (ship == null || !ship.TryGetStatefulPart(at.PartId, out StatefulPart part) || home.ContainsKey(part)) return;
                home[part] = at;
                Add(at, ship, part);
                if (follow) todo.Enqueue(part);
            }
            void Follow(PartContext at, StatefulPart part)
            {
                foreach (var socket in Sockets(part))
                {
                    var here = new EntityPartSocket(at.ShipId, at.PartId, socket.Id);
                    if (socket.Type == ItemCables.Item)
                    {
                        if (ItemCables.TryGetGroup(connections, here, out ConnectionGroup pipe) && items.Add(pipe)) foreach (PartContext next in Parts(pipe)) Visit(next, true);
                    }
                    else if (socket.Type == CableType.Fluid)
                    {
                        if (!connections.FluidConnectionGroups.TryGetConnectionGroupWithSocket(here, out ConnectionGroup pipe) || !_fluidIds.Add(pipe.Id)) continue;
                        if (connections.TryGetFluidGroupCacheFromSocket(here, out FluidGroupServerState fluid) && fluid != null) _fluids.Add(fluid);
                        foreach (PartContext next in Parts(pipe)) Visit(next, true);
                    }
                    else if (socket.Type == CableType.Power)
                    {
                        if (!connections.PowerConnectionGroups.TryGetConnectionGroupWithSocket(here, out ConnectionGroup cable) || !_powerIds.Add(cable.Id)) continue;
                        if (power != null && power.TryGetGroupFromSocket(here, out PowerGroupServerState state)) _power.Add(state);
                        cables.Add(cable);
                    }
                }
            }
            Follow(new PartContext { ShipId = terminal.ShipId, PartId = terminal.PartId }, terminal.Part);
            while (todo.Count > 0)
            {
                StatefulPart part = todo.Dequeue();
                Follow(home[part], part);
            }
            foreach (ConnectionGroup cable in cables) foreach (PartContext at in Parts(cable)) Visit(at, false);
            foreach (PartContext gone in _members.Where(m => !m.Value.Seen).Select(m => m.Key).ToList()) _members.Remove(gone);
        }

        private static IEnumerable<PartContext> Parts(ConnectionGroup group) => group.Sockets.Keys.Select(s => s.PartContext).Distinct().OrderBy(c => c.ShipId).ThenBy(c => c.PartId);

        private void Add(PartContext at, TrackedShipServer ship, StatefulPart part)
        {
            ContentPartDef def = part.Settings == null ? null : ContentRegistry.PartDef(part.Settings.id);
            string asset = def != null && !def.Attached ? def.Asset : null;
            Memory memory = null;
            bool ours = asset != null && PartSetup.IsOurs(asset);
            if (ours) MaterialAutomation.Machines.TryGet(at.ShipId, at.PartId, out memory);
            Store store = Network.Look(ship, at, part, def, asset);
            // Every chest counts as storage, listed or not.
            if (store != null && store.IsChest) { _stores.Add(store); if (asset != StorageSilo.PartAsset) return; }
            // Blast Thrusters have no memory of their own: the game runs them.
            if (memory == null && !Vanilla.IsMachine(part.State)) return;
            if (!_members.TryGetValue(at, out Member member) || !ReferenceEquals(member.Part, part))
            {
                _members[at] = member = new Member { At = at, Part = part, Asset = asset, Name = part.Settings.fullLabel };
            }
            member.Ship = ship;
            if (!ReferenceEquals(member.Memory, memory))
            {
                member.Memory = memory;
                member.Made.Clear();
                member.Used.Clear();
                // What it did before the terminal knew it does not count as made just now.
                if (memory != null)
                {
                    foreach (var made in memory.Ledger.MadeTotals) member.Made[made.Key] = made.Value;
                    foreach (var used in memory.Ledger.UsedTotals) member.Used[used.Key] = used.Value;
                    member.Version = memory.Ledger.Version;
                }
            }
            member.Seen = true;
        }

        /// <summary>Adds up what every machine really made and used since the last look.</summary>
        private void Count(float seconds)
        {
            foreach (Member member in _members.Values)
            {
                if (member.Memory != null)
                {
                    Ledger ledger = member.Memory.Ledger;
                    if (ledger.Version == member.Version) continue;
                    member.Version = ledger.Version;
                    float made = Take(ledger.MadeTotals, member.Made, _made), used = Take(ledger.UsedTotals, member.Used, _used);
                    member.Now += made > 0f || ledger.MadeTotals.Count > 0 ? made : used;
                }
                else if (member.Alive)
                {
                    foreach (var flow in Vanilla.Flows(member.At.ShipId, member.Part))
                    {
                        float amount = Mathf.Abs(flow.PerSecond) * seconds;
                        Bump(flow.PerSecond > 0f ? _made : _used, flow.Id, amount);
                        if (flow.Main) member.Now += amount;
                    }
                }
            }
        }

        private static float Take(Dictionary<uint, double> totals, Dictionary<uint, double> before, Dictionary<uint, float> into)
        {
            float all = 0f;
            foreach (KeyValuePair<uint, double> now in totals)
            {
                before.TryGetValue(now.Key, out double was);
                if (now.Value <= was) continue;
                Bump(into, now.Key, (float)(now.Value - was));
                all += (float)(now.Value - was);
                before[now.Key] = now.Value;
            }
            return all;
        }

        private static void Bump(Dictionary<uint, float> totals, uint id, float amount)
        {
            if (id == 0 || amount <= 0f) return;
            totals.TryGetValue(id, out float now);
            totals[id] = now + amount;
        }

        private void Remember()
        {
            Dictionary<uint, float> stock = Stock();
            foreach (StockLine fluid in Pools()) stock[fluid.Id] = fluid.Stock;
            foreach (uint id in stock.Keys.Concat(_made.Keys).Concat(_used.Keys).ToList())
                if (id != 0 && !_history.ContainsKey(id))
                {
                    // One that turns up later was at zero until now.
                    var late = new History();
                    for (int i = 0; i < _steps; i++) late.Add(0f, 0f, 0f);
                    _history[id] = late;
                }
            foreach (KeyValuePair<uint, History> line in _history)
            {
                _made.TryGetValue(line.Key, out float made);
                _used.TryGetValue(line.Key, out float used);
                stock.TryGetValue(line.Key, out float now);
                // A step can be a little longer than five seconds, and a rate should not jump because of it.
                float even = History.Step / _step;
                line.Value.Add(made * even, used * even, now);
            }
            _steps = Math.Min(_steps + 1, History.Points);
            _made.Clear();
            _used.Clear();
            foreach (Member member in _members.Values) { member.Minute[_slot] = member.Now; member.Now = 0f; }
            _slot = (_slot + 1) % 12;
        }

        private Dictionary<uint, float> Stock()
        {
            var stock = new Dictionary<uint, float>();
            foreach (Store store in _stores)
            {
                if (!store.Alive) continue;
                IStoragePart state = store.State;
                for (byte i = 0; i < state.SlotCount; i++)
                {
                    InventorySlot slot = state.GetSlot(i);
                    if (!slot.HasItem || slot.Quantity == 0) continue;
                    stock.TryGetValue(slot.ItemId, out float now);
                    stock[slot.ItemId] = now + slot.Quantity;
                }
            }
            return stock;
        }

        /// <summary>Every fluid with what there is and how much fits in the pipes and tanks that hold it.</summary>
        private List<StockLine> Pools()
        {
            var pools = new List<StockLine>();
            foreach (FluidGroupServerState group in _fluids)
            {
                if (group.FluidItemId == 0 || group.Available < 0.001f || group.FluidCapacity <= 0f) continue;
                StockLine line = pools.FirstOrDefault(p => p.Id == group.FluidItemId);
                if (line == null) pools.Add(line = new StockLine { Id = group.FluidItemId });
                line.Stock += group.Available;
                line.Capacity += group.FluidCapacity;
            }
            return pools;
        }

        /// <summary>Rates over the last five minutes, or for as long as the terminal has been counting.</summary>
        private void Rate(StockLine line)
        {
            if (!_history.TryGetValue(line.Id, out History history)) return;
            line.Made = history.MadeRate(60);
            line.Used = history.UsedRate(60);
            line.Left = line.Stock <= 0f ? -1f : History.MinutesLeft(line.Stock, line.Made, line.Used);
        }

        public List<StockLine> MaterialLines(PartConfig config)
        {
            Dictionary<uint, float> stock = Stock();
            var lines = new List<StockLine>();
            foreach (uint id in stock.Keys.Concat(_history.Keys).Concat(Materials.Known.Where(k => config.GetInt("low" + k, 0) > 0)).Distinct())
            {
                if (Materials.Fluids.Contains(id)) continue;
                stock.TryGetValue(id, out float now);
                var line = new StockLine { Id = id, Stock = now, Low = config.GetInt("low" + id, 0) };
                Rate(line);
                lines.Add(line);
            }
            return lines.OrderBy(l => Materials.Name(l.Id)).ToList();
        }

        public List<StockLine> FluidLines()
        {
            List<StockLine> pools = Pools();
            foreach (uint id in Materials.Fluids.Concat(_history.Keys.Where(k => Materials.Fluids.Contains(k))).Distinct())
                if (pools.All(p => p.Id != id) && _history.ContainsKey(id)) pools.Add(new StockLine { Id = id });
            foreach (StockLine line in pools) Rate(line);
            return pools.OrderBy(l => Array.IndexOf(Materials.Fluids, l.Id)).ToList();
        }

        private static byte LampOf(Member member) => (byte)(member.Memory?.Lamp ?? Vanilla.Lamp(member.Part.State));

        public Overview Overview(PartConfig config)
        {
            var o = new Overview { Available = _available, Demand = _demand, Given = _given, Minutes = _steps * History.Step / 60f };
            var troubles = new List<Report.Trouble>();
            foreach (Member member in _members.Values)
            {
                if (!member.Alive) continue;
                byte lamp = LampOf(member);
                troubles.Add(new Report.Trouble { Lamp = lamp, About = member.Memory != null ? member.Memory.Trouble : Vanilla.Needs(member.Part.State), Ship = member.At.ShipId, Part = member.At.PartId });
                if (member.Control) continue;
                o.Connected++;
                switch ((Lamp)lamp)
                {
                    case Lamp.Running: o.Active++; break;
                    case Lamp.Waiting: o.Waiting++; break;
                    case Lamp.Blocked: o.Blocked++; break;
                    case Lamp.NoPower: o.Unpowered++; break;
                    default: o.Idle++; break;
                }
            }
            float full = 0f, slots = 0f;
            foreach (Store store in _stores)
            {
                if (!store.Alive) continue;
                IStoragePart state = store.State;
                for (byte i = 0; i < state.SlotCount; i++)
                {
                    InventorySlot slot = state.GetSlot(i);
                    slots++;
                    if (!slot.HasItem || slot.Quantity == 0) continue;
                    o.Items += slot.Quantity;
                    full += Mathf.Clamp01(slot.Quantity / (float)Math.Max(1, store.Stack(slot.ItemId)));
                }
            }
            o.ItemFill = slots <= 0f ? 0f : full / slots;
            float held = 0f, room = 0f;
            foreach (FluidGroupServerState group in _fluids) { held += group.Available; room += group.FluidCapacity; }
            o.FluidFill = room <= 0f ? 0f : held / room;
            o.Warnings = Report.Warnings(troubles, MaterialLines(config), FluidLines(), _available, _demand, Materials.Name);
            return o;
        }

        public MachinePage MachineList(MachineFilter filter, string search, int first)
        {
            var page = new MachinePage();
            IEnumerable<Member> found = _members.Values.Where(m => m.Alive && Report.Shows(filter, LampOf(m), m.Control));
            if (!string.IsNullOrEmpty(search))
                found = found.Where(m => m.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 || StatusOf(m).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            List<Member> all = found.OrderBy(m => m.Name).ThenBy(m => m.At.ShipId).ThenBy(m => m.At.PartId).ToList();
            page.Total = all.Count;
            page.First = Mathf.Clamp(first, 0, Math.Max(0, (all.Count - 1) / Report.PerPage * Report.PerPage));
            foreach (Member m in all.Skip(page.First).Take(Report.PerPage))
            {
                bool working = m.Memory != null && m.Memory.Working;
                page.Lines.Add(new MachineLine
                {
                    Ship = m.At.ShipId, Part = m.At.PartId, Name = m.Name, Status = StatusOf(m), Lamp = LampOf(m), Making = Product(m), Settings = m.Memory != null,
                    Rate = m.Minute.Sum(), Watts = m.Memory != null ? working ? m.Memory.Watts : 0f : Vanilla.Watts(m.Part.State), Share = m.Memory != null ? m.Memory.Share : 1f
                });
            }
            return page;
        }

        private static string StatusOf(Member member) => member.Memory != null ? member.Memory.Status : Vanilla.Status(member.Part.State);

        private static uint Product(Member member)
        {
            Kind kind = Kind.Of(member.Asset);
            if (kind != null && PartData.TryGet(member.At.ShipId, member.At.PartId, out PartConfig config))
            {
                Recipe recipe = Recipe.Chosen(member.Asset, (uint)config.GetInt("make", 0));
                return recipe.Output != 0 ? recipe.Output : recipe.Fluids[0].Id;
            }
            return member.Memory != null ? 0 : Vanilla.Product(member.Part.State);
        }

        public Graph Graph(uint id, int minutes)
        {
            var graph = new Graph { Id = id };
            if (!_history.TryGetValue(id, out History history)) return graph;
            int points = Math.Min(history.Count, Mathf.Clamp(minutes, 1, 15) * 12);
            graph.Made = new float[points]; graph.Used = new float[points]; graph.Stock = new float[points];
            for (int i = 0; i < points; i++)
            {
                graph.Made[points - 1 - i] = history.Made(i) * 60f / History.Step;
                graph.Used[points - 1 - i] = history.Used(i) * 60f / History.Step;
                graph.Stock[points - 1 - i] = history.Stock(i);
            }
            return graph;
        }
    }

    /// <summary>What the game's own machines are doing, read from their states.</summary>
    internal static class Vanilla
    {
        internal struct Flow { public uint Id; public float PerSecond; public bool Main; }

        public static bool IsMachine(IStatefulPartState state)
            => state is WoodThrusterState || state is WoodPowerGeneratorState || state is ElectrolyzerState || state is EthanolDistillerState || state is GasIntakeState || state is ChemicalThrusterState;

        private static float Speed(IStatefulPartState state)
        {
            switch (state)
            {
                case WoodThrusterState s: return s.NormalizedThrustLevel;
                case WoodPowerGeneratorState s: return s.NormalizedProductionLevel;
                case ElectrolyzerState s: return s.NormalizedProductionRate;
                case EthanolDistillerState s: return s.NormalizedProductionRate;
                case GasIntakeState s: return s.IntakeRate;
                case ChemicalThrusterState s: return s.ThrusterStrength;
                default: return 0f;
            }
        }

        private static bool Empty(IStatefulPartState state)
        {
            if (!(state is IStoragePart storage)) return false;
            for (byte i = 0; i < storage.SlotCount; i++) if (storage.GetSlot(i).HasItem && storage.GetSlot(i).Quantity > 0) return false;
            return true;
        }

        public static Lamp Lamp(IStatefulPartState state) => Speed(state) > 0.0001f ? MaterialAutomation.Lamp.Running : Empty(state) ? MaterialAutomation.Lamp.Waiting : MaterialAutomation.Lamp.Idle;
        public static string Needs(IStatefulPartState state) => !Empty(state) || Speed(state) > 0.0001f ? "" : state is ElectrolyzerState ? "ice" : state is EthanolDistillerState ? "wood" : "fuel";

        public static string Status(IStatefulPartState state)
        {
            string needs = Needs(state);
            if (needs.Length > 0) return "Waiting for " + needs;
            float speed = Speed(state);
            if (speed <= 0.0001f) return "Idle";
            return state is GasIntakeState ? "Collecting " + (speed * 60f).ToString("0.0") + " per minute" : "Running at " + (speed * 100f).ToString("0") + "%";
        }

        public static float Watts(IStatefulPartState state)
            => state is ElectrolyzerState e ? e.NormalizedProductionRate * ElectrolyzerState.PowerConsumptionRate : state is EthanolDistillerState d ? d.NormalizedProductionRate * EthanolDistillerState.PowerConsumptionRate : 0f;

        public static uint Product(IStatefulPartState state)
            => state is ElectrolyzerState || state is GasIntakeState ? Goods.Oxygen : state is EthanolDistillerState ? Goods.Ethanol : 0;

        /// <summary>What goes in, below 0, and what comes out, above 0.</summary>
        public static IEnumerable<Flow> Flows(uint ship, StatefulPart part)
        {
            float speed = Speed(part.State);
            if (speed <= 0f) yield break;
            switch (part.State)
            {
                case ElectrolyzerState _:
                    yield return new Flow { Id = Goods.Ice, PerSecond = -speed * ElectrolyzerState.IceConsumptionRate };
                    yield return new Flow { Id = Goods.Oxygen, PerSecond = speed * ElectrolyzerState.OxygenProductionRate, Main = true };
                    break;
                case EthanolDistillerState distiller:
                    yield return new Flow { Id = distiller.InventorySlots.Length > 0 && distiller.InventorySlots[0].HasItem ? distiller.InventorySlots[0].ItemId : Goods.Wood, PerSecond = -speed * EthanolDistillerState.ConsumptionRate };
                    yield return new Flow { Id = Goods.Ethanol, PerSecond = speed * EthanolDistillerState.ProductionRate, Main = true };
                    break;
                case GasIntakeState intake:
                    yield return new Flow { Id = intake.FluidItemId == 0 ? Goods.Oxygen : intake.FluidItemId, PerSecond = speed, Main = true };
                    break;
                case ChemicalThrusterState _:
                    if (FluidEngine.TypeOf(part) != null) break;
                    yield return new Flow { Id = Goods.Ethanol, PerSecond = -speed * ChemicalThrusterState.MaxFluidConsumptionRate, Main = true };
                    yield return new Flow { Id = Goods.Oxygen, PerSecond = -speed * ChemicalThrusterState.MaxFluidConsumptionRate };
                    break;
                case WoodThrusterState thruster:
                    yield return Burning(ship, part, thruster.ItemSlot, thruster.PartialItemConsumptionLevel, speed, Burners.IsBlast(part.Settings), Fuel.ThrusterSeconds);
                    break;
                case WoodPowerGeneratorState generator:
                    yield return Burning(ship, part, generator.ItemSlot, generator.PartialItemConsumptionLevel, speed, false, Fuel.GeneratorSeconds);
                    break;
            }
        }

        private static Flow Burning(uint ship, StatefulPart part, InventorySlot slot, float partial, float output, bool blast, float woodSeconds)
        {
            uint id = Fuel.Current(slot, partial, Burners.AlightIn(ship, part.Id));
            Fuel fuel = Fuel.Of(id, blast);
            return fuel == null ? default(Flow) : new Flow { Id = id, PerSecond = -output / fuel.Power / (woodSeconds * fuel.Life), Main = true };
        }
    }
}
