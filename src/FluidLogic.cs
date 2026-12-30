using System;

namespace MaterialAutomation
{
    /// <summary>Fluid sums. No game services here, so the tests can run them outside the game.</summary>
    public static class FluidLogic
    {
        /// <summary>How much moves from the first network to the second to even out their pressure. Below 0 it flows the other way.</summary>
        public static float Even(float amountA, float capacityA, float amountB, float capacityB, float most)
        {
            if (capacityA <= 0f || capacityB <= 0f) return 0f;
            float both = capacityA + capacityB;
            // Half of what would even them out, so the flow settles instead of swinging back and forth.
            float move = (amountA * capacityB - amountB * capacityA) / both * 0.5f;
            if (move >= 0f) return Math.Max(0f, Math.Min(Math.Min(move, most), Math.Min(amountA, capacityB - amountB)));
            return -Math.Max(0f, Math.Min(Math.Min(-move, most), Math.Min(amountB, capacityA - amountA)));
        }

        /// <summary>Two networks may only be joined when they hold the same fluid, or one holds none.</summary>
        public static bool SameFluid(uint a, uint b)
            => a == 0 || b == 0 || a == b;

        /// <summary>How much a dock may send: the source keeps its reserve and the other side is only filled to its limit.</summary>
        public static float Dock(float source, float reserve, float dest, float destCapacity, float maxFill, float most)
            => Math.Max(0f, Math.Min(most, Math.Min(source - Math.Max(0f, reserve), Math.Min(destCapacity * Math.Min(1f, Math.Max(0f, maxFill)), destCapacity) - dest)));

        /// <summary>Like ItemLogic.Refill, for amounts that are not whole.</summary>
        public static bool Refill(bool wasOn, float level, float low, float high)
        {
            if (high < low) high = low;
            if (level < low) return true;
            if (level >= high) return false;
            return wasOn;
        }
    }
}
