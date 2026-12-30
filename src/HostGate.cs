using FishNet;
using FishNet.Broadcast;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using HarmonyLib;
using Players.Services;
using Research;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Settings;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>
    /// Keeps this mod's parts and pipe sockets locked for a player whose host does not have the mod,
    /// so nobody can send the host a part it has never heard of. The host says hello every few seconds.
    /// </summary>
    internal static class HostGate
    {
        internal struct Hello : IBroadcast { public ushort Protocol; }

        private const ushort Protocol = 8;
        private static NetworkManager _network;
        private static bool _heard, _serialised, _warned;
        private static float _nextHello, _joinedAt = -1f;

        public static bool Allowed => GameRefs.IsServer || _heard;

        public static void Update()
        {
            NetworkManager network = InstanceFinder.NetworkManager;
            if (network == null || !(network.IsServerStarted || network.IsClientStarted))
            {
                _heard = _warned = false;
                _joinedAt = -1f;
                return;
            }
            if (!_serialised)
            {
                _serialised = true;
                GenericWriter<Hello>.SetWrite((Writer writer, Hello hello) => writer.WriteUInt16(hello.Protocol));
                GenericReader<Hello>.SetRead((Reader reader) => new Hello { Protocol = reader.ReadUInt16() });
            }
            if (network != _network)
            {
                _network = network;
                network.ClientManager.RegisterBroadcast<Hello>(OnHello);
                AnswerMenus();
            }
            if (network.IsServerStarted)
            {
                if (Time.unscaledTime < _nextHello) return;
                _nextHello = Time.unscaledTime + 3f;
                network.ServerManager.Broadcast(new Hello { Protocol = Protocol });
            }
            else if (!_heard && !_warned)
            {
                if (_joinedAt < 0f) _joinedAt = Time.unscaledTime;
                if (Time.unscaledTime - _joinedAt < 20f) return;
                _warned = true;
                Plugin.Log.Warning("The host does not have this version of Material Automation, so its parts are locked in this game.");
            }
        }

        /// <summary>
        /// A joined player's machine menu asks the host for its settings. SDModKit 1.3.3 only starts to listen when the host
        /// opens a menu, and until then joined players see "Waiting for the host's settings". This starts it right away.
        /// </summary>
        private static void AnswerMenus()
        {
            // The kit starts listening as the first thing in here. The rest needs an open menu, and there is none.
            try { ContentMenus.AfterShowMenu(null); }
            catch (System.Reflection.TargetException) { }
            catch (System.Exception error) { Plugin.Log.Warning("Joined players may have to wait for machine settings: " + error.Message); }
        }

        private static void OnHello(Hello hello, Channel channel)
        {
            if (hello.Protocol != Protocol) return;
            if (!_heard && !GameRefs.IsServer) Plugin.Log.Msg("The host has Material Automation. Its parts are available.");
            _heard = true;
        }
    }

    [HarmonyPatch(typeof(ResearchClientProxy), nameof(ResearchClientProxy.IsPartUnlocked))]
    internal static class LockParts
    {
        private static void Postfix(PartSettings part, ref bool __result)
        {
            if (!__result || HostGate.Allowed || part == null) return;
            ContentPartDef def = ContentRegistry.PartDef(part.id);
            if (def != null && !def.Attached && def.Pack != null && def.Pack.Id == Plugin.Guid) __result = false;
        }
    }

    [HarmonyPatch(typeof(PlayerShipSocketHoverTracker), nameof(PlayerShipSocketHoverTracker.SetSocket))]
    internal static class LockPipeSockets
    {
        private static bool Prefix(PlayerShipSocketHoverTracker __instance, IPartSocket partSocket)
        {
            if (partSocket == null || partSocket.Type != ItemCables.Item || HostGate.Allowed) return true;
            __instance.Clear();
            return false;
        }
    }
}
