using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Items.Model;
using Managers.Interface.Model;
using Managers.Server.Services;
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

        /// <summary>
        /// True for the silo and for parts that keep nothing. The game puts at most one stack in a slot, and a silo's slots
        /// already hold more than that, so putting items in the game's way would lose them.
        /// </summary>
        private static bool Closed(PlayerNetworkState player)
        {
            TrackedShipServer ship = player == null ? null : GameRefs.Service<ShipsServerTracker>()?.GetShip(player.ServerState.EntityId);
            if (ship == null || !ship.TryGetStatefulPart(player.ServerState.PartId, out StatefulPart part) || part.Settings == null) return false;
            ContentPartDef def = ContentRegistry.PartDef(part.Settings.id);
            return def != null && !def.Attached && (def.Asset == StorageSilo.PartAsset || Network.KeepsNothing(def.Asset));
        }

        /// <summary>Runs after other mods, because the Blast Thruster has the final say on what it takes.</summary>
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(object __instance, uint itemId, ref bool __result)
        {
            object storage = Storage.GetValue(__instance);
            if (__result && storage is StorageState && Closed(Player.GetValue(__instance) as PlayerNetworkState)) { __result = false; return; }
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
    /// The mod's thrusters are built from the game's own, to keep their flame, sound and controls.
    /// This takes away the old body before the new one goes on, and puts the flame in the new nozzle.
    /// </summary>
    [HarmonyPatch(typeof(ContentBuilder), nameof(ContentBuilder.Configure))]
    internal static class ThrusterBody
    {
        private static void Prefix(ContentPartDef def, GameObject prefab)
        {
            bool blast = def.Asset == Burners.BlastAsset, chemical = def.Asset == EngineType.Chemical.Asset, hydrogen = def.Asset == EngineType.Hydrogen.Asset;
            if (!blast && !chemical && !hydrogen) return;
            Transform old = prefab.transform.Find("Visual/Wrapper");
            if (old == null) { Plugin.Log.Warning("The game's thruster model changed, so " + def.Label + " may look wrong."); return; }
            foreach (string name in new[] { "Door", "Mesh" })
            {
                Transform piece = old.Find(name);
                if (piece != null) Object.DestroyImmediate(piece.gameObject);
            }
            if (blast) return;
            Transform flame = old.Find("ThrusterFlameVFX");
            if (flame == null) return;
            flame.localPosition = new Vector3(0f, chemical ? 0.86f : 1.12f, 0f);
            flame.localScale = Vector3.one * (chemical ? 1.55f : 1.4f);
            if (!hydrogen) return;
            // Burning hydrogen is nearly white with a blue edge.
            foreach (ParticleSystemRenderer renderer in flame.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (renderer.sharedMaterial == null) continue;
                var blue = new Material(renderer.sharedMaterial) { name = "ma_hydrogen_flame", hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (blue.HasProperty("_EmissionColor")) blue.SetColor("_EmissionColor", new Color(9f, 20f, 48f));
                renderer.sharedMaterial = blue;
            }
        }
    }

    /// <summary>
    /// A silo holds more than anyone can carry, and the game would drop what does not fit in their pockets into nothing.
    /// So it can only be taken down when it is empty.
    /// </summary>
    [HarmonyPatch]
    internal static class KeepFullSilo
    {
        /// <summary>The host's side. The number at the end of its name changes with game versions.</summary>
        private static MethodBase TargetMethod()
            => AccessTools.GetDeclaredMethods(typeof(ShipInteractionService)).First(m => m.Name.StartsWith("RpcLogic___RemoveFloatingPart_ServerRPC___"));

        private static bool Prefix(RemoveFloatingPartNetworkRequest __0)
        {
            TrackedShipServer ship = GameRefs.Service<ShipsServerTracker>()?.GetShip(__0.ShipId);
            return ship == null || !ship.TryGetStatefulPart(__0.PartId, out StatefulPart part) || !Full(part);
        }

        public static bool Full(StatefulPart part)
        {
            ContentPartDef def = part.Settings == null ? null : ContentRegistry.PartDef(part.Settings.id);
            return def != null && !def.Attached && def.Asset == StorageSilo.PartAsset && part.State is IStoragePart silo && ItemLogic.Kinds(silo).Count > 0;
        }
    }

    /// <summary>Tells the player why a full silo stays where it is, on their own computer, before the host is asked.</summary>
    [HarmonyPatch(typeof(ShipInteractionService), nameof(ShipInteractionService.RemoveFloatingPart))]
    internal static class SayFullSilo
    {
        private static bool Prefix(RemoveFloatingPartNetworkRequest __0)
        {
            var ships = GameRefs.Service<ShipsClientTracker>();
            var at = new PartContext { ShipId = __0.ShipId, PartId = __0.PartId };
            if (ships == null || !ships.TryGetStatefulPart(at, out StatefulPart part) || !KeepFullSilo.Full(part)) return true;
            GameRefs.Service<UI.Interface.Services.IWarningsDisplay>()?.ShowTempWarning("Empty the silo before you take it down");
            return false;
        }
    }

    /// <summary>
    /// The game saves what is in machines exactly, and the mod kit saves their settings right after. This writes down fluids,
    /// fuel that is alight and signals in between, so nothing is lost or doubled when a world is saved in the middle of a round.
    /// </summary>
    [HarmonyPatch(typeof(ContentSave), nameof(ContentSave.AfterSaveGame))]
    internal static class SaveInside
    {
        private static void Prefix()
        {
            try
            {
                foreach (KeyValuePair<uint, Dictionary<ushort, Memory>> ship in Machines.All)
                    foreach (KeyValuePair<ushort, Memory> machine in ship.Value)
                    {
                        Memory memory = machine.Value;
                        if (memory.Tanks == null && memory.Generator == null || !PartData.TryGet(ship.Key, machine.Key, out PartConfig config)) continue;
                        Tanks.Save(config, memory);
                        memory.Generator?.Save(config);
                    }
            }
            catch (System.Exception error) { Plugin.Log.Warning("Some machines may be half a second behind in this save: " + error.Message); }
        }
    }
}
