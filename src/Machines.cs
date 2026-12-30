using System;
using System.Collections.Generic;
using System.Linq;
using Items.Model;
using SDModKit.Content;
using SDModKit.Game;
using Ships.Interface.Model.Parts;
using Ships.Interface.Model.Parts.Common;
using Ships.Interface.Model.Parts.State;
using Ships.Interface.Model.Parts.StateTypes;
using Ships.Cables;
using Ships.Cables.Power;
using UnityEngine;
using PartKey = System.ValueTuple<uint, ushort>;

namespace MaterialAutomation
{
    /// <summary>What a machine remembers while the world is open.</summary>
    internal sealed class Memory
    {
        public float Timer;
        public float Progress;
        public float Fuel;
        public bool Working;
        public bool On;
        public bool Loaded;
        public string Status = "";
        public IReadOnlyList<Rock> Rocks = Array.Empty<Rock>();
        public float RockTimer;
    }

    internal static class Machines
    {
        private static readonly Dictionary<PartKey, Memory> All = new Dictionary<PartKey, Memory>();

        public static Memory Of(ContentPart part)
        {
            var key = (part.ShipId, part.PartId);
            if (!All.TryGetValue(key, out Memory memory)) All[key] = memory = new Memory();
            return memory;
        }

        public static bool TryGet(uint ship, ushort part, out Memory memory) => All.TryGetValue((ship, part), out memory);
        public static void Forget(uint ship, ushort part) => All.Remove((ship, part));
        public static void Clear() => All.Clear();
    }

    public abstract class Machine : PartBehaviour
    {
        public override void OnPartRemoved(uint shipId, ushort partId) => Machines.Forget(shipId, partId);

        public override string Status(ContentPart part)
            => Machines.TryGet(part.ShipId, part.PartId, out Memory memory) ? memory.Status : "";

        private protected static bool Every(Memory memory, float deltaTime, float seconds)
        {
            memory.Timer += deltaTime;
            if (memory.Timer < seconds) return false;
            memory.Timer = 0f;
            return true;
        }

        /// <summary>The part's own inventory as it is right now.</summary>
        protected static IStoragePart Inventory(ContentPart part)
            => part.Ship.TryGetStatefulPart(part.PartId, out StatefulPart live) ? live.State as IStoragePart : null;

        protected static void AddStatus(ContentPart part, List<ConfigRow> rows)
        {
            if (Machines.TryGet(part.ShipId, part.PartId, out Memory memory) && memory.Status.Length > 0)
                rows.Add(new ConfigRow { Label = "Status", Value = memory.Status });
        }

        protected static ConfigRow Number(ContentPart part, string label, string key, int fallback, int min, int max)
        {
            int[] steps = { -10, -1, 1, 10 };
            return new ConfigRow
            {
                Label = label,
                Value = part.Config.GetInt(key, fallback).ToString(),
                Choices = new[] { "-10", "-1", "+1", "+10" },
                OnChoose = i => part.Config.Set(key, Mathf.Clamp(part.Config.GetInt(key, fallback) + steps[i], min, max))
            };
        }

        protected static ConfigRow Picker(IEnumerable<uint> items, Func<uint, bool> chosen, Action<uint> click)
        {
            return new ConfigRow
            {
                Icons = items.Select(id => new ConfigIcon
                {
                    Name = Materials.Name(id),
                    Image = ItemCatalog.Thumbnail(id),
                    State = chosen(id) ? 1 : 0,
                    OnClick = () => click(id)
                }).ToList()
            };
        }

        /// <summary>Pushes a machine's finished items into the chests on its pipes.</summary>
        protected static void PushOut(ContentPart part, string asset, int perItem)
        {
            var group = Network.Group(part.ShipId, part.PartId, 0);
            if (group == null && asset == ShipSaw.Asset) group = Network.Group(part.ShipId, part.PartId, 1);
            IStoragePart inventory = Inventory(part);
            if (group == null || inventory == null) return;
            List<uint> kinds = ItemLogic.Kinds(inventory);
            if (kinds.Count == 0) return;
            List<Store> stores = Network.Stores(group, part.ShipId, part.PartId);
            var ship = GameRefs.Service<Ships.Services.ShipsServerTracker>()?.GetShip(part.ShipId);
            if (ship == null || stores.Count == 0) return;
            var self = new Store { Ship = ship, PartId = part.PartId, State = inventory, Asset = asset };
            foreach (uint item in kinds)
                if (self.MayTake(item)) Network.SendToChests(self, stores, item, perItem);
        }
    }

