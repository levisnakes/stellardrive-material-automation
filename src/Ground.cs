using System;
using System.Collections.Generic;
using Items.Model;
using Planets.Colliders;
using Planets.Network;
using Planets.Objects;
using Planets.Objects.Common.Model;
using Planets.Interface.Model;
using Planets.Services;
using SDModKit.Content;
using SDModKit.Game;
using WorldTracking.Interface.Model.Spaces;
using Planets.Rings.Asteroid;
using WorldTracking.Interface.Model.Spaces.Common;
using UnityEngine;
using WorldTracking.Interface;
using WorldTracking.Interface.Services;
using WorldTracking.Interface.Values;

namespace MaterialAutomation
{
    internal struct Rock
    {
        public IPlanetObjectId Id;
        public MinablePlanetObject Object;
        public uint ItemId;
        public float Distance;
        /// <summary>In the same space as the ship that looked.</summary>
        public Vector3 Position;
    }

    /// <summary>Host-side view of the ground and rocks around a part.</summary>
    internal static class Ground
    {
        public static Vector3 PartPosition(ContentPart part)
            => part.Ship.PhysicsState.Position + part.Ship.PhysicsState.Rotation * part.LocalPosition;

        /// <summary>Which way is up here. False when the ship is not at a planet's surface.</summary>
        public static bool TryUp(ContentPart part, out Vector3 up)
        {
            up = Vector3.up;
            ISpacesServerProvider spaces = GameRefs.Service<ISpacesServerProvider>();
            if (spaces == null || !spaces.TryGetSpace(part.Ship.PhysicsState.SpaceId, out ISpace space) || !(space is PlanetSurfaceSpace surface)) return false;
            Vector3 fromCentre = new Vector3((float)surface.Center.x, (float)surface.Center.y, (float)surface.Center.z) + PartPosition(part);
            if (fromCentre.sqrMagnitude < 1f) return false;
            up = fromCentre.normalized;
            return true;
        }

        /// <summary>Unmined rocks within range, nearest first.</summary>
        public static List<Rock> Rocks(ContentPart part, float range)
        {
            var rocks = new List<Rock>();
            PlanetCollidersServer colliders = GameRefs.Service<PlanetCollidersServer>();
            IWorldTransposeServer transpose = GameRefs.Service<IWorldTransposeServer>();
            if (colliders == null || transpose == null) return rocks;
            Vector3 centre = PartPosition(part);
            uint shipSpace = part.Ship.PhysicsState.SpaceId;
            foreach (PlanetColliders.ISpawnedPlanetCollider spawned in colliders.Colliders)
            {
                var physics = spawned.SpawnedObject;
                if (physics == null) continue;
                MinablePlanetObject minable = physics.GetComponent<MinablePlanetObject>();
                PlanetObjectReference reference = physics.GetComponent<PlanetObjectReference>();
                if (minable == null || reference == null || reference.Id == null || minable.dropRate.item == null) continue;
                Vector3 position = physics.SpaceId == shipSpace || physics.Space == null
                    ? physics.Position
                    : transpose.Position(physics.Space, shipSpace, physics.Position);
                float distance = Vector3.Distance(centre, position);
                if (distance > range) continue;
                rocks.Add(new Rock { Id = reference.Id, Object = minable, ItemId = minable.dropRate.item.id, Distance = distance, Position = position });
            }
            rocks.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            return rocks;
        }

        /// <summary>The middle of a rock, rather than its foot, so a shot does not go into the ground.</summary>
        public static Vector3 Middle(Rock rock)
        {
            Collider collider = rock.Object.GetComponentInChildren<Collider>();
            return collider == null ? rock.Position : rock.Position + (collider.bounds.center - rock.Object.transform.position);
        }

        /// <summary>Removes a rock for everyone, the way the game does when a player finishes mining it.</summary>
        public static bool Destroy(IPlanetObjectId id)
        {
            PlanetsServerTracker planets = GameRefs.Service<PlanetsServerTracker>();
            TrackedPlanetServer planet = planets == null ? null : planets.GetPlanetServer(id.PlanetId);
            if (planet == null) return false;
            switch (id)
            {
                case DenseObjectId dense: planet.MineDenseObject(dense.PlacedObjectId); return true;
                case HotspotObjectId hotspot: planet.DestroyHotspotObject(hotspot.PlacedObjectId); return true;
                case StaticObjectId fixedObject: planet.DestroyStaticObject(fixedObject.Index); return true;
                case AsteroidResourcePlanetObjectId asteroid: planet.DestroyAsteroidResource(asteroid.ResourceId); return true;
                default: return false;
            }
        }
    }
}
