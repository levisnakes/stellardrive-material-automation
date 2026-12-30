using HarmonyLib;
using SDModKit.Game;
using SDModKit.Content;
using Ships;
using Ships.Cables;
using Ships.Cables.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Services;
using Tools.Build;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>The build preview has no marker for item pipes and stops with an error. They get the marker of fluid pipes.</summary>
    [HarmonyPatch(typeof(SocketHighlightPreview), nameof(SocketHighlightPreview.UpdateVisuals))]
    internal static class PipeMarker
    {
        private static void Prefix(ref CableType cableType)
        {
            if (cableType == ItemCables.Item) cableType = CableType.Fluid;
        }
    }

    /// <summary>
    /// A cable in a player's hand whose other end sits on a part that is not drawn makes the game stop drawing every cable
    /// until it is let go. Such a cable is left out until its other end can be seen again.
    /// </summary>
    [HarmonyPatch(typeof(CablesVisuals), "UpdateHeldCableVisuals")]
    internal static class HeldCable
    {
        private static bool Prefix(CableData cableData, ShipsClientTracker ____ships)
            => Drawn(cableData.State.PlugA, ____ships) && Drawn(cableData.State.PlugB, ____ships);

        private static bool Drawn(CablePlugSocket plug, ShipsClientTracker ships)
            => plug.IsHeldByPlayer || (ships.TryGetVisualSocketTransform(plug.EntityPartSocket, out Transform socket) && socket != null);
    }
}