    /// <summary>Early machine: burns wood and slowly digs up whatever materials lie nearby. Never runs out.</summary>
    public sealed class WoodDrill : Machine
    {
        public const float SecondsPerItem = 12f;
        public const float SecondsPerWood = 60f;
        public const float Reach = 3f;
        public const float SurveyRange = 40f;
        private const float SiteSize = 30f;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!memory.Loaded)
            {
                memory.Loaded = true;
                memory.Fuel = part.Config.GetFloat("fuel", 0f);
            }
            if (memory.Working)
            {
                float used = Mathf.Min(memory.Fuel, deltaTime);
                memory.Fuel -= used;
                memory.Progress += used;
            }
            if (!Every(memory, deltaTime, 1f)) return;
            memory.Status = Step(part, memory);
            if (Math.Abs(part.Config.GetFloat("fuel", 0f) - memory.Fuel) >= 5f) part.Config.Set("fuel", memory.Fuel);
            PushOut(part, "MAWoodDrill", 5);
        }

        private static string Step(ContentPart part, Memory memory)
        {
            memory.Working = false;
            if (!Ground.TryHeight(part, out float height, out ulong planet, out Vector3 position)) return "Needs to be on a planet";
            if (height > Reach) return "Not touching the ground (" + height.ToString("0.0") + " m up)";
            List<KeyValuePair<uint, int>> found = Survey(part, planet, position);
            if (found.Count == 0) return "No materials nearby";
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return "";
            // Only dig for things that still fit, so no work is wasted.
            found = found.Where(f => ItemLogic.HasRoom(inventory, f.Key, ItemMove.MaxStack(f.Key), 1)).ToList();
            if (found.Count == 0) return "Full";
            if (memory.Progress >= SecondsPerItem)
            {
                uint item = ItemLogic.Pick(found, UnityEngine.Random.value * 0.999999);
                if (ItemLogic.Add(ref inventory, item, 1, ItemMove.MaxStack(item), 1) > 0) part.Ship.UpdatePartState(part.PartId, inventory);
                memory.Progress -= SecondsPerItem;
            }
            if (memory.Fuel <= 0.01f)
            {
                if (ItemLogic.Remove(ref inventory, Materials.Wood, 1) == 0) return "Out of wood";
                part.Ship.UpdatePartState(part.PartId, inventory);
                memory.Fuel += SecondsPerWood;
                part.Config.Set("fuel", memory.Fuel);
            }
            memory.Working = true;
            return "Digging";
        }

        /// <summary>
        /// Rocks around the drill decide what it digs. The list is saved, so the drill keeps
        /// working after those rocks have been mined, until it moves to another place.
        /// </summary>
        private static List<KeyValuePair<uint, int>> Survey(ContentPart part, ulong planet, Vector3 position)
        {
            var saved = new Dictionary<uint, int>();
            Vector3 savedAt = new Vector3(part.Config.GetFloat("siteX", 0f), part.Config.GetFloat("siteY", 0f), part.Config.GetFloat("siteZ", 0f));
            bool sameSite = part.Config.GetString("sitePlanet", "") == planet.ToString() && Vector3.Distance(savedAt, position) < SiteSize;
            if (sameSite)
            {
                foreach (string entry in part.Config.GetString("site", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] pair = entry.Split(':');
                    if (pair.Length == 2 && uint.TryParse(pair[0], out uint id) && int.TryParse(pair[1], out int weight)) saved[id] = weight;
                }
            }
            bool changed = !sameSite;
            foreach (IGrouping<uint, Rock> kind in Ground.Rocks(part, SurveyRange).GroupBy(r => r.ItemId))
            {
                // Wood is its fuel and shards are the rare find, so the drill gives neither.
                if (kind.Key == Materials.Wood || kind.Key == Materials.Shard) continue;
                int count = kind.Count();
                if (saved.TryGetValue(kind.Key, out int before) && before >= count) continue;
                saved[kind.Key] = count;
                changed = true;
            }
            if (changed && saved.Count > 0)
            {
                part.Config.Set("sitePlanet", planet.ToString());
                if (!sameSite)
                {
                    part.Config.Set("siteX", position.x);
                    part.Config.Set("siteY", position.y);
                    part.Config.Set("siteZ", position.z);
                }
                part.Config.Set("site", string.Join(",", saved.Select(s => s.Key + ":" + s.Value)));
            }
            return saved.OrderBy(s => s.Key).ToList();
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Label = "Fuel", Value = "Wood" });
            var names = part.Config.GetString("site", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => uint.TryParse(e.Split(':')[0], out uint id) ? Materials.Name(id) : null).Where(n => n != null).ToList();
            rows.Add(new ConfigRow { Label = "Finds here", Value = names.Count == 0 ? "Nothing yet" : string.Join(", ", names) });
        }
    }

    /// <summary>Later machine: uses ship power to break whole rocks in range.</summary>
    public sealed class AutoMiner : Machine
    {
        public const float Watts = 1500f;
        public const float SecondsPerRock = 6f;
        public const float Range = 30f;

        internal static bool Wanted(ContentPart part, uint item)
            => part.Config.Has("mine") ? part.Config.GetIds("mine").Contains(item) : item != Materials.Shard;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            float power = 0f;
            var powerTracker = GameRefs.Service<PowerServerTracker>();
            if (memory.Working && powerTracker != null
                && powerTracker.TryGetGroupFromSocket(new EntityPartSocket(part.ShipId, part.PartId, 1), out PowerGroupServerState state))
                power = state.NormalizedConsumerRate;
            if (memory.Working) memory.Progress += deltaTime * power;
            if (!Every(memory, deltaTime, 0.5f)) return;
            memory.Status = Step(part, memory, power);
            PushOut(part, "MAAutoMiner", 20);
        }

        private static string Step(ContentPart part, Memory memory, float power)
        {
            bool wasWorking = memory.Working;
            memory.Working = false;
            var connections = GameRefs.Service<ConnectionsServerTracker>();
            var signal = new EntityPartSocket(part.ShipId, part.PartId, 2);
            if (connections != null && connections.TryGetSignalConnectionGroupWithSocket(signal, out _)
                && Math.Abs(connections.GetSocketSignalValue(signal)) < 0.001) return "Turned off by signal";
            IStoragePart inventory = Inventory(part);
            if (inventory == null) return "";

            memory.RockTimer -= 0.5f;
            if (memory.RockTimer <= 0f || memory.Progress >= SecondsPerRock)
            {
                memory.RockTimer = 3f;
                memory.Rocks = Ground.Rocks(part, Range);
            }
            List<Rock> wanted = memory.Rocks.Where(r => r.Object != null && Wanted(part, r.ItemId)).ToList();
            if (wanted.Count == 0) { memory.Progress = 0f; return "No rocks in range"; }
            int found = wanted.FindIndex(r => ItemLogic.HasRoom(inventory, r.ItemId, ItemMove.MaxStack(r.ItemId)));
            if (found < 0) return "Full";
            Rock rock = wanted[found];

            memory.Working = true;
            if (memory.Progress >= SecondsPerRock)
            {
                memory.Progress = 0f;
                ItemDrop drop = rock.Object.GetItemDrop();
                if (Ground.Destroy(rock.Id))
                {
                    if (ItemLogic.Add(ref inventory, drop.ItemId, drop.Quantity, ItemMove.MaxStack(drop.ItemId)) > 0)
                        part.Ship.UpdatePartState(part.PartId, inventory);
                    memory.RockTimer = 0f;
                }
            }
            if (wasWorking && power <= 0.001f) return "No power";
            return wasWorking && power < 0.99f ? "Mining slowly, low power" : "Mining " + Materials.Name(rock.ItemId);
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Mine these" });
            rows.Add(Picker(Materials.Known, id => Wanted(part, id), id =>
            {
                List<uint> chosen = Materials.Known.Where(k => Wanted(part, k)).ToList();
                if (!chosen.Remove(id)) chosen.Add(id);
                part.Config.SetIds("mine", chosen);
            }));
        }
    }

    /// <summary>Keeps wood and ice stocked in every machine on its pipes, using the chests on the same pipes.</summary>
    public sealed class Feeder : Machine
    {
        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(memory, deltaTime, 1f)) return;
            memory.Working = false;
            List<Store> stores = Network.Stores(Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1), part.ShipId, part.PartId);
            int keep = part.Config.GetInt("keep", 10);
            bool anyMachine = false, short_ = false;
            foreach (Store machine in stores)
            {
                if (!machine.IsMachine && !machine.IsDrill) continue;
                anyMachine = true;
                uint fuel = machine.State is ElectrolyzerState ? Materials.Ice : Materials.Wood;
                int need = keep - ItemLogic.Count(machine.State, fuel);
                foreach (Store source in stores)
                {
                    if (need <= 0) break;
                    if (!source.MayTake(fuel)) continue;
                    // A drill's first slot is the only one kept for wood.
                    int moved = machine.IsDrill ? FeedDrill(source, machine, need) : Network.Move(source, machine, fuel, need);
                    need -= moved;
                    memory.Working |= moved > 0;
                }
                short_ |= need > 0;
            }
            memory.Status = !anyMachine ? "No machines connected" : short_ ? "Needs more wood or ice" : "All machines stocked";
        }

        internal static int FeedDrill(Store source, Store drill, int need)
        {
            InventorySlot slot = drill.State.GetSlot(0);
            if (slot.HasItem && slot.ItemId != Materials.Wood) return 0;
            int room = ItemMove.MaxStack(Materials.Wood) - (slot.HasItem ? slot.Quantity : 0);
            int amount = Math.Min(Math.Min(need, room), ItemLogic.Count(source.State, Materials.Wood));
            if (amount <= 0) return 0;
            IStoragePart from = source.State;
            ItemLogic.Remove(ref from, Materials.Wood, amount);
            source.State = from;
            drill.State = drill.State.WithUpdatedSlot(0, new InventorySlot
            {
                HasItem = true, ItemId = Materials.Wood, Quantity = (byte)((slot.HasItem ? slot.Quantity : 0) + amount)
            });
            source.Save();
            drill.Save();
            return amount;
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(Number(part, "Keep in each machine", "keep", 10, 1, 20));
        }
    }

    /// <summary>Takes from the IN pipes. Chosen materials go to MATCH, the rest to REST.</summary>
    public sealed class Sorter : Machine
    {
        private const int PerStep = 5;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Every(memory, deltaTime, 0.5f)) return;
            memory.Working = false;
            var input = Network.Group(part.ShipId, part.PartId, 0);
            var match = Network.Group(part.ShipId, part.PartId, 1);
            var rest = Network.Group(part.ShipId, part.PartId, 2);
            if (input == null) { memory.Status = "Nothing connected to IN"; return; }
            if (match == null && rest == null) { memory.Status = "Nothing connected to MATCH or REST"; return; }
            // Joining IN to an output would send the same items round for ever.
            if (input.Id == match?.Id || input.Id == rest?.Id) { memory.Status = "IN is joined to an output"; return; }

            List<Store> sources = Network.Stores(input, part.ShipId, part.PartId);
            List<Store> matchStores = Network.Stores(match, part.ShipId, part.PartId);
            List<Store> restStores = Network.Stores(rest, part.ShipId, part.PartId);
            // One chest wired to both sides would do the same.
            matchStores.RemoveAll(m => sources.Any(s => s.Ship == m.Ship && s.PartId == m.PartId));
            restStores.RemoveAll(m => sources.Any(s => s.Ship == m.Ship && s.PartId == m.PartId));
            List<uint> filter = part.Config.GetIds("filter");
            int left = PerStep;
            bool stuck = false;
            foreach (Store source in sources)
            {
                foreach (uint item in ItemLogic.Kinds(source.State))
                {
                    if (left <= 0) break;
                    if (!source.MayTake(item)) continue;
                    int moved = Network.SendToChests(source, filter.Contains(item) ? matchStores : restStores, item, left);
                    left -= moved;
                    stuck |= moved == 0;
                }
            }
            memory.Working = left < PerStep;
            memory.Status = memory.Working ? "Sorting" : stuck ? "Output is full or not connected" : "Waiting for items";
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Send to MATCH" });
            IEnumerable<uint> items = Materials.Known;
            rows.Add(Picker(items, id => part.Config.GetIds("filter").Contains(id), id =>
            {
                List<uint> filter = part.Config.GetIds("filter");
                if (!filter.Remove(id)) filter.Add(id);
                part.Config.SetIds("filter", filter);
            }));
        }
    }

    /// <summary>Counts one material in the connected chests and gives a signal of 1 when it needs refilling.</summary>
    public sealed class StockMonitor : Machine
    {
        public const byte SignalSocket = 2;

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!memory.Loaded)
            {
                memory.Loaded = true;
                memory.On = part.Config.GetBool("on", false);
            }
            if (!Every(memory, deltaTime, 0.5f)) return;
            var group = Network.Group(part.ShipId, part.PartId, 0) ?? Network.Group(part.ShipId, part.PartId, 1);
            uint item = (uint)part.Config.GetInt("item", (int)Materials.Wood);
            int stock = 0;
            bool anyChest = false;
            foreach (Store store in Network.Stores(group, part.ShipId, part.PartId))
            {
                if (!store.IsChest) continue;
                anyChest = true;
                stock += ItemLogic.Count(store.State, item);
            }
            // With no chest to read, stay off rather than ask for materials for ever.
            memory.On = anyChest && ItemLogic.Refill(memory.On, stock, part.Config.GetInt("low", 20), part.Config.GetInt("high", 100));
            memory.Working = memory.On;
            if (part.Config.GetBool("on", false) != memory.On) part.Config.Set("on", memory.On);
            memory.Status = !anyChest ? "No chest connected" : Materials.Name(item) + ": " + stock + (memory.On ? ", signal on" : ", signal off");
        }

        public override void DescribeConfig(ContentPart part, List<ConfigRow> rows)
        {
            AddStatus(part, rows);
            rows.Add(new ConfigRow { Section = "Watch" });
            rows.Add(Picker(Materials.Known, id => part.Config.GetInt("item", (int)Materials.Wood) == id, id => part.Config.Set("item", (int)id)));
            rows.Add(Number(part, "Signal on below", "low", 20, 1, 1000));
            rows.Add(Number(part, "Signal off at", "high", 100, 1, 1000));
        }
    }
}
