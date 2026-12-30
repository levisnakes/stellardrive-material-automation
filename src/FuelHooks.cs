using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Items.Model;
using Players.Inventory;
using Players.Network;
using SDModKit.Content;
using SDModKit.Game;
using Ships;
using Ships.Cables;
using Ships.Cables.Power;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Interface.Settings;
using Ships.Interface.Model.State;
using Ships.Parts.WoodPowerGenerator;
using Ships.Parts.WoodThruster;
using Ships.Services;
using UnityEngine;
using PartKey = System.ValueTuple<uint, ushort>;

namespace MaterialAutomation
{
    /// <summary>Remembers which fuel is alight in each thruster and generator. The game only remembers how much is left of it.</summary>
    internal static class Burners
    {
        public const string BlastAsset = "MABlastThruster";
        private static readonly Dictionary<PartKey, uint> Alight = new Dictionary<PartKey, uint>();

        /// <summary>A machine as it was just before the game burned its fuel as if it were wood.</summary>
        internal struct Before { public ushort Part; public InventorySlot Slot; public float Partial; public uint Alight; public bool Blast; }

        public static void Clear() => Alight.Clear();

        public static bool IsBlast(PartSettings settings)
        {
            ContentPartDef def = settings == null ? null : ContentRegistry.PartDef(settings.id);
            return def != null && !def.Attached && def.Asset == BlastAsset;
        }

        public static uint AlightIn(uint ship, ushort part) => Alight.TryGetValue((ship, part), out uint id) ? id : 0;

        /// <summary>Lists the machines that burn something the game does not know. The rest are left entirely to the game.</summary>
        public static void Note(uint ship, StatefulPart part, InventorySlot slot, float partial, bool blast, List<Before> special)
        {
            uint alight = Fuel.Current(slot, partial, AlightIn(ship, part.Id));
            Alight[(ship, part.Id)] = alight;
            if (blast || Fuel.IsOurs(alight) || (slot.HasItem && Fuel.IsOurs(slot.ItemId)))
                special.Add(new Before { Part = part.Id, Slot = slot, Partial = partial, Alight = alight, Blast = blast });
        }

        public static float Burn(uint ship, ref Before machine, float throttle, float deltaTime, float woodSeconds)
        {
            float output = Fuel.Burn(ref machine.Slot, ref machine.Partial, ref machine.Alight, Mathf.Clamp01(throttle), deltaTime, woodSeconds, machine.Blast);
            Alight[(ship, machine.Part)] = Fuel.Current(machine.Slot, machine.Partial, machine.Alight);
            return output;
        }
    }

    /// <summary>
    /// The game burns whatever is in a thruster as wood and turns it into wood. This lets it do so, which gives the
    /// throttle, then puts the real fuel back with what that fuel would have used and pushed.
    /// </summary>
    [HarmonyPatch(typeof(WoodThrustersUpdater), nameof(WoodThrustersUpdater.Update))]
    internal static class ThrusterFuel
    {
        private static void Prefix(IShipStateWrite ____ship, out List<Burners.Before> __state)
        {
            __state = new List<Burners.Before>();
            foreach (StatefulPart part in ____ship.GetAllStatefulParts<WoodThrusterState>())
            {
                var state = (WoodThrusterState)part.State;
                Burners.Note(____ship.Id, part, state.ItemSlot, state.PartialItemConsumptionLevel, Burners.IsBlast(part.Settings), __state);
            }
        }

        private static void Postfix(IShipStateWrite ____ship, float deltaTime, List<Burners.Before> __state)
        {
            for (int i = 0; i < __state.Count; i++)
            {
                Burners.Before before = __state[i];
                if (!____ship.TryGetStatefulPart(before.Part, out StatefulPart part) || !(part.State is WoodThrusterState state)) continue;
                float throttle = state.NormalizedThrustLevel;
                float thrust = Burners.Burn(____ship.Id, ref before, throttle, deltaTime, Fuel.ThrusterSeconds);
                ____ship.UpdatePartState(before.Part, state with
                {
                    ItemSlot = before.Slot,
                    PartialItemConsumptionLevel = before.Partial,
                    NormalizedThrustLevel = thrust,
                    IsHavingTroubleStarting = state.IsHavingTroubleStarting || (throttle > 0f && thrust <= 0f)
                });
            }
        }
    }

