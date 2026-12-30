using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
using Managers.Interface.Services;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Cables;
using Ships.Cables.Power;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.StateTypes;
using Ships;
using Ships.Services;
using Planets.Terrain.Meshes.Colliders;
using Planets.Objects;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>What a turret is doing right now. Lives in the machine's memory on the host.</summary>
    internal sealed class TurretState
    {
        public TurretAim Aim = new TurretAim { Pitch = 20f };
        public Rock? Target;
        public uint Space;
        public float Burn;
        public bool Firing;
        public float Distance;
        public Core Core = Core.None;
        public float NextSearch;
        public float NextSend;
        public bool Resting = true;
    }

    /// <summary>Uses ship power to aim at rocks it can see and burn them away in a moment.</summary>
    public sealed class LaserTurret : Machine
    {
        /// <summary>The name from before it was a turret, kept so Auto Miners already placed in a world become turrets.</summary>
        public const string PartAsset = "MAAutoMiner";
        public const byte PowerSocket = 1;
        /// <summary>Within this distance the ground is always loaded.</summary>
        private const float SurelyLoaded = 35f;
        public const float SecondsToBurn = 0.35f;
        public const float DegreesPerSecond = 240f;
        /// <summary>The gun's hinge and the end of its barrel, measured from the part.</summary>
        public static readonly Vector3 Hinge = new Vector3(0f, 0.72f, 0f);
        public const float Muzzle = 0.95f;

        private const string Off = "Disabled by signal";
        private static readonly RaycastHit[] Hits = new RaycastHit[64];
        private static int _solid;

        internal static bool Wanted(ContentPart part, uint item)
            => part.Config.Has("mine") ? part.Config.GetIds("mine").Contains(item) : item != Materials.Shard && item != Materials.Wood;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            TurretState turret = memory.Turret ?? (memory.Turret = new TurretState { Core = Core.In(Inventory(part)) });
            float power = memory.Share = memory.Working ? PowerShare(part, PowerSocket) : 0f;
            memory.PowerSocket = PowerSocket;
            memory.Watts = turret.Core.Watts;

            string status = Step(part, memory, turret, power, deltaTime);
            TurretLink.Send(part, turret, deltaTime);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            memory.Say(turret.Firing || turret.Target.HasValue ? power <= 0.001f ? Lamp.NoPower : Lamp.Running : status == "Full" ? Lamp.Blocked : status == Off ? Lamp.Off : Lamp.Idle,
                status, status == "Full" ? "storage full" : turret.Target.HasValue && power <= 0.001f ? "power" : "");
            turret.Core = Core.In(Inventory(part));
            Reach.Ask(part.ShipId, turret.Core.Range);
            PushOut(part, PartAsset, 20, item => !Core.Is(item));
        }

        private static string Step(ContentPart part, Memory memory, TurretState turret, float power, float deltaTime)
        {
            bool wasWorking = memory.Working;
            memory.Working = false;
            turret.Firing = false;
            if (SignalOff(part, 2)) { Drop(turret); return Off; }

            // Positions are only true in the space they were read in.
            if (turret.Target.HasValue && turret.Space != part.Ship.PhysicsState.SpaceId) Drop(turret);
            TurretAim wanted = default;
            if (turret.Target.HasValue && !CanShoot(part, turret.Core.Range, turret.Target.Value, out wanted, out turret.Distance)) Drop(turret);
            if (!turret.Target.HasValue)
            {
                turret.NextSearch -= deltaTime;
                if (turret.NextSearch > 0f) return memory.Status;
                turret.NextSearch = 0.5f;
                string problem = Search(part, turret, out wanted);
                if (problem != null) return problem;
            }

            memory.Working = true;
            if (!wasWorking) return memory.Status;
            if (power <= 0.001f) { turret.Burn = 0f; return "No power"; }
            turret.Aim = turret.Aim.Towards(wanted, DegreesPerSecond * power * deltaTime);
            string name = Materials.Name(turret.Target.Value.ItemId);
            if (!turret.Aim.IsOn(wanted, 1f)) { turret.Burn = 0f; return "Aiming at " + name; }

            turret.Firing = true;
            turret.Burn += power * deltaTime;
            if (turret.Burn >= SecondsToBurn)
            {
                Collect(part, turret.Target.Value);
                Drop(turret);
                turret.NextSearch = 0f;
            }
            return power < 0.99f ? "Firing slowly, low power" : "Mining " + name;
        }

        private static void Drop(TurretState turret)
        {
            turret.Target = null;
            turret.Burn = 0f;
        }

        /// <summary>Picks the rock that takes the least turning. Returns what is wrong when there is none.</summary>
        private static string Search(ContentPart part, TurretState turret, out TurretAim aim)
        {
            aim = default;
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return "";
            List<Rock> rocks = Ground.Rocks(part, turret.Core.Range).Where(r => r.Object != null && Wanted(part, r.ItemId)).ToList();
            if (rocks.Count == 0) return "No rocks in range";
            rocks.RemoveAll(r => !ItemLogic.HasRoom(inventory, r.ItemId, r.Object.dropRate.amountMax, ItemMove.MaxStack(r.ItemId)));
            if (rocks.Count == 0) return "Full";
            float best = float.MaxValue;
            // The nearest rocks are enough to choose from and keep the search cheap.
            foreach (Rock rock in rocks.Take(turret.Core.Looks))
            {
                if (!CanShoot(part, turret.Core.Range, rock, out TurretAim to, out float distance)) continue;
                float turn = turret.Aim.TurnTo(to);
                if (turn >= best) continue;
                best = turn;
                aim = to;
                turret.Target = rock;
                turret.Distance = distance;
            }
            turret.Space = part.Ship.PhysicsState.SpaceId;
            return turret.Target.HasValue ? null : "No clear shot";
        }

        private static void Collect(ContentPart part, Rock rock)
        {
            IStoragePart inventory = Inventory(part);
            if (inventory == null || rock.Object == null) return;
            ItemDrop drop = rock.Object.GetItemDrop();
            if (!Ground.Take(rock)) return;
            int added = ItemLogic.Add(ref inventory, drop.ItemId, drop.Quantity, ItemMove.MaxStack(drop.ItemId));
            Machines.Of(part).Ledger.Made(drop.ItemId, added);
            if (added > 0)
                part.Ship.UpdatePartState(part.PartId, inventory);
        }

        /// <summary>True when the gun can turn far enough and nothing solid is in the way.</summary>
        private static bool CanShoot(ContentPart part, float range, Rock rock, out TurretAim aim, out float distance)
        {
            aim = default;
            distance = 0f;
            if (rock.Object == null || !rock.Object.enabled) return false;
            Quaternion rotation = part.Ship.PhysicsState.Rotation * part.Part.LocalRotation;
            Vector3 hinge = Ground.PartPosition(part) + rotation * Hinge;
            Vector3 centre = Ground.Middle(rock);
            Vector3 local = Quaternion.Inverse(rotation) * (centre - hinge);
            distance = local.magnitude;
            if (distance > range + 5f || distance <= Muzzle || !TurretAim.TryAt(local.x, local.y, local.z, out aim)) return false;

            var scenes = GameRefs.Service<ISceneServerProvider>();
            if (scenes == null || !scenes.TryGetPhysicsScene(part.Ship.PhysicsState.SpaceId, out PhysicsScene scene)) return true;
            if (_solid == 0) _solid = LayerMask.GetMask("Default", "Ship", "WorldObject");
            Vector3 direction = (centre - hinge) / distance;
            int count = scene.Raycast(hinge, direction, Hits, distance, _solid, QueryTriggerInteraction.Ignore);
            float rockAt = distance, blockedAt = float.MaxValue;
            TrackedShipServer ship = GameRefs.Service<ShipsServerTracker>()?.GetShip(part.ShipId);
            Transform ownShip = ship != null && ship.IsColliderObjectCreated ? ship.CollidersObject.transform : null;
            for (int i = 0; i < count; i++)
            {
                Collider hit = Hits[i].collider;
                if (hit.GetComponentInParent<MinablePlanetObject>() == rock.Object) { rockAt = Mathf.Min(rockAt, Hits[i].distance); continue; }
                // The turret's own body does not block it.
                if (ownShip != null && hit.TryGetComponent(out IShipFloatingPartId id) && id.Id == part.PartId && hit.transform.IsChildOf(ownShip)) continue;
                blockedAt = Mathf.Min(blockedAt, Hits[i].distance);
            }
            distance = rockAt;
            if (rockAt > SurelyLoaded && !GroundLoaded(part, scene, centre)) return false;
            // Rocks sit a little way into the ground, so ground right beside the rock is not in the way.
            return blockedAt >= rockAt - 0.75f;
        }

        /// <summary>
        /// False when the ground at a far rock is not there yet. The game loads ground outwards from the ship, so when
        /// it is there, any hill in between is too.
        /// </summary>
        private static bool GroundLoaded(ContentPart part, PhysicsScene scene, Vector3 rock)
        {
            Vector3 up = Ground.Up(part);
            if (up == Vector3.zero) return true;
            int count = scene.Raycast(rock + up * 30f, -up, Hits, 60f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Hits[i].collider.GetComponentInParent<PlanetMeshColliderChunk>() != null) return true;
            return false;
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            Core core = Core.In(part.Part?.State as IStoragePart);
            rows.Add(new ConfigRow { Label = "Core", Value = (core == Core.None ? "None" : Materials.Name(core.Id)) + ", range " + core.Range + " m" });
            rows.Add(new ConfigRow { Section = "Shoot these" });
            rows.Add(Picker(Materials.Mined, id => Wanted(part, id), id =>
            {
                List<uint> chosen = Materials.Mined.Where(k => Wanted(part, k)).ToList();
                if (!chosen.Remove(id)) chosen.Add(id);
                part.Config.SetIds("mine", chosen);
            }));
        }
    }
}
