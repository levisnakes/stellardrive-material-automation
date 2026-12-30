using System;
using System.Collections.Generic;
using System.Linq;
using Ships.Interface.Model.Parts.StateTypes;

namespace MaterialAutomation
{
    /// <summary>The numbers of every manufactured item. They are saved in worlds, so they never change.</summary>
    public static class Goods
    {
        public const uint Steel = 27112, Plate = 27115, Wire = 27116, Component = 27117, Motor = 27118, Frame = 27119,
            StrongGlass = 27120, Alloy = 27121, Circuit = 27122, Processor = 27123, AdvancedFrame = 27124;
        /// <summary>Items of the game and of Demo Unlock All.</summary>
        public const uint Iron = 101, Glass = 102, Shard = 103, Aluminum = 104, Hydrogen = 106, Oxygen = 108, Ice = 109, Wood = 110, Ethanol = 111, Copper = 112, Coal = 9400;
        public static readonly uint[] New = { Plate, Wire, Component, Motor, Frame, StrongGlass, Alloy, Circuit, Processor, AdvancedFrame };
    }

    /// <summary>One amount of fluid a recipe gives, and the socket it leaves through.</summary>
    public struct FluidOut
    {
        public uint Id;
        public float Amount;
        public byte Socket;
        public FluidOut(uint id, float amount, byte socket) { Id = id; Amount = amount; Socket = socket; }
    }

    /// <summary>A machine that follows recipes. Industrial machines follow the recipes of the small one, faster.</summary>
    public sealed class Kind
    {
        public string Asset;
        /// <summary>The machine whose recipes it follows.</summary>
        public string Like;
        public float Speed = 1f;
        /// <summary>Power it needs whatever it makes, or 0 to take the recipe's.</summary>
        public float Watts;
        /// <summary>How many times more it holds ready than the small machine.</summary>
        public int Buffer = 1;

        public static readonly Kind[] All =
        {
            new Kind { Asset = "MAKiln" }, new Kind { Asset = "MAFuelPress" }, new Kind { Asset = "MASmelter" },
            new Kind { Asset = "MAMechanicalPress" }, new Kind { Asset = "MAWireMill" }, new Kind { Asset = "MAAssembler" }, new Kind { Asset = "MAAlloyFoundry" },
            new Kind { Asset = "MAIndustrialAssembler", Like = "MAAssembler", Speed = 4f, Watts = 5000f, Buffer = 3 },
            new Kind { Asset = "MAIndustrialSmelter", Like = "MASmelter", Speed = 4f, Watts = 6000f, Buffer = 3 },
            new Kind { Asset = "MAIndustrialKiln", Like = "MAKiln", Speed = 4f, Watts = 500f, Buffer = 3 },
            new Kind { Asset = "MAIndustrialDistiller", Buffer = 2 },
            new Kind { Asset = "MAElectrolyzer" },
            new Kind { Asset = "MAIndustrialElectrolyzer", Like = "MAElectrolyzer", Speed = 4f, Watts = 7000f, Buffer = 4 }
        };
        private static readonly Dictionary<string, Kind> ByAsset = All.ToDictionary(k => k.Asset);

        public static Kind Of(string asset) => asset != null && ByAsset.TryGetValue(asset, out Kind kind) ? kind : null;
        public string Recipes => Like ?? Asset;
        public float WattsFor(Recipe recipe) => Watts > 0f ? Watts : recipe.Watts;
        public float SecondsFor(Recipe recipe) => recipe.Seconds / Speed;
        /// <summary>Rounds of ingredients to hold. Fast recipes hold more, so they never wait for the next delivery.</summary>
        public int Rounds(Recipe recipe) => recipe.Ready <= 1 && Speed <= 1f ? recipe.Ready : Math.Max(recipe.Ready * Buffer, (int)Math.Ceiling(1.5f / SecondsFor(recipe)) + 1);
        /// <summary>How much of a fluid the machine itself can hold until the pipes take it.</summary>
        public float Tank(FluidOut fluid) => fluid.Amount * 2f * Buffer;
    }

    /// <summary>What a processing machine turns into what. No game services here, so the tests can run it outside the game.</summary>
    public sealed class Recipe
    {
        public const uint Steel = Goods.Steel;

