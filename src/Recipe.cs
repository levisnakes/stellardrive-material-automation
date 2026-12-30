using System;
using System.Collections.Generic;
using System.Linq;
using Ships.Interface.Model.Parts.StateTypes;

namespace MaterialAutomation
{
    /// <summary>What a processing machine turns into what. No game services here, so the tests can run it outside the game.</summary>
    public sealed class Recipe
    {
        public const uint Steel = 27112;

        public string Asset;
        public (uint Id, int Count)[] Inputs;
        public uint Output;
        public int Made;
        public float Seconds;
        public float Watts;
        /// <summary>How much of the main ingredient to leave in the chests unless the player changes it.</summary>
        public int Leave;

        public static readonly Recipe Kiln = new Recipe { Asset = "MAKiln", Inputs = new[] { (110u, 2) }, Output = Fuel.Charcoal, Made = 1, Seconds = 4f, Leave = 20 };
        public static readonly Recipe Press = new Recipe { Asset = "MAFuelPress", Inputs = new[] { (Fuel.Charcoal, 4), (103u, 1) }, Output = Fuel.StarFuel, Made = 4, Seconds = 12f, Watts = 800f };
        public static readonly Recipe Smelter = new Recipe { Asset = "MASmelter", Inputs = new[] { (101u, 2), (Fuel.Charcoal, 1) }, Output = Steel, Made = 1, Seconds = 6f, Watts = 2000f };
        public static readonly Recipe[] All = { Kiln, Press, Smelter };

        public static Recipe Of(string asset) => asset == null ? null : All.FirstOrDefault(r => r.Asset == asset);

        /// <summary>The first ingredient there is too little of, or 0.</summary>
        public uint Missing(IStoragePart storage)
        {
            foreach (var input in Inputs) if (ItemLogic.Count(storage, input.Id) < input.Count) return input.Id;
            return 0;
        }

        /// <summary>Swaps the ingredients for the product. Changes nothing when something is missing or there is no room.</summary>
        public bool TryMake(ref IStoragePart storage, Func<uint, int> maxStack)
        {
            if (Missing(storage) != 0) return false;
            IStoragePart after = storage;
            foreach (var input in Inputs) ItemLogic.Remove(ref after, input.Id, input.Count);
            if (ItemLogic.Add(ref after, Output, Made, maxStack(Output)) < Made) return false;
            storage = after;
            return true;
        }
    }
}
