using System;
using System.Collections.Generic;
using System.Linq;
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

        public bool IsProducer => Asset == ShipDrill.PartAsset || Asset == ShipSaw.PartAsset || Asset == LaserTurret.PartAsset;
        public bool IsMachine => ItemMove.IsMachine(State);
        /// <summary>Items may be put here for keeping.</summary>
        public bool IsChest => State is StorageState && !IsProducer;
        /// <summary>Items may be taken from here.</summary>
        public bool IsSource => State is StorageState;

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

        /// <summary>Every inventory joined directly to this group. A chest joined twice is listed once.</summary>
        public static List<Store> Stores(ConnectionGroup group, uint selfShip, ushort selfPart) => Find(group, selfShip, selfPart, false);

        /// <summary>
        /// Every inventory along the line, nearest first. Lines run on through machines and chests,
        /// so daisy-chained ones are all reached. A Sorter ends the line, because it decides what goes past it.
        /// </summary>
        public static List<Store> ChainedStores(ConnectionGroup group, uint selfShip, ushort selfPart) => Find(group, selfShip, selfPart, true);

        private static List<Store> Find(ConnectionGroup start, uint selfShip, ushort selfPart, bool chained)
        {
            var stores = new Dictionary<PartContext, Store>();
            ShipsServerTracker ships = GameRefs.Service<ShipsServerTracker>();
            if (start == null || ships == null) return new List<Store>();
            var self = new PartContext(selfShip, selfPart);
            List<PartContext> order = Chain.Follow(new[] { start },
                // A fixed order keeps the result the same every tick.
                group => group.Sockets.Keys.Select(socket => socket.PartContext).Distinct().Where(c => !c.Equals(self))
                    .OrderBy(c => c.ShipId).ThenBy(c => c.PartId).ToList(),
                context =>
                {
                    Store store = Read(ships, context, out StatefulPart part);
                    if (store == null) return Enumerable.Empty<ConnectionGroup>();
                    stores[context] = store;
                    return chained ? GroupsOf(context, part) : Enumerable.Empty<ConnectionGroup>();
                });
            return order.Where(stores.ContainsKey).Select(context => stores[context]).ToList();
        }

        private static Store Read(ShipsServerTracker ships, PartContext context, out StatefulPart part)
        {
            part = default;
            TrackedShipServer ship = ships.GetShip(context.ShipId);
            if (ship == null || !ship.TryGetStatefulPart(context.PartId, out part) || !(part.State is IStoragePart storage)) return null;
            ContentPartDef def = ContentRegistry.PartDef(part.Settings.id);
            string asset = def != null && !def.Attached ? def.Asset : null;
            if (asset != null && NoInventory.Contains(asset)) return null;
            return new Store { Ship = ship, PartId = context.PartId, State = storage, Asset = asset };
        }

        /// <summary>The pipes on all of a part's sockets.</summary>
        private static List<ConnectionGroup> GroupsOf(PartContext context, StatefulPart part)
        {
            var groups = new List<ConnectionGroup>();
            if (part.Settings == null || part.Settings.part == null) return groups;
            foreach (SocketObject socket in part.Settings.part.GetComponentsInChildren<SocketObject>(true))
            {
                if (socket.Type != ItemCables.Item) continue;
                ConnectionGroup group = Group(context.ShipId, context.PartId, socket.Id);
                if (group != null) groups.Add(group);
            }
            return groups;
        }

        public static int Move(Store source, Store dest, uint itemId, int quantity)
        {
            IStoragePart from = source.State, to = dest.State;
            int moved = ItemLogic.Move(ref from, ref to, itemId, quantity, ItemMove.MaxStack(itemId));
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