        public string Asset;
        public (uint Id, int Count)[] Inputs;
        /// <summary>The item it makes, or 0 when it only gives fluids.</summary>
        public uint Output;
        public int Made;
        public FluidOut[] Fluids = Array.Empty<FluidOut>();
        public float Seconds;
        public float Watts;
        /// <summary>How much of the main ingredient to leave in the chests unless the player changes it.</summary>
        public int Leave;
        /// <summary>How many there should be before the machine stops, unless the player changes it.</summary>
        public int Stop = 40;
        /// <summary>How many rounds of ingredients to hold ready.</summary>
        public int Ready = 3;
        /// <summary>Research needed besides the machine itself, or 0.</summary>
        public ushort Research;
        /// <summary>The number a machine's choice is saved as.</summary>
        public uint Choice => Output != 0 ? Output : Inputs[0].Id;

        public static readonly Recipe Kiln = new Recipe { Asset = "MAKiln", Inputs = new[] { (110u, 2) }, Output = Fuel.Charcoal, Made = 1, Seconds = 4f, Leave = 20 };
        public static readonly Recipe Press = new Recipe { Asset = "MAFuelPress", Inputs = new[] { (Fuel.Charcoal, 4), (103u, 1) }, Output = Fuel.StarFuel, Made = 4, Seconds = 12f, Watts = 800f };
        public static readonly Recipe Smelter = new Recipe { Asset = "MASmelter", Inputs = new[] { (101u, 2), (Fuel.Charcoal, 1) }, Output = Steel, Made = 1, Seconds = 6f, Watts = 2000f };
        public static readonly Recipe LaserCore = new Recipe { Asset = "MASmelter", Inputs = new[] { (Steel, 10), (102u, 10), (112u, 5) }, Output = Core.Laser, Made = 1, Seconds = 20f, Watts = 2000f, Stop = 1, Ready = 1, Research = 27107 };
        public static readonly Recipe StarCore = new Recipe { Asset = "MASmelter", Inputs = new[] { (Core.Laser, 1), (Steel, 5), (103u, 5) }, Output = Core.Star, Made = 1, Seconds = 40f, Watts = 2000f, Stop = 1, Ready = 1, Research = 27108 };

        public static readonly Recipe Plate = new Recipe { Asset = "MAMechanicalPress", Inputs = new[] { (Steel, 1) }, Output = Goods.Plate, Made = 2, Seconds = 3f, Watts = 1000f, Stop = 100 };
        public static readonly Recipe Wire = new Recipe { Asset = "MAWireMill", Inputs = new[] { (Goods.Copper, 1) }, Output = Goods.Wire, Made = 4, Seconds = 3f, Watts = 800f, Stop = 100 };
        public static readonly Recipe Component = Assemble(Goods.Component, 2, 5f, 40, 0, (Goods.Plate, 2), (Goods.Copper, 1));
        public static readonly Recipe Motor = Assemble(Goods.Motor, 1, 8f, 20, 0, (Goods.Wire, 4), (Goods.Plate, 2), (Goods.Component, 1));
        public static readonly Recipe Frame = Assemble(Goods.Frame, 1, 10f, 10, 0, (Goods.Plate, 6), (Goods.Component, 2));
        public static readonly Recipe Circuit = Assemble(Goods.Circuit, 1, 6f, 20, 27113, (Goods.Wire, 4), (Goods.Glass, 1), (Goods.Aluminum, 1));
        public static readonly Recipe Unit = Assemble(Goods.Processor, 1, 12f, 10, 27118, (Goods.Circuit, 2), (Goods.Wire, 4), (Goods.StrongGlass, 1));
        public static readonly Recipe AdvancedFrame = Assemble(Goods.AdvancedFrame, 1, 15f, 5, 27118, (Goods.Frame, 1), (Goods.Alloy, 4), (Goods.Motor, 2));
        public static readonly Recipe StrongGlass = new Recipe { Asset = "MAAlloyFoundry", Inputs = new[] { (Goods.Glass, 4), (Goods.Plate, 1) }, Output = Goods.StrongGlass, Made = 2, Seconds = 6f, Watts = 3000f };
        public static readonly Recipe Alloy = new Recipe { Asset = "MAAlloyFoundry", Inputs = new[] { (Goods.Aluminum, 3), (Steel, 1) }, Output = Goods.Alloy, Made = 2, Seconds = 8f, Watts = 3000f };

