using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SDModKit.Content;
using SDModKit.Game;
using Ships;
using Ships.Cables;
using Ships.Cables.Fluids;
using Ships.Interface.Services;
using Ships.Interface.Values;
using WorldTracking.Interface.Model;
using WorldTracking.Interface.Model.Spaces;
using WorldTracking.Interface.Services;
using WorldProvision.Interface.Services;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Services;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Reads and fills the game's own fluid networks. Everything here runs on the host, between the game's sums and its bookkeeping.</summary>
    internal static class Pipes
    {
        /// <summary>Less than this counts as empty, so a drained network can be used for something else.</summary>
        private const float Empty = 0.001f;

        public static bool TryGet(ContentPart part, byte socket, out FluidGroupServerState group) => TryGet(part.ShipId, part.PartId, socket, out group);

        public static bool TryGet(uint ship, ushort part, byte socket, out FluidGroupServerState group)
        {
            group = null;
            var connections = GameRefs.Service<ConnectionsServerTracker>();
            return connections != null && connections.TryGetFluidGroupCacheFromSocket(new EntityPartSocket(ship, part, socket), out group) && group != null && group.FluidCapacity > 0f;
        }

        public static bool Takes(FluidGroupServerState group, uint fluid) => group.FluidItemId == 0 || group.FluidItemId == fluid || group.Available < Empty;

        /// <summary>Puts fluid in and returns how much fitted. Never mixes two fluids.</summary>
        public static float Add(FluidGroupServerState group, uint fluid, float amount)
        {
            if (!Takes(group, fluid)) return 0f;
            float now = Mathf.Min(amount, group.ReceivingCapacity);
            if (now <= 0f) return 0f;
            group.AddFluid(fluid, now);
            return now;
        }

        /// <summary>Moves fluid from one network to another. What leaves one is exactly what arrives in the other.</summary>
        public static float Move(FluidGroupServerState from, FluidGroupServerState to, float amount)
        {
            uint fluid = from.FluidItemId;
            if (fluid == 0 || ReferenceEquals(from, to)) return 0f;
            float moved = Add(to, fluid, Mathf.Min(amount, from.Available));
            if (moved > 0f) from.RemoveFluid(moved);
            return moved;
        }

        public static string Amount(float value) => value >= 100f ? value.ToString("#,0") : value.ToString("0.0");
    }

    /// <summary>Remembers how fast something flows. Only counts what was really moved.</summary>
    public sealed class FlowState
    {
        private readonly float[] _seconds = new float[10];
        private int _next, _filled;
        private float _sum, _time;
        /// <summary>Per second, over the last second and the last ten.</summary>
        public float Rate, Average;

        public void Add(float moved, float deltaTime)
        {
            _sum += moved;
            _time += deltaTime;
            if (_time < 1f) return;
            Rate = _sum / _time;
            _seconds[_next] = Rate;
            _next = (_next + 1) % _seconds.Length;
            _filled = Math.Min(_filled + 1, _seconds.Length);
            float all = 0f;
            for (int i = 0; i < _filled; i++) all += _seconds[i];
            Average = all / _filled;
            _sum = _time = 0f;
        }
    }

    /// <summary>Collects oxygen by the same rules as the game's own intake, five times as fast.</summary>
    public sealed class IndustrialIntake : Machine
    {
        public const string PartAsset = "MAIndustrialIntake";
        public const byte OutSocket = 0, Power = 1, Off = 2;
        public const float Watts = 1000f, Times = 5f;

        private sealed class Air { public float Density, Speed; public bool Blocked, Planet; }
        private readonly Dictionary<Memory, Air> _air = new Dictionary<Memory, Air>();

        public override void OnWorldExit() => _air.Clear();

        public override void OnPartRemoved(uint shipId, ushort partId)
        {
            if (Machines.TryGet(shipId, partId, out Memory memory)) _air.Remove(memory);
            base.OnPartRemoved(shipId, partId);
        }

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            FlowState flow = memory.Flow ?? (memory.Flow = new FlowState());
            if (!_air.TryGetValue(memory, out Air air)) _air[memory] = air = Outside(part);
            memory.PowerSocket = Power;
            memory.Watts = Watts;
            float share = memory.Share = memory.Working ? PowerShare(part, Power) : 0f;
            bool connected = Pipes.TryGet(part, OutSocket, out FluidGroupServerState group);
            float moved = 0f;
            if (memory.Working && connected)
            {
                float rate = Times * (GasIntakeState.PassiveIntakeAmount + air.Speed * GasIntakeState.IntakeRateVelocityMultiplier) * air.Density;
                moved = Pipes.Add(group, Goods.Oxygen, rate * share * deltaTime);
                memory.Ledger.Made(Goods.Oxygen, moved);
            }
            flow.Add(moved, deltaTime);
            memory.Level = memory.Working ? share : 0f;
            if (!Every(part, memory, deltaTime, 0.5f)) return;

            _air[memory] = air = Outside(part);
            bool was = memory.Working;
            memory.Working = false;
            part.Config.Set("rate", flow.Rate);
            part.Config.Set("got", Mathf.RoundToInt(Watts * share));
            if (SignalOff(part, Off)) memory.Say(Lamp.Off, "Disabled by signal");
            else if (air.Blocked) memory.Say(Lamp.Blocked, "Intake obstructed", "intake obstructed");
            else if (!air.Planet || air.Density <= 0f) memory.Say(Lamp.Idle, "No atmosphere detected");
            else if (!connected) memory.Say(Lamp.Idle, "Nothing connected to the oxygen output");
            else if (!Pipes.Takes(group, Goods.Oxygen)) memory.Say(Lamp.Blocked, "Pipe has " + Materials.Name(group.FluidItemId).ToLowerInvariant() + " in it", "wrong fluid");
            else if (group.ReceivingCapacity < 0.01f) memory.Say(Lamp.Blocked, "Storage full", "oxygen storage full");
            else
            {
                memory.Working = true;
                if (was && share < 0.99f) memory.Say(share <= 0.05f ? Lamp.NoPower : Lamp.Running, "Insufficient power, requires another " + Mathf.CeilToInt(Watts * (1f - share)) + " W", "power");
                else memory.Say(Lamp.Running, "Collecting oxygen, " + (flow.Average * 60f).ToString("0.0") + " per minute");
            }
        }

        /// <summary>The checks of the game's own intake: outdoors, on a planet, with air.</summary>
        private static Air Outside(ContentPart part)
        {
            var air = new Air();
            var ships = GameRefs.Service<IShipsServerProvider>();
            var spaces = GameRefs.Service<ISpacesServerProvider>();
            var transpose = GameRefs.Service<IWorldTransposeServer>();
            var environment = GameRefs.Service<IWorldEnvironmentServerProvider>();
            if (ships == null || spaces == null || transpose == null || environment == null) return air;
            Vector3 mouth = part.Part.LocalPosition + part.Part.LocalRotation * Vector3.up / ShipRoomsConstants.RoomVoxelResolution;
            // Half a metre further out as well, because this intake is thicker than the game's own.
            air.Blocked = part.Ship.SampleRoomAtPosition(mouth).IsRoom || part.Ship.SampleRoomAtPosition(part.Part.LocalPosition + part.Part.LocalRotation * Vector3.up * 0.6f).IsRoom;
            if (!ships.TryGetRootShip(part.ShipId, out var root) || !(spaces.GetSpace(root.SpaceId) is PlanetSurfaceSpace planet)) return air;
            air.Planet = true;
            LocalPhysicsState at = transpose.PhysicsState(part.Ship.RelativeSpaceId, planet, new LocalPhysicsState { Position = mouth, Rotation = part.Part.LocalRotation, Velocity = Vector3.zero });
            air.Density = Mathf.Max(0f, environment.GetAtmosphereDensityOnPlanet(planet, at.Position));
            air.Speed = Mathf.Max(0f, Vector3.Dot(at.Rotation * Vector3.up, at.Velocity));
            return air;
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Line("Collecting", (part.Config.GetFloat("rate", 0f) * 60f).ToString("0.0") + " oxygen per minute"));
            rows.Add(Line("Power", part.Config.GetInt("got", 0) + " of " + Watts + " W"));
            rows.Add(new ConfigRow { Note = "Works outdoors in air only, five times as fast as a small intake. Faster still when it flies grille first." });
        }
    }

    /// <summary>A bigger tank. The game's own tank code stores and saves the fluid, only the size is different.</summary>
    public sealed class BigTank : Machine
    {
        public const string Industrial = "MAIndustrialTank", Advanced = "MAAdvancedTank";
        public const byte SignalSocket = 2;
        public const float IndustrialSize = 500f, AdvancedSize = 1500f;
        private static readonly Dictionary<ushort, float> Sizes = new Dictionary<ushort, float>();

        private readonly float _size;
        private readonly bool _threshold;
        public BigTank(float size, bool threshold) { _size = size; _threshold = threshold; }

        public override void OnRegistered() { if (Def != null) Sizes[Def.Id] = _size; }
        public static bool TryGetSize(ushort part, out float size) => Sizes.TryGetValue(part, out size);

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!memory.Loaded)
            {
                memory.Loaded = true;
                memory.On = part.Config.GetBool("on", false);
            }
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            if (!part.Ship.TryGetStatefulPart(part.PartId, out StatefulPart live) || !(live.State is FluidTankState tank)) return;
            memory.Level = Mathf.Clamp01(tank.FluidQuantity / _size);
            string what = tank.FluidQuantity < 0.05f || tank.FluidItemId == 0 ? "Empty" : Materials.Name(tank.FluidItemId) + ": " + Pipes.Amount(tank.FluidQuantity) + " of " + _size.ToString("0") + " (" + (memory.Level * 100f).ToString("0") + "%)";
            memory.Say(memory.Level > 0.995f ? Lamp.Blocked : memory.Level > 0.001f ? Lamp.Running : Lamp.Idle, what);
            if (!_threshold) return;
            memory.On = FluidLogic.Refill(memory.On, memory.Level * 100f, part.Config.GetInt("low", 30), part.Config.GetInt("high", 90));
            if (part.Config.GetBool("on", false) != memory.On) part.Config.Set("on", memory.On);
            int mode = part.Config.GetInt("signal", 0);
            memory.Signals = mode != 2;
            memory.SignalSocket = SignalSocket;
            memory.Signal = (mode == 0) == memory.On ? 1.0 : 0.0;
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Line("Holds up to", _size.ToString("#,0")));
            if (part.Part?.State is FluidTankState tank)
            {
                rows.Add(Line("Room left", Pipes.Amount(Mathf.Max(0f, _size - tank.FluidQuantity))));
                rows.Add(Line("Change", (tank.FluidFlow * 60f).ToString("+0.0;-0.0;0") + " per minute"));
            }
            if (!_threshold) { rows.Add(new ConfigRow { Note = "The signal socket gives the amount in the tank." }); return; }
            rows.Add(Pick(part, "Signal", "signal", 0, "On when low", "On when full", "The amount"));
            if (part.Config.GetInt("signal", 0) == 2) return;
            rows.Add(Number(part, "Low below (%)", "low", 30, 0, 100));
            rows.Add(Number(part, "Full from (%)", "high", 90, 1, 100));
        }
    }

    /// <summary>The game asks every tank for its size before it moves fluid. Big tanks answer with their own.</summary>
    [HarmonyPatch]
    internal static class TankSize
    {
        private static MethodBase TargetMethod() => AccessTools.PropertyGetter(AccessTools.Inner(typeof(FluidGroupServerState), "PartFluidContainer"), "MaxFluid");

        private static void Postfix(StatefulPart ____part, ref float __result)
        {
            if (____part.Settings != null && BigTank.TryGetSize(____part.Settings.id, out float size)) __result = size;
        }
    }

    /// <summary>Watches a fluid and gives a signal of 1 when it needs refilling.</summary>
    public sealed class FluidMonitor : Machine
    {
        public const string PartAsset = "MAFluidMonitor";
        public const byte SignalSocket = 2;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!memory.Loaded)
            {
                memory.Loaded = true;
                memory.On = part.Config.GetBool("on", false);
            }
            memory.Signals = true;
            memory.SignalSocket = SignalSocket;
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            uint fluid = (uint)part.Config.GetInt("fluid", (int)Goods.Oxygen);
            string name = Materials.Name(fluid);
            bool percent = part.Config.GetInt("mode", 0) == 0;
            if (!Pipes.TryGet(part, 0, out FluidGroupServerState group) && !Pipes.TryGet(part, 1, out group))
            {
                memory.On = false;
                memory.Say(Lamp.Idle, "No fluid pipe connected");
            }
            else
            {
                float stock = Pipes.Takes(group, fluid) ? group.FluidItemId == fluid ? group.Available : 0f : 0f, share = stock / group.FluidCapacity * 100f;
                memory.Level = share / 100f;
                memory.On = Pipes.Takes(group, fluid) && FluidLogic.Refill(memory.On, percent ? share : stock, part.Config.GetInt("low", 30), part.Config.GetInt("high", 90));
                if (!Pipes.Takes(group, fluid)) memory.Say(Lamp.Blocked, "Pipe has " + Materials.Name(group.FluidItemId).ToLowerInvariant() + ", not " + name.ToLowerInvariant(), "wrong fluid");
                else memory.Say(memory.On ? Lamp.Waiting : Lamp.Running, name + ": " + Pipes.Amount(stock) + " (" + share.ToString("0") + "%)" + (memory.On ? ", signal on" : ", signal off"));
            }
            memory.Working = memory.On;
            memory.Signal = memory.On ? 1.0 : 0.0;
            if (part.Config.GetBool("on", false) != memory.On) part.Config.Set("on", memory.On);
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            uint fluid = (uint)part.Config.GetInt("fluid", (int)Goods.Oxygen);
            rows.Add(new ConfigRow { Section = "Watch" });
            rows.Add(Picker(Materials.Fluids, id => id == fluid, id => part.Config.Set("fluid", (int)id), Materials.Name(fluid)));
            rows.Add(Pick(part, "Count in", "mode", 0, "Percent", "Amount"));
            int most = part.Config.GetInt("mode", 0) == 0 ? 100 : 9000;
            rows.Add(Number(part, "Signal on below", "low", 30, 0, most));
            rows.Add(Number(part, "Signal off at", "high", 90, 1, most));
        }
    }

    /// <summary>Two fluid sockets with a gap between them. Fluid only crosses when the host moves it.</summary>
    public abstract class Crossing : Machine
    {
        /// <summary>Per second. The game's own pump does 5.</summary>
        protected const float Most = 40f;

        /// <summary>Lets the two sides even out. Returns what went from socket 0 to socket 1, below 0 when it went back.</summary>
        private protected static float Cross(ContentPart part, float deltaTime, out string problem, out FluidGroupServerState a, out FluidGroupServerState b)
        {
            problem = null;
            bool left = Pipes.TryGet(part, 0, out a), right = Pipes.TryGet(part, 1, out b);
            if (!left || !right) { problem = !left && !right ? "No fluid pipe connected" : "Only one side is connected"; return 0f; }
            if (ReferenceEquals(a, b)) { problem = "Both sides are the same pipe"; return 0f; }
            if (!Pipes.Takes(b, a.FluidItemId) && !Pipes.Takes(a, b.FluidItemId)) { problem = "Different fluids on the two sides"; return 0f; }
            float move = FluidLogic.Even(a.Available, a.FluidCapacity, b.Available, b.FluidCapacity, Most * deltaTime);
            return move >= 0f ? Pipes.Move(a, b, move) : -Pipes.Move(b, a, -move);
        }
    }

    /// <summary>Opens and closes a fluid pipe.</summary>
    public sealed class FluidValve : Crossing
    {
        public const string PartAsset = "MAFluidValve";
        public const byte Control = 2;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            FlowState flow = memory.Flow ?? (memory.Flow = new FlowState());
            int mode = part.Config.GetInt("mode", 0);
            bool signal = mode != 2 && Signal(part, Control, 0.0) != 0.0;
            // 0 opens by signal, 1 closes by signal, 2 is by hand.
            memory.On = mode == 0 ? signal : mode == 1 ? !signal : part.Config.GetInt("open", 0) == 1;
            string problem = null;
            float moved = memory.On ? Cross(part, deltaTime, out problem, out _, out _) : 0f;
            flow.Add(moved, deltaTime);
            memory.Working = memory.On && Mathf.Abs(flow.Rate) > 0.001f;
            memory.Level = memory.On ? 1f : 0f;
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            if (!memory.On) memory.Say(Lamp.Off, mode == 2 ? "Closed by hand" : mode == 0 ? "Closed, waiting for a signal" : "Closed by signal");
            else if (problem != null) memory.Say(Lamp.Blocked, "Open. " + problem, "valve pipes");
            else memory.Say(Lamp.Running, "Open, " + (Mathf.Abs(flow.Average) * 60f).ToString("0.0") + " per minute");
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Pick(part, "Valve", "mode", 0, "Signal opens", "Signal closes", "By hand"));
            int mode = part.Config.GetInt("mode", 0);
            rows.Add(new ConfigRow { Note = mode == 0 ? "Normally closed. A signal opens it." : mode == 1 ? "Normally open. A signal closes it." : "Stays as you set it. Signals do nothing." });
            if (mode == 2) rows.Add(Pick(part, "Now", "open", 0, "Closed", "Open"));
        }
    }

    /// <summary>Lets fluid through and counts it.</summary>
    public sealed class FlowMeter : Crossing
    {
        public const string PartAsset = "MAFlowMeter";

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            FlowState flow = memory.Flow ?? (memory.Flow = new FlowState());
            flow.Add(Cross(part, deltaTime, out string problem, out FluidGroupServerState a, out FluidGroupServerState b), deltaTime);
            memory.Working = Mathf.Abs(flow.Rate) > 0.0005f;
            memory.Level = Mathf.Clamp01(Mathf.Abs(flow.Average) / 2f);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            PartConfig config = part.Config;
            FluidGroupServerState source = flow.Average >= 0f ? a : b;
            config.Set("fluid", source == null || source.Available < 0.001f ? 0 : (int)source.FluidItemId);
            config.Set("rate", flow.Rate);
            config.Set("average", flow.Average);
            config.Set("behind", source?.Available ?? 0f);
            config.Set("ahead", source == null ? 0f : (ReferenceEquals(source, a) ? b : a)?.Available ?? 0f);
            if (problem != null) memory.Say(Lamp.Idle, problem);
            else if (!memory.Working) memory.Say(Lamp.Idle, "Nothing is flowing");
            else memory.Say(Lamp.Running, Materials.Name(source.FluidItemId) + ", " + (Mathf.Abs(flow.Rate) * 60f).ToString("0.0") + " per minute");
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            PartConfig config = part.Config;
            float average = Mathf.Abs(config.GetFloat("average", 0f)), behind = config.GetFloat("behind", 0f);
            uint fluid = (uint)config.GetInt("fluid", 0);
            rows.Add(Line("Fluid", fluid == 0 ? "none" : Materials.Name(fluid)));
            rows.Add(Line("Flow now", (Mathf.Abs(config.GetFloat("rate", 0f)) * 60f).ToString("0.0") + " per minute"));
            rows.Add(Line("Average, 10 seconds", (average * 60f).ToString("0.0") + " per minute"));
            rows.Add(Line("Direction", average < 0.0005f ? "none" : config.GetFloat("average", 0f) > 0f ? "with the arrow" : "against the arrow"));
            rows.Add(Line("Stored on the giving side", Pipes.Amount(behind)));
            rows.Add(Line("Stored on the taking side", Pipes.Amount(config.GetFloat("ahead", 0f))));
            rows.Add(Line("Empty in", average < 0.0005f ? "nothing is flowing" : IndustrialGenerator.Time(behind / average)));
        }
    }

    /// <summary>
    /// Passes fluid between two ships that are joined by the game's own docking doors. Both ships need a dock on the same
    /// line, one set to send and one to receive, so nobody's tanks are emptied without their say.
    /// </summary>
    public sealed class FluidDock : Machine
    {
        public const string PartAsset = "MAFluidDock";
        public const byte SignalSocket = 2;
        public const float Watts = 0f;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            FlowState flow = memory.Flow ?? (memory.Flow = new FlowState());
            int mode = part.Config.GetInt("mode", 0);
            string problem = null;
            float moved = 0f;
            memory.On = false;
            if (mode == 1 && !SignalOff(part, SignalSocket)) moved = Send(part, memory, flow, deltaTime, out problem);
            // The receiving side is told about its flow by the sender.
            if (mode != 2) flow.Add(moved, deltaTime);
            else if (Time.time - memory.RockTimer > 1f) flow.Add(0f, deltaTime);
            else memory.On = true;
            memory.Working = Mathf.Abs(flow.Rate) > 0.0005f;
            memory.Level = memory.On ? 1f : 0f;
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            part.Config.Set("rate", flow.Rate);
            if (mode == 0) memory.Say(Lamp.Off, "Closed");
            else if (SignalOff(part, SignalSocket)) memory.Say(Lamp.Off, "Disabled by signal");
            else if (mode == 2) memory.Say(memory.Working ? Lamp.Running : Lamp.Idle, memory.Working ? "Receiving, " + (flow.Average * 60f).ToString("0.0") + " per minute" : memory.On ? "Connected, nothing to receive" : Partners(part).Any() ? "Docked. The other ship needs a dock on this line that sends" : "Not docked");
            else if (problem != null) memory.Say(memory.On ? Lamp.Idle : Lamp.Waiting, problem);
            else memory.Say(Lamp.Running, "Sending, " + (flow.Average * 60f).ToString("0.0") + " per minute");
        }

        /// <summary>The ships whose docking doors are locked to a door of this one, checked from both sides.</summary>
        private static IEnumerable<TrackedShipServer> Partners(ContentPart part)
        {
            var ships = GameRefs.Service<ShipsServerTracker>();
            if (ships == null) yield break;
            var seen = new HashSet<uint>();
            foreach (StatefulPart door in part.Ship.GetAllStatefulParts<DockingDoorState>().ToList())
            {
                var state = (DockingDoorState)door.State;
                if (!state.IsDocked || state.DockedConnectedPart.ShipId == part.ShipId) continue;
                TrackedShipServer other = ships.GetShip(state.DockedConnectedPart.ShipId);
                if (other == null || !other.TryGetStatefulPart(state.DockedConnectedPart.PartId, out StatefulPart theirs)) continue;
                if (!(theirs.State is DockingDoorState back) || !back.IsDocked || back.DockedConnectedPart.ShipId != part.ShipId) continue;
                if (seen.Add(state.DockedConnectedPart.ShipId)) yield return other;
            }
        }

        private static float Send(ContentPart part, Memory memory, FlowState flow, float deltaTime, out string problem)
        {
            problem = "Not docked";
            int line = part.Config.GetInt("line", 1);
            foreach (TrackedShipServer ship in Partners(part))
            {
                problem = "Docked. The other ship needs a dock on this line that receives";
                foreach (KeyValuePair<ushort, Memory> other in Machines.On(ship.Id).ToList())
                {
                    if (other.Value.Asset != PartAsset || !ship.TryGetStatefulPart(other.Key, out _) || !PartData.TryGet(ship.Id, other.Key, out PartConfig theirs)) continue;
                    if (theirs.GetInt("mode", 0) != 2 || theirs.GetInt("line", 1) != line || other.Value.Lamp == Lamp.Off && other.Value.Status == "Disabled by signal") continue;
                    memory.On = true;
                    other.Value.RockTimer = Time.time;
                    if (!Pipes.TryGet(part, 0, out var from) && !Pipes.TryGet(part, 1, out from)) { problem = "No fluid pipe connected"; return 0f; }
                    if (!Pipes.TryGet(ship.Id, other.Key, 0, out var to) && !Pipes.TryGet(ship.Id, other.Key, 1, out to)) { problem = "The other dock has no fluid pipe"; return 0f; }
                    uint fluid = from.FluidItemId;
                    if (fluid == 0 || from.Available < 0.001f) { problem = "Nothing to send"; return 0f; }
                    if (!Allowed(part.Config, fluid) || !Allowed(theirs, fluid)) { problem = Materials.Name(fluid) + " is not allowed on this line"; return 0f; }
                    if (!Pipes.Takes(to, fluid)) { problem = "The other side holds " + Materials.Name(to.FluidItemId).ToLowerInvariant(); return 0f; }
                    float most = Mathf.Min(part.Config.GetInt("speed", 10), theirs.GetInt("speed", 10)) * deltaTime;
                    float amount = FluidLogic.Dock(from.Available, part.Config.GetInt("reserve", 0), to.Available, to.FluidCapacity, theirs.GetInt("fill", 100) / 100f, most);
                    float moved = amount <= 0f ? 0f : Pipes.Move(from, to, amount);
                    (other.Value.Flow ?? (other.Value.Flow = new FlowState())).Add(moved, deltaTime);
                    problem = moved > 0f ? null : from.Available <= part.Config.GetInt("reserve", 0) + 0.01f ? "Down to the reserve" : "The other ship is full";
                    return moved;
                }
            }
            return 0f;
        }

        private static bool Allowed(PartConfig config, uint fluid) => !config.Has("fluids") || config.GetIds("fluids").Contains(fluid);

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Line("Moving", (part.Config.GetFloat("rate", 0f) * 60f).ToString("0.0") + " per minute"));
            rows.Add(Pick(part, "This dock", "mode", 0, "Closed", "Sends", "Receives"));
            rows.Add(Pick(part, "Line", "line_", part.Config.GetInt("line", 1) - 1, "1", "2", "3", "4"));
            rows[rows.Count - 1].OnChoose = i => part.Config.Set("line", i + 1);
            rows[rows.Count - 1].Value = part.Config.GetInt("line", 1).ToString();
            rows.Add(Picker(Materials.Fluids, id => Allowed(part.Config, id), id =>
            {
                List<uint> chosen = Materials.Fluids.Where(f => Allowed(part.Config, f)).ToList();
                if (!chosen.Remove(id)) chosen.Add(id);
                part.Config.SetIds("fluids", chosen);
            }, "Allowed"));
            rows.Add(Number(part, "Most per second", "speed", 10, 1, 40));
            if (part.Config.GetInt("mode", 0) != 2) rows.Add(Number(part, "Keep back", "reserve", 0, 0, 9000));
            if (part.Config.GetInt("mode", 0) != 1) rows.Add(Number(part, "Fill up to (%)", "fill", 100, 1, 100));
            rows.Add(new ConfigRow { Note = "Dock two ships with docking doors. Each needs a Fluid Dock on the same line, one that sends and one that receives." });
        }
    }
}
