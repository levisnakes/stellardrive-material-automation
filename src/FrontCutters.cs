using System.Collections.Generic;
using System.Linq;
using Items.Model;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Services;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>
    /// Attaches to a wall at the front of a ship, breaks what lies in its path before the hull gets there,
    /// and sends the materials to machines and chests.
    /// </summary>
    public abstract class FrontCutter : Machine
    {
        protected abstract string Asset { get; }
        /// <summary>Where the cutting end is, measured from the part. +Y points straight out from the wall.</summary>
        protected abstract Vector3 Tip { get; }
        protected abstract float Reach { get; }
        /// <summary>How far above the foot of a target the tip can still cut it.</summary>
        protected abstract float MaxHeight { get; }
        protected abstract string Target { get; }
        protected abstract bool Cuts(uint itemId);

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            memory.RockTimer -= deltaTime;
            if (memory.RockTimer <= 0f)
            {
                memory.RockTimer = 0.25f;
                memory.Rocks = Ground.Rocks(part, 35f).Where(r => Cuts(r.ItemId)).ToList();
            }
            // Checked every tick, so a fast ship does not reach a target between two checks.
            if (memory.Rocks.Count > 0) Cut(part, memory);
            memory.Progress = Mathf.Max(0f, memory.Progress - deltaTime);
            memory.Working = memory.Progress > 0f;

            if (!Every(memory, deltaTime, 0.5f)) return;
            memory.Status = memory.Full ? "Full, not cutting" : memory.Working ? "Working"
                : memory.Rocks.Count > 0 ? Target + " nearby" : "No " + Target.ToLowerInvariant() + " nearby";
            memory.Full = false;
            FeedMachines(part);
            PushOut(part, Asset, 20);
        }

        private void Cut(ContentPart part, Memory memory)
        {
            if (!Ground.TryUp(part, out Vector3 up)) return;
            Vector3 tip = Ground.PartPosition(part) + part.Ship.PhysicsState.Rotation * (part.Part.LocalRotation * Tip);
            IStoragePart inventory = null;
            bool gained = false;
            var left = new List<Rock>();
            foreach (Rock target in memory.Rocks)
            {
                if (target.Object == null) continue;
                if (!CutLogic.Touches(tip, part.Ship.PhysicsState.Velocity, up, target.Position, Reach, MaxHeight)) { left.Add(target); continue; }
                if (inventory == null) inventory = Inventory(part);
                if (inventory == null || !ItemLogic.HasRoom(inventory, target.ItemId, ItemMove.MaxStack(target.ItemId)))
                {
                    memory.Full = true;
                    left.Add(target);
                    continue;
                }
                ItemDrop drop = target.Object.GetItemDrop();
                if (!Ground.Destroy(target.Id)) continue;
                gained |= ItemLogic.Add(ref inventory, drop.ItemId, drop.Quantity, ItemMove.MaxStack(drop.ItemId)) > 0;
                memory.Progress = 3f;
            }
            memory.Rocks = left;
            if (gained) part.Ship.UpdatePartState(part.PartId, inventory);
        }

        /// <summary>
        /// Keeps every machine along the pipes topped up. Uses what was just cut first, then what the chests hold,
        /// so machines are still refilled when there is nothing left to cut.
        /// </summary>
        private void FeedMachines(ContentPart part)
        {
            IStoragePart inventory = Inventory(part);
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            var ship = GameRefs.Service<ShipsServerTracker>()?.GetShip(part.ShipId);
            if (inventory == null || group == null || ship == null) return;
            List<Store> stores = Network.ChainedStores(group, part.ShipId, part.PartId);
            var sources = new List<Store> { new Store { Ship = ship, PartId = part.PartId, State = inventory, Asset = Asset } };
            sources.AddRange(stores.Where(s => s.IsChest));
            int keep = part.Config.GetInt("keep", 10);
            foreach (Store machine in stores)
            {
                if (!machine.IsMachine) continue;
                foreach (uint item in Materials.Known)
                {
                    if (!Cuts(item) || !ItemMove.Accepts(machine.State, item)) continue;
                    int need = keep - ItemLogic.Count(machine.State, item);
                    foreach (Store source in sources)
                    {
                        if (need <= 0) break;
                        need -= Network.Move(source, machine, item, need);
                    }
                }
            }
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Number(part, "Keep in each machine", "keep", 10, 1, 20));
        }
    }

    public sealed class ShipSaw : FrontCutter
    {
        public const string PartAsset = "MAShipSaw";
        protected override string Asset => PartAsset;
        protected override Vector3 Tip => new Vector3(0f, 1.52f, 0f);
        protected override float Reach => 2.75f;
        protected override float MaxHeight => 15f;
        protected override string Target => "Trees";
        protected override bool Cuts(uint itemId) => itemId == Materials.Wood;
    }

    public sealed class ShipDrill : FrontCutter
    {
        /// <summary>The name from version 0.1, kept so drills already placed in a world still work.</summary>
        public const string PartAsset = "MAWoodDrill";
        protected override string Asset => PartAsset;
        protected override Vector3 Tip => new Vector3(0f, 2.09f, 0f);
        protected override float Reach => 3f;
        protected override float MaxHeight => 5f;
        protected override string Target => "Rocks";
        /// <summary>Stellar Shards stay a hand-mined find.</summary>
        protected override bool Cuts(uint itemId) => itemId != Materials.Wood && itemId != Materials.Shard;
    }
}
