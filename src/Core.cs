using System.Collections.Generic;
using System.Linq;
using Ships.Interface.Model.Parts.StateTypes;

namespace MaterialAutomation
{
    /// <summary>What a laser core does for the turret holding it. No game services here, so the tests can run it outside the game.</summary>
    public sealed class Core
    {
        public const uint Laser = 27113, Star = 27114;

        public uint Id;
        public float Range;
        public float Watts;
        /// <summary>How many of the nearest rocks are looked at. More, because a longer range holds more rocks.</summary>
        public int Looks;

        /// <summary>A turret without a core.</summary>
        public static readonly Core None = new Core { Id = 0, Range = 50f, Watts = 3000f, Looks = 32 };
        /// <summary>Best first.</summary>
        public static readonly Core[] All =
        {
            new Core { Id = Star, Range = 100f, Watts = 5000f, Looks = 96 },
            new Core { Id = Laser, Range = 75f, Watts = 4000f, Looks = 64 }
        };

        public static bool Is(uint item) => All.Any(c => c.Id == item);

        /// <summary>The best core in an inventory. Several cores do not add up.</summary>
        public static Core In(IStoragePart storage)
            => storage == null ? None : All.FirstOrDefault(c => ItemLogic.Count(storage, c.Id) > 0) ?? None;
    }
}
