using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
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
    /// <summary>One inventory reachable through the pipes. Always shows what is in it right now.</summary>
    internal sealed class Store
    {
        public TrackedShipServer Ship;
        public ushort PartId;
        public StatefulPart Part;
        public string Asset;
        /// <summary>What it is set to make, or null when it makes nothing.</summary>
        public Recipe Recipe;
        /// <summary>The settings of a silo, which takes one material only.</summary>
        public PartConfig Silo;

        public static Store Self(ContentPart part, string asset)
        {
            TrackedShipServer ship = GameRefs.Service<ShipsServerTracker>()?.GetShip(part.ShipId);
            return ship != null && ship.TryGetStatefulPart(part.PartId, out StatefulPart live) && live.State is IStoragePart
                ? new Store { Ship = ship, PartId = part.PartId, Part = live, Asset = asset, Silo = asset == StorageSilo.PartAsset ? part.Config : null } : null;
        }

        /// <summary>False once the part has been taken away, so nothing is ever put in or taken from a part that is gone.</summary>
        public bool Alive => Ship.TryGetStatefulPart(PartId, out StatefulPart live) && ReferenceEquals(live, Part);
        public IStoragePart State => Part.State as IStoragePart;
        public void Put(IStoragePart state) { if (Alive) Ship.UpdatePartState(PartId, state); }

        public bool IsProducer => Asset == ShipDrill.PartAsset || Asset == ShipSaw.PartAsset || Asset == LaserTurret.PartAsset;
        public bool IsMachine => ItemMove.IsMachine(State);
        /// <summary>Items may be put here for keeping.</summary>
        public bool IsChest => State is StorageState && !IsProducer && MaterialAutomation.Recipe.Of(Asset) == null && Asset != IndustrialGenerator.PartAsset;
        /// <summary>This item may be taken from here. A processing machine only gives away what it has made, and a turret keeps its core.</summary>
        public bool CanTake(uint item) => State is StorageState && Asset != IndustrialGenerator.PartAsset && (Recipe == null || Recipe.Output == item) && !(IsProducer && Core.Is(item));
        /// <summary>A silo takes the material it is set to, or whatever it already holds.</summary>
        public bool Accepts(uint item) => Silo == null || StorageSilo.Accepts(Silo, State, item);
        public int Stack(uint item) => Silo != null ? StorageSilo.PerSlot : ItemMove.MaxStack(item);
        public int Count(uint item) => ItemLogic.Count(State, item);
    }

    internal static class Network
    {
        /// <summary>Parts that are on the pipes but keep nothing.</summary>
        private static readonly HashSet<string> NoInventory = new HashSet<string>
        {
            "MAFeeder", "MASorter", "MAStockMonitor", "MATrashChute", PrioritySplitter.PartAsset, IndustrialIntake.PartAsset, FluidMonitor.PartAsset,
            FluidValve.PartAsset, FlowMeter.PartAsset, FluidDock.PartAsset, ControlTerminal.PartAsset
        };

        /// <summary>A line of pipes as it was a moment ago. The parts on it are remembered, what is in them never is.</summary>
        private sealed class Line
        {
            public float Until;
            public List<Store> Stores;
            public HashSet<string> Passed;
            public List<PartContext> Parts;
        }

        private const float Remember = 1f;
        private static readonly Dictionary<ConnectionGroup, Line> Lines = new Dictionary<ConnectionGroup, Line>();
        public static void Clear() => Lines.Clear();

        public static ConnectionGroup Group(uint shipId, ushort partId, byte socket)
        {
            ConnectionsServerTracker tracker = GameRefs.Service<ConnectionsServerTracker>();
            if (tracker == null) return null;
            return ItemCables.TryGetGroup(tracker, new EntityPartSocket(shipId, partId, socket), out ConnectionGroup group) ? group : null;
        }

        /// <summary>
        /// Every inventory along the line, nearest first. Lines run on through machines and chests,
        /// so daisy-chained ones are all reached. A Sorter ends the line, because it decides what goes past it.
        /// </summary>
        public static List<Store> ChainedStores(ConnectionGroup group, uint selfShip, ushort selfPart)
        {
            var found = new List<Store>();
            if (group == null) return found;
            foreach (Store store in Follow(group).Stores)
                if ((store.PartId != selfPart || store.Ship.Id != selfShip) && store.Alive) found.Add(store);
            return found;
        }

        /// <summary>The inventories on a machine's own pipes.</summary>
        public static List<Store> Around(ContentPart part) => ChainedStores(Group(part.ShipId, part.PartId, 0) ?? Group(part.ShipId, part.PartId, 1), part.ShipId, part.PartId);

        /// <summary>True when an Auto-Feeder is on the line. It then decides which fuel goes where.</summary>
        public static bool HasFeeder(ConnectionGroup start, uint selfShip, ushort selfPart) => start != null && Follow(start).Passed.Contains("MAFeeder");

        /// <summary>Every part on the line, also those without an inventory, such as the Sorter that ends it.</summary>
        public static List<PartContext> PartsOnLine(ConnectionGroup start) => Follow(start).Parts;

        private static Line Follow(ConnectionGroup start)
        {
            float now = UnityEngine.Time.unscaledTime;
            if (Lines.TryGetValue(start, out Line line) && now < line.Until) return line;
            if (Lines.Count > 400) Lines.Clear();
            line = new Line { Until = now + Remember, Stores = new List<Store>(), Passed = new HashSet<string>() };
            Lines[start] = line;
            var stores = new Dictionary<PartContext, Store>();
            ShipsServerTracker ships = GameRefs.Service<ShipsServerTracker>();
            if (ships == null) { line.Parts = new List<PartContext>(); return line; }
            Line made = line;
            line.Parts = Chain.Follow(new[] { start },
                // A fixed order keeps the result the same every tick.
                group => group.Sockets.Keys.Select(socket => socket.PartContext).Distinct()
                    .OrderBy(c => c.ShipId).ThenBy(c => c.PartId).ToList(),
                context =>
                {
                    Store store = Read(ships, context, made.Passed);
                    if (store == null) return Enumerable.Empty<ConnectionGroup>();
                    stores[context] = store;
                    return GroupsOf(context, store.Part);
                });
            line.Stores = line.Parts.Where(stores.ContainsKey).Select(context => stores[context]).ToList();
            return line;
        }

        private static Store Read(ShipsServerTracker ships, PartContext context, HashSet<string> passed)
        {
            TrackedShipServer ship = ships.GetShip(context.ShipId);
            if (ship == null || !ship.TryGetStatefulPart(context.PartId, out StatefulPart part) || !(part.State is IStoragePart)) return null;
            ContentPartDef def = ContentRegistry.PartDef(part.Settings.id);
            string asset = def != null && !def.Attached ? def.Asset : null;
            if (asset != null && NoInventory.Contains(asset)) { passed.Add(asset); return null; }
            return Look(ship, context, part, def, asset);
        }

        /// <summary>True for parts whose slots are there for the game's sake only. Nothing may be put in them.</summary>
        public static bool KeepsNothing(string asset) => NoInventory.Contains(asset);

        /// <summary>One part as a store, or null when it keeps nothing.</summary>
        public static Store Look(TrackedShipServer ship, PartContext context, StatefulPart part, ContentPartDef def, string asset)
        {
            if (!(part.State is IStoragePart) || asset != null && NoInventory.Contains(asset)) return null;
            PartConfig config = asset == null ? null : PartData.For(context.ShipId, context.PartId, def);
            return new Store
            {
                Ship = ship, PartId = context.PartId, Part = part, Asset = asset, Silo = asset == StorageSilo.PartAsset ? config : null,
                Recipe = Recipe.Of(asset) == null ? null : Recipe.Chosen(asset, (uint)config.GetInt("make", 0))
            };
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
            if (quantity <= 0 || !dest.Accepts(itemId) || !source.Alive || !dest.Alive || ReferenceEquals(source.Part, dest.Part)) return 0;
            IStoragePart from = source.State, to = dest.State;
            int moved = ItemLogic.Move(ref from, ref to, itemId, quantity, dest.Stack(itemId));
            if (moved == 0) return 0;
            source.Put(from);
            dest.Put(to);
            return moved;
        }

        /// <summary>Sends an item to chests, starting with silos for it, then chests that already hold some of it.</summary>
        public static int SendToChests(Store source, List<Store> stores, uint itemId, int quantity)
        {
            int moved = 0;
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (Store chest in stores)
                {
                    if (moved >= quantity) return moved;
                    if (!chest.IsChest || (pass == 0) != (chest.Silo != null)) continue;
                    if (pass == 1 && chest.Count(itemId) == 0) continue;
                    moved += Move(source, chest, itemId, quantity - moved);
                }
            }
            return moved;
        }

        /// <summary>Sends an item to chests, and straight into machines on the line that can use it.</summary>
        public static int Deliver(Store source, List<Store> stores, uint itemId, int quantity)
        {
            int moved = 0;
            foreach (Store machine in stores)
            {
                if (moved >= quantity) return moved;
                int want = Wants(machine, itemId) - machine.Count(itemId);
                if (want > 0) moved += Move(source, machine, itemId, System.Math.Min(want, quantity - moved));
            }
            return moved + SendToChests(source, stores, itemId, quantity - moved);
        }

        /// <summary>How many of an item a machine likes to hold, or 0 when it has no use for it.</summary>
        private static int Wants(Store machine, uint item)
        {
            if (machine.Recipe != null) return machine.Recipe.Needs(item) * Kind.Of(machine.Asset).Rounds(machine.Recipe);
            if (machine.Asset == IndustrialGenerator.PartAsset) return PowerFuel.Of(item) != null ? 20 : 0;
            if (!machine.IsMachine) return 0;
            if (!Supply.BurnsFuel(machine)) return Supply.Basic(machine) == item ? 10 : 0;
            InventorySlot slot = machine.State.GetSlot(0);
            uint holding = slot.HasItem && slot.Quantity > 0 ? slot.ItemId : 0;
            return (holding == 0 || holding == item) && Fuel.All.Any(f => f.Id == item) && Fuel.Of(item, machine.Asset == Burners.BlastAsset) != null ? 10 : 0;
        }
    }

    internal static class Materials
    {
        public const uint Iron = 101, Glass = 102, Shard = 103, Aluminum = 104, Ice = 109, Wood = 110, Copper = 112;
        /// <summary>Materials that come out of the ground.</summary>
        public static readonly uint[] Mined = { Wood, Iron, Copper, Aluminum, Glass, Ice, Shard };
        /// <summary>Solid materials offered in the menus.</summary>
        private static readonly uint[] Ours = Mined.Concat(new[] { Fuel.Charcoal, Fuel.StarFuel, Recipe.Steel, Core.Laser, Core.Star }).Concat(Goods.New).ToArray();
        private static uint[] _withCoal;
        public static bool HasCoal => ItemCatalog.ById(Goods.Coal) != null;
        /// <summary>Solid materials offered in the menus. Coal is only there with Demo Unlock All.</summary>
        public static uint[] Known => !HasCoal ? Ours : _withCoal ?? (_withCoal = Ours.Take(Mined.Length).Concat(new[] { Goods.Coal }).Concat(Ours.Skip(Mined.Length)).ToArray());
        public static readonly uint[] Fluids = { Goods.Ethanol, Goods.Oxygen, Goods.Hydrogen };

        public static string Name(uint id) => ItemCatalog.NameOf(id) ?? ("Item " + id);

        private static readonly HashSet<uint> Plural = new HashSet<uint> { Shard, Goods.Plate, Goods.Component, Goods.Motor, Goods.Frame, Goods.Circuit, Goods.Processor, Goods.AdvancedFrame, Core.Laser, Core.Star };
        /// <summary>"2 Steel Plates", "4 Copper Wire".</summary>
        public static string Amount(int count, uint id) => count + " " + Name(id) + (count != 1 && Plural.Contains(id) ? "s" : "");
    }
}
