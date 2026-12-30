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
}
