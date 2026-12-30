using System;
using System.Collections.Generic;
using Items.Model;
using Ships.Interface.Model.Parts.StateTypes;

namespace MaterialAutomation
{
    /// <summary>Inventory rules. No Unity or game services here, so the tests can run it outside the game.</summary>
    public static class ItemLogic
    {
        public static int Count(IStoragePart storage, uint itemId)
        {
            int total = 0;
            for (int i = 0; i < storage.SlotCount; i++)
            {
                InventorySlot slot = storage.GetSlot((byte)i);
                if (slot.HasItem && slot.ItemId == itemId) total += slot.Quantity;
            }
            return total;
        }

        /// <summary>Adds up to quantity items. Returns how many went in. Slots before firstSlot are left alone.</summary>
        public static int Add(ref IStoragePart storage, uint itemId, int quantity, int maxStack, int firstSlot = 0)
        {
            int added = 0;
            // Top up existing stacks before opening a new slot.
            for (int pass = 0; pass < 2 && quantity > 0; pass++)
            {
                for (int i = firstSlot; i < storage.SlotCount && quantity > 0; i++)
                {
                    InventorySlot slot = storage.GetSlot((byte)i);
                    bool sameItem = slot.HasItem && slot.ItemId == itemId;
                    if (pass == 0 ? !sameItem : slot.HasItem) continue;
                    int have = sameItem ? slot.Quantity : 0;
                    int move = Math.Min(maxStack - have, quantity);
                    if (move <= 0) continue;
                    storage = storage.WithUpdatedSlot((byte)i, new InventorySlot { HasItem = true, ItemId = itemId, Quantity = (byte)(have + move) });
                    quantity -= move;
                    added += move;
                }
            }
            return added;
        }

        public static int Remove(ref IStoragePart storage, uint itemId, int quantity)
        {
            int removed = 0;
            for (int i = storage.SlotCount - 1; i >= 0 && quantity > 0; i--)
            {
                InventorySlot slot = storage.GetSlot((byte)i);
                if (!slot.HasItem || slot.ItemId != itemId) continue;
                int move = Math.Min(slot.Quantity, quantity);
                int left = slot.Quantity - move;
                storage = storage.WithUpdatedSlot((byte)i, left > 0
                    ? new InventorySlot { HasItem = true, ItemId = itemId, Quantity = (byte)left }
                    : default(InventorySlot));
                quantity -= move;
                removed += move;
            }
            return removed;
        }

        public static bool HasRoom(IStoragePart storage, uint itemId, int maxStack, int firstSlot = 0)
        {
            for (int i = firstSlot; i < storage.SlotCount; i++)
            {
                InventorySlot slot = storage.GetSlot((byte)i);
                if (!slot.HasItem || (slot.ItemId == itemId && slot.Quantity < maxStack)) return true;
            }
            return false;
        }

        /// <summary>Moves items without ever creating or losing any. Returns how many moved.</summary>
        public static int Move(ref IStoragePart source, ref IStoragePart dest, uint itemId, int quantity, int maxStack, int firstSlot = 0)
        {
            int available = Math.Min(quantity, Count(source, itemId));
            if (available <= 0) return 0;
            int added = Add(ref dest, itemId, available, maxStack, firstSlot);
            if (added > 0) Remove(ref source, itemId, added);
            return added;
        }

        public static List<uint> Kinds(IStoragePart storage)
        {
            var kinds = new List<uint>();
            for (int i = 0; i < storage.SlotCount; i++)
            {
                InventorySlot slot = storage.GetSlot((byte)i);
                if (slot.HasItem && slot.Quantity > 0 && !kinds.Contains(slot.ItemId)) kinds.Add(slot.ItemId);
            }
            return kinds;
        }

        /// <summary>Turns on below low, off at high, and otherwise keeps its last answer.</summary>
        public static bool Refill(bool wasOn, int stock, int low, int high)
        {
            if (high < low) high = low;
            if (stock < low) return true;
            if (stock >= high) return false;
            return wasOn;
        }

        /// <summary>Picks from item to weight. roll is 0 up to but not including 1.</summary>
        public static uint Pick(IReadOnlyList<KeyValuePair<uint, int>> weights, double roll)
        {
            int total = 0;
            foreach (KeyValuePair<uint, int> entry in weights) total += Math.Max(0, entry.Value);
            if (total == 0) return 0;
            double target = roll * total;
            foreach (KeyValuePair<uint, int> entry in weights)
            {
                target -= Math.Max(0, entry.Value);
                if (target < 0) return entry.Key;
            }
            return weights[weights.Count - 1].Key;
        }
    }
}
