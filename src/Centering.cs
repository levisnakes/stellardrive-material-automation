using HarmonyLib;
using SDModKit.Content;
using Ships.Interface.Settings;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>
    /// The game places parts in quarter-tile steps, but shifts them by an eighth when a part lists a size under one tile, so such a part can never
    /// sit in the middle. Its own chests and thrusters list a full tile. The room a part really takes up is kept separately and does not change.
    /// </summary>
    [HarmonyPatch(typeof(ContentBuilder), nameof(ContentBuilder.Configure))]
    internal static class CenterOnTiles
    {
        private static void Postfix(ContentPartDef def, PartSettings settings)
        {
            if (def != null && settings != null && PartSetup.IsOurs(def.Asset)) settings.size = Vector3.one;
        }
    }
}
