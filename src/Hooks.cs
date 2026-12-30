using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Audio.Interface;
using HarmonyLib;
using SDModKit.Content;
using SDModKit.Game;
using Ships;
using Ships.Cables;
using Ships.Cables.Model;
using Ships.Cables.Power;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.State;
using Ships.Parts.Common;
using Ships.Parts.Common.Model;
using Ships.Services;
using Ships.Parts.Common.Utils;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Asks the ship's power cables for each powered machine's share before power is handed out.</summary>
    [HarmonyPatch(typeof(TrackedShipServer), nameof(TrackedShipServer.WritePowerRequests))]
    internal static class PowerRequests
    {
        private static void Postfix(TrackedShipServer __instance, float deltaTime)
        {
            PowerServerTracker power = null;
            uint ship = ((IShipStateRead)__instance).Id;
            foreach (KeyValuePair<ushort, Memory> machine in Machines.On(ship))
            {
                Memory memory = machine.Value;
                if (!memory.Working || memory.Watts <= 0f) continue;
                if (power == null) power = GameRefs.Service<PowerServerTracker>();
                if (power != null && power.TryGetGroupFromSocket(new EntityPartSocket(ship, machine.Key, memory.PowerSocket), out PowerGroupServerState state))
                    state.TotalPowerNeeded += memory.Watts * deltaTime;
            }
        }
    }

    internal static class MonitorSignal
    {
        /// <summary>Parts of the mod that give a signal of their own, and the socket it comes out of.</summary>
        public static readonly Dictionary<string, byte> Sources = new Dictionary<string, byte> { ["MAStockMonitor"] = StockMonitor.SignalSocket, [FluidMonitor.PartAsset] = FluidMonitor.SignalSocket };

        public static bool IsOutput(EntityPartSocket socket)
        {
            if (!Sources.ContainsValue(socket.Socket.SocketId)) return false;
            ShipsServerTracker ships = GameRefs.Service<ShipsServerTracker>();
            TrackedShipServer ship = ships == null ? null : ships.GetShip(socket.EntityId);
            if (ship == null || !ship.TryGetStatefulPart(socket.Socket.PartId, out StatefulPart part)) return false;
            ContentPartDef def = ContentRegistry.PartDef(part.Settings.id);
            return def != null && Sources.TryGetValue(def.Asset, out byte output) && output == socket.Socket.SocketId;
        }
    }

    [HarmonyPatch(typeof(SignalConnectionGroupValues), "GetSocketSignal")]
    internal static class MonitorValue
    {
        private static void Postfix(EntityPartSocket entityPartSocket, ref double __result)
        {
            // The machine's memory says whether it signals, so parts that do not cost nothing here.
            if (Machines.TryGet(entityPartSocket.EntityId, entityPartSocket.Socket.PartId, out Memory memory) && memory.Signals && memory.SignalSocket == entityPartSocket.Socket.SocketId)
                __result = memory.Signal;
        }
    }

    [HarmonyPatch(typeof(SignalConnectionGroupValues), "TryAddSocket")]
    internal static class MonitorIsInput
    {
        private static void Postfix(EntityPartSocket socket, List<EntityPartSocket> inputs)
        {
            if (MonitorSignal.IsOutput(socket) && !inputs.Contains(socket)) inputs.Add(socket);
        }
    }

    /// <summary>
    /// The game only follows signals that start at its own signal parts. This adds the cables that
    /// start at a stock monitor to the same list, so everything after them updates too.
    /// </summary>
    [HarmonyPatch(typeof(SignalConnectionsServerUpdater), "BuildOperationsStackCache")]
    internal static class MonitorStartsSignals
    {
        private static readonly Type Updater = typeof(SignalConnectionsServerUpdater);
        private static readonly Type Operation = Updater.GetNestedType("SignalEvaluationOperation", BindingFlags.NonPublic);
        private static readonly FieldInfo Kind = Operation.GetField("Operation");
        private static readonly FieldInfo GroupId = Operation.GetField("CableGroupId");
        private static readonly FieldInfo Pending = AccessTools.Field(Updater, "_operationsToTraverse");
        private static readonly MethodInfo Follow = AccessTools.Method(Updater, "RecurseQueueEvaluation");
        private static readonly object EvaluateGroup = Enum.Parse(Updater.GetNestedType("OperationType", BindingFlags.NonPublic), "EvaluateCableGroup");

        private static void Postfix(SignalConnectionsServerUpdater __instance)
        {
            ShipsServerTracker ships = GameRefs.Service<ShipsServerTracker>();
            ConnectionsServerTracker connections = GameRefs.Service<ConnectionsServerTracker>();
            if (ships == null || connections == null) return;
            bool added = false;
            foreach (TrackedShipServer ship in ships.LoadedShipsWithChildren)
            {
                foreach (ContentPart part in ContentRuntime.PartsOn(ship))
                {
                    if (part.Def == null || !MonitorSignal.Sources.TryGetValue(part.Def.Asset, out byte output)) continue;
                    var socket = new EntityPartSocket(part.ShipId, part.PartId, output);
                    if (!connections.TryGetSignalConnectionGroupWithSocket(socket, out ConnectionGroup group)) continue;
                    object operation = Activator.CreateInstance(Operation);
                    Kind.SetValue(operation, EvaluateGroup);
                    GroupId.SetValue(operation, group.Id);
                    Follow.Invoke(__instance, new[] { operation });
                    added = true;
                }
            }
            if (!added) return;
            object queue = Pending.GetValue(__instance);
            PropertyInfo count = queue.GetType().GetProperty("Count");
            MethodInfo next = queue.GetType().GetMethod("Dequeue");
            while ((int)count.GetValue(queue) > 0) Follow.Invoke(__instance, new[] { next.Invoke(queue, null) });
        }
    }

    /// <summary>A piece of a model that does something while its machine is working.</summary>
    public abstract class WorkingPiece : MonoBehaviour, IContextAwarePart
    {
        private ShipPartContext _context;
        private bool _placed;
        private StorageState _last;
        private float _lastChange = -100f;
        /// <summary>How long after its last change a joined player's machine still counts as working.</summary>
        protected virtual float Linger => 20f;
        /// <summary>One of the game's own looping sounds, heard while the machine works.</summary>
        protected virtual string Loop => null;
        private bool _leads, _humming;
        private float _nextHum;

        public void SetContext(ShipPartContext context)
        {
            _context = context;
            if (!_placed)
            {
                // A model can have several moving pieces. Only the first makes the sound.
                _leads = transform.parent == null || transform.parent.GetComponentsInChildren<WorkingPiece>(true)[0] == this;
                OnPlaced();
            }
            _placed = true;
        }

        /// <summary>Starts or stops the looping sound. Asks again now and then, because the game may have dropped it.</summary>
        protected void Hum(bool on)
        {
            if (!_leads || Loop == null || (on ? _humming && Time.time < _nextHum : !_humming)) return;
            IAudioPlayer audio = GameRefs.Service<IAudioPlayer>();
            _humming = on;
            _nextHum = Time.time + 1f;
            if (audio == null) return;
            if (on) audio.PlayAudioEvent3D(Loop, gameObject);
            else audio.StopAudioEvent3D(Loop, gameObject);
        }

        protected void PlayOnce(string sound)
        {
            if (_leads) GameRefs.Service<IAudioPlayer>()?.PlayAudioEvent3D(sound, gameObject);
        }

        private void OnDisable() => Hum(false);

        /// <summary>Runs once on a part standing on a ship, never on the pattern that parts are copied from.</summary>
        protected virtual void OnPlaced() { }

        protected bool Working()
        {
            if (!_placed) return false;
            if (GameRefs.IsServer) return Machines.TryGet(_context.Part.ShipId, _context.Part.PartId, out Memory memory) && memory.Working;
            // Players who joined only see the inventory, so a recent change stands in for "working".
            if (_context.ShipStateRead == null || !_context.ShipStateRead.TryGetStatefulPart(_context.Part.PartId, out StatefulPart part)) return false;
            if (!ReferenceEquals(part.State, _last))
            {
                if (_last != null) _lastChange = Time.time;
                _last = part.State as StorageState;
            }
            return Time.time - _lastChange < Linger;
        }
    }

    /// <summary>Turns the drill bit or saw blade.</summary>
    public sealed class Spinner : WorkingPiece
    {
        private float _speed;
        private bool Saw => name.StartsWith("ma_spin_saw");
        private float TopSpeed => Saw ? 900f : 220f;
        protected override float Linger => 4f;
        /// <summary>A high whine for the saw, a low motor for the drill.</summary>
        protected override string Loop => Saw ? "event:/Tools/MiningLaserSpark" : "event:/Ships/DockingMagnet";

        private void Update()
        {
            bool working = Working();
            Hum(working);
            _speed = Mathf.MoveTowards(_speed, working ? TopSpeed : 0f, 2f * TopSpeed * Time.deltaTime);
            if (_speed > 0f) transform.Rotate(0f, -_speed * Time.deltaTime, 0f, Space.Self);
        }
    }

    /// <summary>Moves the Fuel Press's ram up and down.</summary>
    public sealed class Ram : WorkingPiece
    {
        private const float Stroke = 0.10f;
        private Vector3 _rest;
        private float _time;

        protected override void OnPlaced() => _rest = transform.localPosition;

        private void Update()
        {
            if (!Working() && _time <= 0f) return;
            // Always finishes its stroke, so it stops at the top.
            float before = _time;
            _time += Time.deltaTime / 1.5f;
            if (before < 0.5f && _time >= 0.5f) PlayOnce("event:/Ships/FuelAdded");
            if (_time >= 1f) _time = 0f;
            transform.localPosition = _rest + Vector3.down * (Stroke * Mathf.Sin(_time * Mathf.PI));
        }
    }

    /// <summary>Firelight in the Kiln and Smelter.</summary>
    public sealed class Fire : WorkingPiece
    {
        private Light _light;
        private float _heat;
        protected override string Loop => "event:/Players/JetpackThruster";

        protected override void OnPlaced()
        {
            var fire = new GameObject("MAFire") { layer = gameObject.layer };
            fire.transform.SetParent(transform, false);
            fire.transform.localPosition = GetComponent<MeshFilter>().sharedMesh.bounds.center;
            _light = fire.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.5f, 0.2f);
            _light.range = 3f;
            _light.enabled = false;
        }

        private void Update()
        {
            if (_light == null) return;
            bool working = Working();
            Hum(working);
            _heat = Mathf.MoveTowards(_heat, working ? 1f : 0f, Time.deltaTime);
            _light.enabled = _heat > 0f;
            _light.intensity = _heat * (2f + 0.5f * Mathf.PerlinNoise(Time.time * 5f, 0f));
        }
    }
}
