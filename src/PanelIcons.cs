using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SDModKit.Content;
using UnityEngine;
using UnityEngine.UI;

namespace MaterialAutomation
{
    /// <summary>
    /// SDModKit draws picture buttons only in menus of the "config" style. In the "panel" style, which hides the empty
    /// storage grid, such a row stays blank. This adds the buttons to those rows with SDModKit's own drawing code.
    /// </summary>
    [HarmonyPatch]
    internal static class PanelIcons
    {
        private static readonly MethodInfo DrawRows = Find(typeof(List<ConfigRow>));
        private static readonly MethodInfo DrawIcons = Find(typeof(Transform), typeof(List<ConfigIcon>));
        private static readonly FieldInfo Layout = AccessTools.Field(typeof(ContentConfigMenu), "_layout");

        // The names of these methods are scrambled, so they are found by what they take.
        private static MethodInfo Find(params System.Type[] takes)
        {
            MethodInfo[] found = typeof(ContentConfigMenu).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(takes)).ToArray();
            return found.Length == 1 ? found[0] : null;
        }

        private static bool Prepare() => DrawRows != null && DrawIcons != null && Layout != null;
        private static MethodBase TargetMethod() => DrawRows;

        private static void Postfix(List<ConfigRow> __0)
        {
            Transform grid = (Layout.GetValue(null) as MenuLayout)?.Grid;
            if (grid == null || __0 == null) return;
            var waiting = new Queue<ConfigRow>(__0.Where(r => r.Icons != null && r.Icons.Count > 0 && !string.IsNullOrEmpty(r.Label)));
            foreach (Transform row in grid.Cast<Transform>().ToList())
            {
                if (waiting.Count == 0) return;
                if (row.name != waiting.Peek().Label) continue;
                List<ConfigIcon> icons = waiting.Dequeue().Icons;
                if (row.Find("Icons") != null) continue; // SDModKit has drawn them itself.
                DrawIcons.Invoke(null, new object[] { row, icons });
                // Six 72 wide buttons to a line with gaps of 8, as SDModKit lays them out.
                int lines = (icons.Count + 5) / 6;
                LayoutElement size = row.GetComponent<LayoutElement>();
                if (size != null) size.minHeight = size.preferredHeight = lines * 80f + 4f;
            }
        }
    }
}