        /// <summary>Four times the game's own distiller, with the same yield: 0.8 from a piece of wood, twice that from coal.</summary>
        public static readonly Recipe Ethanol = new Recipe { Asset = "MAIndustrialDistiller", Inputs = new[] { (Goods.Wood, 1) }, Fluids = new[] { new FluidOut(Goods.Ethanol, 0.8f, 4) }, Seconds = 1.25f, Watts = 1400f };
        public static readonly Recipe CoalEthanol = new Recipe { Asset = "MAIndustrialDistiller", Inputs = new[] { (Goods.Coal, 1) }, Fluids = new[] { new FluidOut(Goods.Ethanol, 1.6f, 4) }, Seconds = 2.5f, Watts = 1400f };
        /// <summary>One of these keeps one Hydrogen Thruster at full thrust.</summary>
        public static readonly Recipe Electrolysis = new Recipe { Asset = "MAElectrolyzer", Inputs = new[] { (Goods.Ice, 1) }, Fluids = new[] { new FluidOut(Goods.Hydrogen, 2f, 4), new FluidOut(Goods.Oxygen, 1f, 5) }, Seconds = 10f, Watts = 2000f };

        public static readonly Recipe[] All =
        {
            Kiln, Press, Smelter, LaserCore, StarCore, Plate, Wire, Component, Motor, Frame, Circuit, Unit, AdvancedFrame, StrongGlass, Alloy, Ethanol, CoalEthanol, Electrolysis
        };
        private static readonly Dictionary<string, Recipe[]> ByMachine = Kind.All.ToDictionary(k => k.Asset, k => All.Where(r => r.Asset == k.Recipes).ToArray());

        private static Recipe Assemble(uint output, int made, float seconds, int stop, ushort research, params (uint, int)[] inputs)
            => new Recipe { Asset = "MAAssembler", Inputs = inputs, Output = output, Made = made, Seconds = seconds, Watts = 1500f, Stop = stop, Research = research };

        /// <summary>Everything a machine can make. The first is what it makes unless the player picks another.</summary>
        public static Recipe[] Choices(string asset) => asset != null && ByMachine.TryGetValue(asset, out Recipe[] found) ? found : Array.Empty<Recipe>();

        public static Recipe Of(string asset) { Recipe[] all = Choices(asset); return all.Length == 0 ? null : all[0]; }

        /// <summary>What a machine is set to make, or null for a part that makes nothing.</summary>
        public static Recipe Chosen(string asset, uint choice)
        {
            Recipe[] all = Choices(asset);
            foreach (Recipe recipe in all) if (recipe.Choice == choice) return recipe;
            return all.Length == 0 ? null : all[0];
        }

        public bool Uses(uint item) { foreach (var i in Inputs) if (i.Id == item) return true; return false; }

        /// <summary>The name a setting is saved under. The first recipe keeps the plain name, so machines already built keep their settings.</summary>
        public string Key(string name) => this == Of(Asset) ? name : name + Choice;

        /// <summary>The first ingredient there is too little of, or 0.</summary>
        public uint Missing(IStoragePart storage)
        {
            foreach (var input in Inputs) if (ItemLogic.Count(storage, input.Id) < input.Count) return input.Id;
            return 0;
        }

        public int Needs(uint item) { foreach (var i in Inputs) if (i.Id == item) return i.Count; return 0; }

        /// <summary>Swaps the ingredients for the product. Changes nothing when something is missing or there is no room.</summary>
        public bool TryMake(ref IStoragePart storage, Func<uint, int> maxStack)
        {
            if (Missing(storage) != 0) return false;
            IStoragePart after = storage;
            foreach (var input in Inputs) ItemLogic.Remove(ref after, input.Id, input.Count);
            if (Output != 0 && ItemLogic.Add(ref after, Output, Made, maxStack(Output)) < Made) return false;
            storage = after;
            return true;
        }

        /// <summary>The first fluid the machine has no room for, or -1. Fluids the player chose to throw away never block.</summary>
        public int Blocked(float[] tanks, Kind kind, bool[] discard)
        {
            for (int i = 0; i < Fluids.Length; i++)
                if (!discard[i] && tanks[i] + Fluids[i].Amount > kind.Tank(Fluids[i]) + 1e-4f) return i;
            return -1;
        }

        /// <summary>Puts one round of fluids in the machine's own tanks. Only a fluid marked for discarding is ever lost.</summary>
        public void Pour(float[] tanks, Kind kind, bool[] discard)
        {
            for (int i = 0; i < Fluids.Length; i++)
            {
                float after = tanks[i] + Fluids[i].Amount;
                tanks[i] = discard[i] ? Math.Min(after, kind.Tank(Fluids[i])) : after;
            }
        }
    }
}
