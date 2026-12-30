using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Cables;
using Ships.Cables.Fluids;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.State;
using Ships.Parts.ChemicalThruster;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Shows how an engine is doing. The burning itself happens with the game's own thrusters, in EngineFuel.</summary>
    public sealed class FluidEngine : Machine
    {
        public const byte Throttle = 2;
        private readonly EngineType _type;
        public FluidEngine(EngineType type) { _type = type; }

        private static readonly Dictionary<ushort, EngineType> Types = new Dictionary<ushort, EngineType>();
        public override void OnRegistered() { if (Def != null) Types[Def.Id] = _type; }
        public static EngineType TypeOf(StatefulPart part) => part.Settings != null && Types.TryGetValue(part.Settings.id, out EngineType type) ? type : null;

        /// <summary>Full thrust with nothing plugged in, like the game's chemical thruster. A signal from 0 to 1 sets the throttle.</summary>
        public static float Wanted(ConnectionsServerTracker connections, uint ship, ushort part)
        {
            var socket = new EntityPartSocket(ship, part, Throttle);
            return connections.TryGetSignalConnectionGroupWithSocket(socket, out _) ? Mathf.Clamp01((float)connections.GetSocketSignalValue(socket)) : 1f;
        }

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!(part.Part.State is ChemicalThrusterState state)) return;
            float level = state.ThrusterStrength / _type.Strength(1f);
            memory.Level = level;
            memory.Working = level > 0.001f;
            if (level > 0f)
            {
                memory.Ledger.Used(_type.FuelA, _type.RateA * level * deltaTime);
                memory.Ledger.Used(_type.FuelB, _type.RateB * level * deltaTime);
            }
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            var connections = GameRefs.Service<ConnectionsServerTracker>();
            float wanted = connections == null ? 1f : Wanted(connections, part.ShipId, part.PartId);
            bool first = Pipes.TryGet(part, 0, out var a), second = Pipes.TryGet(part, 1, out var b);
            string fuels = Materials.Name(_type.FuelA).ToLowerInvariant() + " and " + Materials.Name(_type.FuelB).ToLowerInvariant();
            float left = -1f;
            bool swapped = false;
            if (!first || !second) memory.Say(Lamp.Idle, "Connect " + fuels + ", one to each socket");
            else if (!_type.Match(a.FluidItemId, b.FluidItemId, out swapped)) memory.Say(Lamp.Waiting, "Needs " + fuels, "engine fuel");
            else
            {
                left = Mathf.Min((swapped ? b : a).Available / _type.RateA, (swapped ? a : b).Available / _type.RateB);
                if (wanted <= 0f) memory.Say(Lamp.Off, "Throttle is at 0");
                else if (!memory.Working) memory.Say(Lamp.Waiting, "Waiting for " + Materials.Name((swapped ? b : a).Available / _type.RateA < (swapped ? a : b).Available / _type.RateB ? _type.FuelA : _type.FuelB).ToLowerInvariant(), "engine fuel");
                else memory.Say(Lamp.Running, "Thrust " + (level * _type.Thrust).ToString("#,0"));
            }
            part.Config.Set("left", left);
            part.Config.Set("level", level);
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            float level = part.Config.GetFloat("level", 0f), left = part.Config.GetFloat("left", -1f);
            rows.Add(Line("Thrust", (level * _type.Thrust).ToString("#,0") + " of " + _type.Thrust.ToString("#,0")));
            rows.Add(Line("Fuel at full thrust", left < 0f ? "none connected" : IndustrialGenerator.Time(left)));
            rows.Add(Line(Materials.Name(_type.FuelA), (_type.RateA * level * 60f).ToString("0.0") + " per minute, " + (_type.RateA * 60f).ToString("0.0") + " at full"));
            rows.Add(Line(Materials.Name(_type.FuelB), (_type.RateB * level * 60f).ToString("0.0") + " per minute, " + (_type.RateB * 60f).ToString("0.0") + " at full"));
            rows.Add(new ConfigRow { Note = "The two fluid sockets take either fuel. A signal from 0 to 1 sets the throttle. Without one it runs at full thrust." });
        }
    }

    /// <summary>
    /// The game treats every chemical thruster alike. Ours are left out of its sums and get their own, so they ask for
    /// the right fluids, burn the right amount and push as hard as they should.
    /// </summary>
    [HarmonyPatch(typeof(ChemicalThrustersUpdater))]
    internal static class EngineFuel
    {
        private static readonly MethodInfo Vanilla = AccessTools.Method(typeof(ChemicalThrustersUpdater), "TryGetValidFluidGroups");

        [HarmonyPatch("TryGetValidFluidGroups"), HarmonyPostfix]
        private static void Skip(IShipStateWrite ____ship, ushort partID, ref bool __result)
        {
            if (__result && ____ship.TryGetStatefulPart(partID, out StatefulPart part) && FluidEngine.TypeOf(part) != null) __result = false;
        }

        [HarmonyPatch("WriteFluidTargetConsumption"), HarmonyPostfix]
        private static void Ask(IShipStateWrite ____ship, ConnectionsServerTracker ____connections, float deltaTime)
        {
            foreach (StatefulPart part in ____ship.GetAllStatefulParts<ChemicalThrusterState>())
            {
                EngineType type = FluidEngine.TypeOf(part);
                if (type == null || !Groups(type, ____connections, ____ship.Id, part.Id, out var a, out var b)) continue;
                float wanted = FluidEngine.Wanted(____connections, ____ship.Id, part.Id);
                a.AddConsumptionTarget(type.RateA * wanted * deltaTime);
                b.AddConsumptionTarget(type.RateB * wanted * deltaTime);
            }
        }

        /// <summary>
        /// On a ship with one of our engines this does the game's own sum for its thrusters and ours for the rest.
        /// Letting the game go first would switch our engines off and on again every tick, which can be heard.
        /// </summary>
        [HarmonyPatch("Update"), HarmonyPrefix]
        private static bool Burn(ChemicalThrustersUpdater __instance, IShipStateWrite ____ship, ConnectionsServerTracker ____connections, float deltaTime)
        {
            bool any = false;
            foreach (StatefulPart part in ____ship.GetAllStatefulParts<ChemicalThrusterState>()) any |= FluidEngine.TypeOf(part) != null;
            if (!any) return true;
            var parts = new List<StatefulPart>(____ship.GetAllStatefulParts<ChemicalThrusterState>());
            foreach (StatefulPart part in parts)
            {
                EngineType type = FluidEngine.TypeOf(part);
                float level = 0f;
                if (type != null)
                {
                    float wanted = FluidEngine.Wanted(____connections, ____ship.Id, part.Id);
                    if (wanted > 0f && Groups(type, ____connections, ____ship.Id, part.Id, out var a, out var b))
                    {
                        level = wanted * Mathf.Min(a.EffectiveNormalizedConsumptionRate, b.EffectiveNormalizedConsumptionRate);
                        a.RemoveFluid(level * type.RateA * deltaTime);
                        b.RemoveFluid(level * type.RateB * deltaTime);
                    }
                    level = type.Strength(level);
                }
                else
                {
                    var found = new object[] { part.Id, null, null };
                    if ((bool)Vanilla.Invoke(__instance, found))
                    {
                        var a = (FluidGroupServerState)found[1];
                        var b = (FluidGroupServerState)found[2];
                        level = Mathf.Min(a.EffectiveNormalizedConsumptionRate, b.EffectiveNormalizedConsumptionRate);
                        a.RemoveFluid(level * ChemicalThrusterState.MaxFluidConsumptionRate * deltaTime);
                        b.RemoveFluid(level * ChemicalThrusterState.MaxFluidConsumptionRate * deltaTime);
                    }
                }
                ____ship.UpdatePartState(part.Id, (ChemicalThrusterState)part.State with { ThrusterStrength = level });
            }
            return false;
        }

        /// <summary>The pipe with the first fuel, then the pipe with the second, whichever socket they are on.</summary>
        private static bool Groups(EngineType type, ConnectionsServerTracker connections, uint ship, ushort part, out FluidGroupServerState a, out FluidGroupServerState b)
        {
            b = null;
            if (!connections.TryGetFluidGroupCacheFromSocket(new EntityPartSocket(ship, part, 0), out a) || !connections.TryGetFluidGroupCacheFromSocket(new EntityPartSocket(ship, part, 1), out b)) return false;
            if (!type.Match(a.FluidItemId, b.FluidItemId, out bool swapped)) return false;
            if (swapped) (a, b) = (b, a);
            return true;
        }
    }
}
