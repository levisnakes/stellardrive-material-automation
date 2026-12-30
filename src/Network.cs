using System;
using System.Collections.Generic;
using SDModKit.Content;
using SDModKit.Game;
using Ships;
using Ships.Cables;
using Ships.Cables.Model;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Services;

namespace MaterialAutomation
{
    /// <summary>One inventory reachable through the pipes.</summary>
    internal sealed class Store
    {
        public TrackedShipServer Ship;
        public ushort PartId;
        public IStoragePart State;
        public string Asset;

        public bool IsDrill => Asset == "MAWoodDrill";
        public bool IsMiner => Asset == "MAAutoMiner";
        public bool IsSaw => Asset == ShipSaw.Asset;
        public bool IsMachine => ItemMove.IsMachine(State);
        /// <summary>Items may be put here for keeping.</summary>
        public bool IsChest => State is StorageState && !IsDrill && !IsMiner && !IsSaw;
        /// <summary>Items may be taken from here.</summary>
        public bool IsSource => State is StorageState;

        /// <summary>Wood inside a drill is its fuel, so nothing may take it out.</summary>
        public bool MayTake(uint itemId) => IsSource && !(IsDrill && itemId == Materials.Wood);

        public void Save() => Ship.UpdatePartState(PartId, State);
    }

    internal static class Network
    {
        private static readonly HashSet<string> NoInventory = new HashSet<string> { "MAFeeder", "MASorter", "MAStockMonitor" };

        public static ConnectionGroup Group(uint shipId, ushort partId, byte socket)
        {
            ConnectionsServerTracker tracker = GameRefs.Service<ConnectionsServerTracker>();
            if (tracker == null) return null;
            return ItemCables.TryGetGroup(tracker, new EntityPartSocket(shipId, partId, socket), out ConnectionGroup group) ? group : null;
        }

        /// <summary>Every inventory joined to this group. A chest joined twice is listed once.</summary>
        public static List<Store> Stores(ConnectionGroup group, uint selfShip, ushort selfPart)
        {
            var stores = new List<Store>();
            ShipsServerTracker ships = GameRefs.Service<ShipsServerTracker>();
            if (group == null || ships == null) return stores;
            var seen = new HashSet<PartContext> { new PartContext(selfShip, selfPart) };
            foreach (EntityPartSocket socket in group.Sockets.Keys)
            {
                PartContext context = socket.PartContext;
                if (!seen.Add(context)) continue;
                TrackedShipServer ship = ships.GetShip(context.ShipId);
                if (ship == null || !ship.TryGetStatefulPart(context.PartId, out StatefulPart part)) continue;
                if (!(part.State is IStoragePart storage)) continue;
                ContentPartDef def = ContentRegistry.PartDef(part.Settings.id);
                string asset = def != null && !def.Attached ? def.Asset : null;
                if (asset != null && NoInventory.Contains(asset)) continue;
                stores.Add(new Store { Ship = ship, PartId = context.PartId, State = storage, Asset = asset });
            }
            // A fixed order keeps the result the same every tick.
            stores.Sort((a, b) => a.Ship.Id != b.Ship.Id ? a.Ship.Id.CompareTo(b.Ship.Id) : a.PartId.CompareTo(b.PartId));
            return stores;
        }

        public static int Move(Store source, Store dest, uint itemId, int quantity, int firstSlot = 0)
        {
            IStoragePart from = source.State, to = dest.State;
            int moved = ItemLogic.Move(ref from, ref to, itemId, quantity, ItemMove.MaxStack(itemId), firstSlot);
            if (moved == 0) return 0;
            source.State = from;
            dest.State = to;
            source.Save();
            dest.Save();
            return moved;
        }

        /// <summary>Sends an item to chests, starting with chests that already hold some of it.</summary>
        public static int SendToChests(Store source, List<Store> stores, uint itemId, int quantity)
        {
            int moved = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (Store chest in stores)
                {
                    if (moved >= quantity) return moved;
                    if (!chest.IsChest || (chest.Ship == source.Ship && chest.PartId == source.PartId)) continue;
                    if (pass == 0 && ItemLogic.Count(chest.State, itemId) == 0) continue;
                    moved += Move(source, chest, itemId, quantity - moved);
                }
            }
            return moved;
        }
    }

    internal static class Materials
    {
        public const uint Iron = 101, Glass = 102, Shard = 103, Aluminum = 104, Ice = 109, Wood = 110, Copper = 112;
        /// <summary>Solid materials offered in the menus.</summary>
        public static readonly uint[] Known = { Wood, Iron, Copper, Aluminum, Glass, Ice, Shard };

        public static string Name(uint id) => ItemCatalog.NameOf(id) ?? ("Item " + id);
    }
}
