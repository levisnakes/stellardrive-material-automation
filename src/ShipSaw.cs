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
    /// <summary>Sits at the front of a ship, cuts trees in its path and sends the wood to machines and chests.</summary>
    public sealed class ShipSaw : Machine
    {
        public const string Asset = "MAShipSaw";
        private static readonly Vector3 Blade = new Vector3(0f, 0.55f, 1.35f);

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            memory.RockTimer -= deltaTime;
            if (memory.RockTimer <= 0f)
            {
                memory.RockTimer = 0.25f;
                memory.Rocks = Ground.Rocks(part, 35f).Where(r => r.ItemId == Materials.Wood).ToList();
            }
            // Checked every tick, so a fast ship does not reach a tree between two checks.
            if (memory.Rocks.Count > 0) Cut(part, memory);
            memory.Progress = Mathf.Max(0f, memory.Progress - deltaTime);
            memory.Working = memory.Progress > 0f;

            if (!Every(memory, deltaTime, 0.5f)) return;
            IStoragePart inventory = Inventory(part);
            bool full = inventory != null && !ItemLogic.HasRoom(inventory, Materials.Wood, ItemMove.MaxStack(Materials.Wood));
            memory.Status = full ? "Full, not cutting" : memory.Working ? "Cutting" : memory.Rocks.Count > 0 ? "Trees nearby" : "No trees nearby";
            FeedMachines(part, inventory);
            PushOut(part, Asset, 20);
        }

        private static void Cut(ContentPart part, Memory memory)
        {
            if (!Ground.TryHeight(part, out _, out _, out Vector3 fromCentre)) return;
            Quaternion rotation = part.Ship.PhysicsState.Rotation;
            Vector3 blade = Ground.PartPosition(part) + rotation * (part.Part.LocalRotation * Blade);
            IStoragePart inventory = null;
            bool gained = false;
            var left = new List<Rock>();
            foreach (Rock tree in memory.Rocks)
            {
                if (tree.Object == null) continue;
                if (!SawLogic.Touches(blade, part.Ship.PhysicsState.Velocity, fromCentre.normalized, tree.Position)) { left.Add(tree); continue; }
                if (inventory == null) inventory = Inventory(part);
                if (inventory == null || !ItemLogic.HasRoom(inventory, Materials.Wood, ItemMove.MaxStack(Materials.Wood))) { left.Add(tree); continue; }
                ItemDrop drop = tree.Object.GetItemDrop();
                if (!Ground.Destroy(tree.Id)) continue;
                gained |= ItemLogic.Add(ref inventory, drop.ItemId, drop.Quantity, ItemMove.MaxStack(drop.ItemId)) > 0;
                memory.Progress = 3f;
            }
            memory.Rocks = left;
            if (gained) part.Ship.UpdatePartState(part.PartId, inventory);
        }

        /// <summary>Tops up wood-burning machines on the same pipes before anything goes to a chest.</summary>
        private static void FeedMachines(ContentPart part, IStoragePart inventory)
        {
            if (inventory == null || ItemLogic.Count(inventory, Materials.Wood) == 0) return;
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            var ship = GameRefs.Service<ShipsServerTracker>()?.GetShip(part.ShipId);
            if (group == null || ship == null) return;
            var self = new Store { Ship = ship, PartId = part.PartId, State = inventory, Asset = Asset };
            foreach (Store machine in Network.Stores(group, part.ShipId, part.PartId))
            {
                int need = part.Config.GetInt("keep", 10) - ItemLogic.Count(machine.State, Materials.Wood);
                if (need <= 0) continue;
                if (machine.IsDrill) Feeder.FeedDrill(self, machine, need);
                else if (machine.IsMachine && ItemMove.Accepts(machine.State, Materials.Wood)) Network.Move(self, machine, Materials.Wood, need);
            }
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Number(part, "Wood to keep in each machine", "keep", 10, 1, 20));
        }
    }
}
