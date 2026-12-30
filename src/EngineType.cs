namespace MaterialAutomation
{
    /// <summary>How one of the mod's fluid engines burns. No game services here, so the tests can run it outside the game.</summary>
    public sealed class EngineType
    {
        public string Asset;
        public float Thrust;
        /// <summary>The two fluids it burns, in any order on its sockets, and how much of each per second at full thrust.</summary>
        public uint FuelA, FuelB;
        public float RateA, RateB;

        /// <summary>The game's own chemical thruster, for comparison.</summary>
        public const float GameThrust = 7800f, GameRate = 0.05f;

        public static readonly EngineType Chemical = new EngineType { Asset = "MAIndustrialThruster", Thrust = 15000f, FuelA = Goods.Ethanol, FuelB = Goods.Oxygen, RateA = 0.08f, RateB = 0.08f };
        public static readonly EngineType Hydrogen = new EngineType { Asset = "MAHydrogenThruster", Thrust = 25000f, FuelA = Goods.Hydrogen, FuelB = Goods.Oxygen, RateA = 0.2f, RateB = 0.1f };
        public static readonly EngineType[] All = { Chemical, Hydrogen };

        /// <summary>Whether the two pipes hold the right pair, and which of them holds the first fuel.</summary>
        public bool Match(uint first, uint second, out bool swapped)
        {
            swapped = first == FuelB && second == FuelA;
            return swapped || first == FuelA && second == FuelB;
        }

        /// <summary>The number the game multiplies by its own chemical thrust.</summary>
        public float Strength(float level) => level * Thrust / GameThrust;
    }
}
