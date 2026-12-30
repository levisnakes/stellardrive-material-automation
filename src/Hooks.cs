using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using Ships.Parts.Common;
using Ships.Parts.Common.Model;
using Ships.Services;
using Ships.Parts.Common.Utils;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Asks the ship's power cables for the laser turret's share before power is handed out.</summary>
    [HarmonyPatch(typeof(TrackedShipServer), nameof(TrackedShipServer.WritePowerRequests))]
    internal static class PowerRequests
    {
        private static void Postfix(TrackedShipServer __instance, float deltaTime)
        {
            PowerServerTracker power = null;
            foreach (ContentPart part in ContentRuntime.PartsOn(__instance))
            {
                if (part.Def == null || part.Def.Asset != LaserTurret.PartAsset) continue;
                if (!Machines.TryGet(part.ShipId, part.PartId, out Memory memory) || !memory.Working) continue;
                if (power == null) power = GameRefs.Service<PowerServerTracker>();
                if (power != null && power.TryGetGroupFromSocket(new EntityPartSocket(part.ShipId, part.PartId, 1), out PowerGroupServerState state))
                    state.TotalPowerNeeded += LaserTurret.Watts * deltaTime;
            }
        }
    }

    internal static class MonitorSignal
    {
        public static bool IsOutput(EntityPartSocket socket)
        {
            if (socket.Socket.SocketId != StockMonitor.SignalSocket) return false;
            ShipsServerTracker ships = GameRefs.Service<ShipsServerTracker>();
            TrackedShipServer ship = ships == null ? null : ships.GetShip(socket.EntityId);
            if (ship == null || !ship.TryGetStatefulPart(socket.Socket.PartId, out StatefulPart part)) return false;
            ContentPartDef def = ContentRegistry.PartDef(part.Settings.id);
            return def != null && def.Asset == "MAStockMonitor";
        }
    }

    [HarmonyPatch(typeof(SignalConnectionGroupValues), "GetSocketSignal")]
    internal static class MonitorValue
    {
        private static void Postfix(EntityPartSocket entityPartSocket, ref double __result)
        {
            if (MonitorSignal.IsOutput(entityPartSocket))
                __result = Machines.TryGet(entityPartSocket.EntityId, entityPartSocket.Socket.PartId, out Memory memory) && memory.On ? 1.0 : 0.0;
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
                    if (part.Def == null || part.Def.Asset != "MAStockMonitor") continue;
                    var socket = new EntityPartSocket(part.ShipId, part.PartId, StockMonitor.SignalSocket);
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

    /// <summary>Turns the auger while its machine is working.</summary>
    public sealed class Spinner : MonoBehaviour, IContextAwarePart
    {
        private ShipPartContext _context;
        private bool _placed;
        private float _speed;
        private float TopSpeed => name.StartsWith("ma_spin_saw") ? 900f : 220f;
        private StorageState _last;
        private float _lastChange = -100f;

        public void SetContext(ShipPartContext context)
        {
            _context = context;
            _placed = true;
        }

        private void Update()
        {
            _speed = Mathf.MoveTowards(_speed, _placed && Working() ? TopSpeed : 0f, 2f * TopSpeed * Time.deltaTime);
            if (_speed > 0f) transform.Rotate(0f, -_speed * Time.deltaTime, 0f, Space.Self);
        }

        private bool Working()
        {
            if (GameRefs.IsServer) return Machines.TryGet(_context.Part.ShipId, _context.Part.PartId, out Memory memory) && memory.Working;
            // Players who joined only see the inventory, so a recent change stands in for "working".
            if (_context.ShipStateRead == null || !_context.ShipStateRead.TryGetStatefulPart(_context.Part.PartId, out StatefulPart part)) return false;
            if (!ReferenceEquals(part.State, _last))
            {
                if (_last != null) _lastChange = Time.time;
                _last = part.State as StorageState;
            }
            return Time.time - _lastChange < 20f;
        }
    }
}
