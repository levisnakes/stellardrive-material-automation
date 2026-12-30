using System;

namespace MaterialAutomation
{
    /// <summary>How one shown item falls into the Trash Chute. No game services here, so the tests can run it outside the game.</summary>
    public static class TrashDrop
    {
        /// <summary>Heights on the model: where items appear, the rim of the bin, and where they come to rest inside it.</summary>
        public const float Top = 1.05f, Rim = 0.67f, Rest = 0.52f;
        /// <summary>Seconds to fall, and to shrink away afterwards.</summary>
        public const float Fall = 0.45f, Fade = 0.25f;
        /// <summary>The longest side of a shown item.</summary>
        public const float Size = 0.16f;

        public static bool Done(float age) => age >= Fall + Fade;

        public static float Height(float age)
        {
            float t = Math.Min(1f, Math.Max(0f, age / Fall));
            return Top + (Rest - Top) * t * t;
        }

        /// <summary>Grows in quickly above the bin, and shrinks to nothing only once it is inside.</summary>
        public static float Scale(float age)
        {
            if (age <= 0f || Done(age)) return 0f;
            return age < Fall ? Math.Min(1f, age / 0.1f) : 1f - (age - Fall) / Fade;
        }

        /// <summary>How many to show for this many destroyed.</summary>
        public static int Shown(int destroyed) => destroyed <= 0 ? 0 : destroyed < 3 ? 1 : destroyed < 10 ? 2 : 3;
    }
}
