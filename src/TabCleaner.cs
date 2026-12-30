using System;
using System.Collections.Generic;
using System.Linq;

namespace MaterialAutomation
{
    /// <summary>Works out which build tabs should change. No game types here, so the tests can run it outside the game.</summary>
    public static class TabCleaner
    {
        /// <summary>
        /// The rows a tab should show, without the parts that already have a home in this mod's own tab.
        /// Null means leave the tab as it is. No rows means the tab held nothing else and can go.
        /// </summary>
        public static T[][] Clean<T>(T[][] rows, Func<T, bool> hasHome)
        {
            if (rows == null || !rows.Any(row => row != null && row.Any(hasHome))) return null;
            var kept = new List<T[]>();
            foreach (T[] row in rows)
            {
                if (row == null) continue;
                T[] rest = row.Where(part => !hasHome(part)).ToArray();
                if (rest.Length > 0) kept.Add(rest);
            }
            return kept.ToArray();
        }
    }
}
