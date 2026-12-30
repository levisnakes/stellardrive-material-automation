using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;

namespace MaterialAutomation
{
    /// <summary>How one solid fuel burns, compared with wood.</summary>
    public sealed class Fuel
    {
        public const uint Wood = 110, Charcoal = 27110, StarFuel = 27111;
        /// <summary>Seconds one piece of wood lasts at full output, from the game.</summary>
        public const float ThrusterSeconds = 20f, GeneratorSeconds = 10f;

        public uint Id;
        /// <summary>Thrust or watts, where wood is 1.</summary>
        public float Power;
        /// <summary>How long a piece lasts, where wood is 1.</summary>
        public float Life;

        /// <summary>Best first.</summary>
        public static readonly Fuel[] All =
        {
            new Fuel { Id = StarFuel, Power = 2f, Life = 3f },
            new Fuel { Id = Charcoal, Power = 1.5f, Life = 2f },
            new Fuel { Id = Wood, Power = 1f, Life = 1f }
        };

        /// <summary>The Blast Thruster gets twice the thrust from a fuel, burns it twice as fast, and refuses anything weaker than charcoal.</summary>
        private static readonly Fuel[] Blast = All.Where(f => f.Id != Wood).Select(f => new Fuel { Id = f.Id, Power = f.Power * 2f, Life = f.Life / 2f }).ToArray();
        /// <summary>Fuels from other mods, such as coal, that the game treats as wood.</summary>
        private static readonly Fuel LikeWood = new Fuel { Power = 1f, Life = 1f };

        public static bool IsOurs(uint id) => id == Charcoal || id == StarFuel;

        /// <summary>How this fuel burns, or null when the machine cannot burn it.</summary>
        public static Fuel Of(uint id, bool blast) => (blast ? Blast : All).FirstOrDefault(f => f.Id == id) ?? (blast || id == 0 ? null : LikeWood);

        /// <summary>The fuel that is alight, or the next one to be lit. 0 when there is none.</summary>
        public static uint Current(InventorySlot slot, float partial, uint alight)
        {
            uint waiting = slot.HasItem && slot.Quantity > 0 ? slot.ItemId : 0;
            if (partial <= 0f) return waiting;
            // After loading a world nobody remembers which fuel was alight, so the one waiting is the best guess.
            return alight != 0 ? alight : waiting != 0 ? waiting : Wood;
        }

        /// <summary>
        /// Burns fuel for a moment. The piece that is alight is finished before a new one is taken, so changing fuel
        /// halfway neither wastes nor upgrades it. Returns the output, where 1 is full power on wood.
        /// </summary>
        public static float Burn(ref InventorySlot slot, ref float partial, ref uint alight, float throttle, float seconds, float woodSeconds, bool blast)
        {
            if (throttle <= 0f || seconds <= 0f) return 0f;
            float left = seconds, output = 0f;
            for (int step = 0; step < 4 && left > 1e-6f; step++)
            {
                if (partial <= 0f)
                {
                    if (!slot.HasItem || slot.Quantity == 0 || Of(slot.ItemId, blast) == null) break;
                    alight = slot.ItemId;
                    partial = 1f;
                    slot = slot.Quantity > 1 ? new InventorySlot { HasItem = true, ItemId = slot.ItemId, Quantity = (byte)(slot.Quantity - 1) } : default(InventorySlot);
                }
                Fuel fuel = Of(alight, blast);
                if (fuel == null) { partial = 0f; continue; }
                float rate = throttle / (woodSeconds * fuel.Life);
                float time = Math.Min(left, partial / rate);
                partial = time < left ? 0f : Math.Max(0f, partial - rate * time);
                output += fuel.Power * throttle * time;
                left -= time;
            }
            return output / seconds;
        }

        /// <summary>
        /// Which fuel to put in now: the best allowed one there is. When the machine still holds another fuel, nothing
        /// is added until that has run out, because a machine has room for one kind. Returns 0 for nothing.
        /// </summary>
        public static uint Choose(uint holding, bool blast, Func<uint, bool> allowed, Func<uint, bool> available)
        {
            foreach (Fuel fuel in All)
                if (allowed(fuel.Id) && Of(fuel.Id, blast) != null && available(fuel.Id))
                    return holding == 0 || holding == fuel.Id ? fuel.Id : 0;
            return 0;
        }
    }

    /// <summary>What one piece gives in the Industrial Generator: about a quarter more energy than in the game's own, and much faster.</summary>
    public sealed class PowerFuel
    {
        public uint Id;
        public float Watts;
        public float Seconds;
        public float Joules => Watts * Seconds;

        /// <summary>Best first.</summary>
        public static readonly PowerFuel[] All =
        {
            new PowerFuel { Id = Fuel.StarFuel, Watts = 35000f, Seconds = 60f / 7f },
            new PowerFuel { Id = Fuel.Charcoal, Watts = 20000f, Seconds = 7.5f },
            new PowerFuel { Id = Goods.Coal, Watts = 20000f, Seconds = 5f },
            new PowerFuel { Id = Fuel.Wood, Watts = 12000f, Seconds = 25f / 6f }
        };

        public static PowerFuel Of(uint id)
        {
            foreach (PowerFuel fuel in All) if (fuel.Id == id) return fuel;
            return null;
        }
    }

    /// <summary>The fire in an Industrial Generator. No game services here, so the tests can run it outside the game.</summary>
    public sealed class GeneratorState
    {
        /// <summary>The fuel that is alight and the energy left in it.</summary>
        public uint Alight;
        public float Heat;
        /// <summary>Power promised to the cables for this moment.</summary>
        public float Offer;
        public float Output;

        /// <summary>Burns for the power that was really used. take gives the next piece of fuel, or 0 when there is none.</summary>
        public void Burn(float joules, Func<uint> take)
        {
            for (int i = 0; i < 8 && joules > 0f; i++)
            {
                if (Heat <= 0f)
                {
                    PowerFuel next = PowerFuel.Of(take());
                    if (next == null) { Alight = 0; return; }
                    Alight = next.Id;
                    Heat = next.Joules;
                }
                float now = Math.Min(Heat, joules);
                Heat -= now;
                joules -= now;
                if (Heat <= 1e-3f) Heat = 0f;
            }
        }

        /// <summary>What it can give in the next moment. Never more than the fuel in it holds.</summary>
        public float Promise(uint next, float seconds)
        {
            PowerFuel fuel = PowerFuel.Of(Heat > 0f ? Alight : next);
            if (fuel == null) return 0f;
            float held = Heat + (PowerFuel.Of(next)?.Joules ?? 0f);
            return Math.Min(fuel.Watts, held / Math.Max(seconds, 1e-4f));
        }
    }
}
