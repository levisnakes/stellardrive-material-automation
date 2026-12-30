using System;

namespace MaterialAutomation
{
    public enum SplitMode { PrimaryFirst = 0, Alternate = 1, Overflow = 2 }

    /// <summary>The Priority Splitter's rules. No game services here, so the tests can run them outside the game.</summary>
    public static class Splitting
    {
        /// <summary>How many of the available items the primary side should be offered, and whether what is left over goes to the secondary side.</summary>
        public static void Plan(SplitMode mode, int available, int inPrimary, int reserve, bool oddToSecond, out int toFirst, out bool restToSecond)
        {
            restToSecond = true;
            switch (mode)
            {
                case SplitMode.Alternate: toFirst = available / 2 + (available % 2 == 1 && !oddToSecond ? 1 : 0); break;
                case SplitMode.Overflow:
                    toFirst = Math.Max(0, Math.Min(available, reserve - inPrimary));
                    break;
                default: toFirst = available; break;
            }
        }
    }
}
