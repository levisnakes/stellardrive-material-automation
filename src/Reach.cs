using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Managers.Server;
using Planets.Colliders;
using SDModKit.Game;
using Ships;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>
    /// The host loads solid ground and rocks only a short way around a ship, and looks again only after 50 m of flight.
    /// A ship with a turret gets ground as far as its turret reaches, so hills block its shots, and a fresh look after 15 m,
    /// so there is something to shoot at over the whole range.
    /// </summary>
    internal static class Reach
    {
        /// <summary>How far the game itself loads past the hull, and how far a ship may fly before the next look.</summary>
        private const float Game = 54f, Step = 15f;

        private sealed class Wish { public float Range, Until, Next; public bool Now; }
        private static readonly Dictionary<uint, Wish> Wishes = new Dictionary<uint, Wish>();
        private static readonly FieldInfo Colliders = AccessTools.Field(typeof(PlanetCollidersServer), "_planetColliders");
        private static readonly FieldInfo Passes = AccessTools.Field(typeof(PlanetColliders), "_generationPasses");
        private static FieldInfo _last;
        private static PlanetCollidersServer _server;

        public static void Clear() { Wishes.Clear(); _server = null; }

        /// <summary>Called again and again by every turret. The largest wish counts, and it lapses when nobody repeats it.</summary>
        public static void Ask(uint ship, float range)
        {
            if (!Wishes.TryGetValue(ship, out Wish wish)) Wishes[ship] = wish = new Wish();
            bool lapsed = Time.time >= wish.Until;
            if (!lapsed && range < wish.Range) return;
            wish.Now |= lapsed || range > wish.Range;
            wish.Range = range;
            wish.Until = Time.time + 3f;
        }

        /// <summary>Runs for every ship just before the game decides whether to load ground around it again.</summary>
        public static void Extend(uint ship, ref ObjectThatNeedsCollisionGen need)
        {
            if (!Wishes.TryGetValue(ship, out Wish wish) || Time.time >= wish.Until) return;
            need.ColliderGenerationRadius += Mathf.Max(0f, wish.Range + Step - Game);
            if (Time.time < wish.Next) return;
            if (_server == null) _server = GameRefs.Service<PlanetCollidersServer>();
            object colliders = _server == null ? null : Colliders?.GetValue(_server);
            object pass = colliders == null ? null : (Passes?.GetValue(colliders) as IDictionary)?[ship];
            if (pass == null) return;
            if (_last == null) _last = AccessTools.Field(pass.GetType(), "PosAtLastGeneration");
            if (_last == null || !wish.Now && ((Vector3)_last.GetValue(pass) - need.ColliderGenerationCenter).magnitude <= Step) return;
            // Looks as if the ship had flown far, so the game loads what is near now and drops what is not, in its own way.
            _last.SetValue(pass, need.ColliderGenerationCenter + Vector3.up * 1000f);
            wish.Now = false;
            wish.Next = Time.time + 1f;
        }
    }

    [HarmonyPatch(typeof(WorldPhysicsServerUpdater), "ConvertTrackedObjectForColliderGen")]
    internal static class LoadMoreGround
    {
        private static void Postfix(ref ObjectThatNeedsCollisionGen __result)
        {
            if (__result.TrackedWorldObject is TrackedShipServer ship) Reach.Extend(ship.Id, ref __result);
        }
    }
}