    [HarmonyPatch(typeof(PowerGeneratorUpdaters), nameof(PowerGeneratorUpdaters.WriteProductionCapacity))]
    internal static class GeneratorCapacity
    {
        /// <summary>The game has added what wood would give. This adds the rest.</summary>
        private static void Postfix(IShipStateWrite ____ship, PowerServerTracker ____power, float deltaTime)
        {
            foreach (StatefulPart part in ____ship.GetAllStatefulParts<WoodPowerGeneratorState>())
            {
                var state = (WoodPowerGeneratorState)part.State;
                Fuel fuel = Fuel.Of(Fuel.Current(state.ItemSlot, state.PartialItemConsumptionLevel, Burners.AlightIn(____ship.Id, part.Id)), false);
                if (fuel == null || fuel.Power <= 1f || !____power.TryGetGroupFromSocket(new EntityPartSocket(____ship.Id, part.Id, 0), out PowerGroupServerState group)) continue;
                float wood = deltaTime / Fuel.GeneratorSeconds;
                group.TotalPowerProductionCapacity += (fuel.Power - 1f) * Mathf.Min(state.GetWoodAvailable(), wood) / wood * deltaTime * WoodPowerGeneratorState.PowerProductionRate;
            }
        }
    }

    [HarmonyPatch(typeof(PowerGeneratorUpdaters), nameof(PowerGeneratorUpdaters.Update))]
    internal static class GeneratorFuel
    {
        private static void Prefix(IShipStateWrite ____ship, PowerServerTracker ____power, out List<Burners.Before> __state)
        {
            __state = new List<Burners.Before>();
            foreach (StatefulPart part in ____ship.GetAllStatefulParts<WoodPowerGeneratorState>())
            {
                // The game leaves a generator with no cable alone, so this does too.
                if (!____power.TryGetGroupFromSocket(new EntityPartSocket(____ship.Id, part.Id, 0), out _)) continue;
                var state = (WoodPowerGeneratorState)part.State;
                Burners.Note(____ship.Id, part, state.ItemSlot, state.PartialItemConsumptionLevel, false, __state);
            }
        }

        private static void Postfix(IShipStateWrite ____ship, float deltaTime, List<Burners.Before> __state)
        {
            for (int i = 0; i < __state.Count; i++)
            {
                Burners.Before before = __state[i];
                if (!____ship.TryGetStatefulPart(before.Part, out StatefulPart part) || !(part.State is WoodPowerGeneratorState state)) continue;
                float output = Burners.Burn(____ship.Id, ref before, state.NormalizedProductionLevel, deltaTime, Fuel.GeneratorSeconds);
                ____ship.UpdatePartState(before.Part, state with { ItemSlot = before.Slot, PartialItemConsumptionLevel = before.Partial, NormalizedProductionLevel = output });
            }
        }
    }

    /// <summary>Lets players put the new fuels in thrusters and generators by hand.</summary>
    [HarmonyPatch]
    internal static class FuelByHand
    {
        private static readonly System.Type Accessor = AccessTools.Inner(typeof(PlayerInventoryTransactions), "ChestAccessor");
        private static readonly FieldInfo Storage = AccessTools.Field(Accessor, "_storagePart");
        private static readonly FieldInfo Player = AccessTools.Field(Accessor, "_state");

        private static MethodBase TargetMethod() => AccessTools.Method(Accessor, "CanReceiveItem");

        /// <summary>Runs after other mods, because the Blast Thruster has the final say on what it takes.</summary>
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(object __instance, uint itemId, ref bool __result)
        {
            object storage = Storage.GetValue(__instance);
            if (storage is WoodPowerGeneratorState) { __result |= Fuel.IsOurs(itemId); return; }
            if (!(storage is WoodThrusterState)) return;
            bool blast = false;
            if (Player.GetValue(__instance) is PlayerNetworkState player)
            {
                TrackedShipServer ship = GameRefs.Service<ShipsServerTracker>()?.GetShip(player.ServerState.EntityId);
                blast = ship != null && ship.TryGetStatefulPart(player.ServerState.PartId, out StatefulPart part) && Burners.IsBlast(part.Settings);
            }
            __result = blast ? Fuel.Of(itemId, true) != null : __result || Fuel.IsOurs(itemId);
        }
    }

    /// <summary>Keeps flames a sensible size when a thruster pushes harder than the game expects.</summary>
    [HarmonyPatch(typeof(Ships.Parts.ChemicalThruster.ThrusterFlameVFX), "SetIntensity")]
    internal static class FlameSize
    {
        private static void Prefix(ref float intensity)
        {
            if (intensity > 1f) intensity = 1f + (intensity - 1f) * 0.35f;
        }
    }

    /// <summary>
    /// The Blast Thruster is built from the game's wood thruster, to keep its flame, sound and controls.
    /// This takes away the old body before the new one goes on.
    /// </summary>
    [HarmonyPatch(typeof(ContentBuilder), nameof(ContentBuilder.Configure))]
    internal static class BlastBody
    {
        private static void Prefix(ContentPartDef def, GameObject prefab)
        {
            if (def.Asset != Burners.BlastAsset) return;
            Transform old = prefab.transform.Find("Visual/Wrapper");
            if (old == null) { Plugin.Log.Warning("The wood thruster's model changed, so the Blast Thruster may look wrong."); return; }
            foreach (string name in new[] { "Door", "Mesh" })
            {
                Transform piece = old.Find(name);
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
            }
        }
    }
}
