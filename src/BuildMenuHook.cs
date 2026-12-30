using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SDModKit.Content;
using Ships.Interface.Settings;
using UI.BuildMenu;

namespace MaterialAutomation
{
    /// <summary>
    /// SDModKit adds this mod's tabs when the build menu starts. Demo Unlock All looks before that, finds the drill and saw
    /// in no tab, and lists them in a tab of its own. This runs after both and shows each part only once.
    /// </summary>
    [HarmonyPatch(typeof(BuildMenu), "Start")]
    internal static class OneTabPerPart
    {
        private static readonly HashSet<string> Homes = new HashSet<string> { "Automation", "Factory", "Fluids" };

        [HarmonyPriority(Priority.Last)]
        private static void Prefix(ref BuildMenuTabConfig[] ___tabsConfig)
        {
            if (___tabsConfig == null) return;
            var housed = new HashSet<int>(___tabsConfig.Where(t => t != null && Homes.Contains(t.name) && t.rows != null)
                .SelectMany(t => t.rows).Where(r => r?.parts != null).SelectMany(r => r.parts)
                .Where(p => p != null && PartSetup.IsOurs(p.id)).Select(p => (int)p.id));
            if (housed.Count == 0) return;
            var tabs = new List<BuildMenuTabConfig>();
            foreach (BuildMenuTabConfig tab in ___tabsConfig)
            {
                PartSettings[][] rows = tab == null || Homes.Contains(tab.name) ? null
                    : TabCleaner.Clean(tab.rows?.Select(r => r?.parts).ToArray(), p => p != null && housed.Contains(p.id));
                if (rows == null) tabs.Add(tab);
                else if (rows.Length > 0)
                    tabs.Add(new BuildMenuTabConfig { name = tab.name, icon = tab.icon, rows = rows.Select(r => new BuildMenuTabConfig.BuildMenuRow { parts = r }).ToArray() });
            }
            AddDockingDoor(tabs);
            ___tabsConfig = tabs.ToArray();
        }

        /// <summary>The game has a docking door but may show it in no tab. The Fluid Dock needs it, so then it goes next to the dock.</summary>
        private static void AddDockingDoor(List<BuildMenuTabConfig> tabs)
        {
            PartSettings door = SDModKit.Game.PartLookup.ById(PartSetup.DockingDoor);
            if (door == null || tabs.Any(t => t?.rows != null && t.rows.Any(r => r?.parts != null && r.parts.Any(p => p != null && p.id == door.id)))) return;
            BuildMenuTabConfig.BuildMenuRow row = tabs.Where(t => t != null && t.name == "Fluids" && t.rows != null).SelectMany(t => t.rows)
                .FirstOrDefault(r => r?.parts != null && r.parts.Any(p => p != null && p.id == ContentRegistry.PartByAsset(FluidDock.PartAsset)?.id));
            if (row != null) row.parts = row.parts.Concat(new[] { door }).ToArray();
        }
    }
}
