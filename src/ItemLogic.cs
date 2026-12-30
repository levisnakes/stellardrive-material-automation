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

        /// <summary>Adds up to quantity items. Returns how many went in.</summary>
        public static int Add(ref IStoragePart storage, uint itemId, int quantity, int maxStack)
        {
            int added = 0;
            // Top up existing stacks before opening a new slot.
            for (int pass = 0; pass < 2 && quantity > 0; pass++)
            {
                for (int i = 0; i < storage.SlotCount && quantity > 0; i++)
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

        /// <summary>True when all of this many items fit, so none are lost.</summary>
        public static bool HasRoom(IStoragePart storage, uint itemId, int quantity, int maxStack)
        {
            int room = 0;
            for (int i = 0; i < storage.SlotCount; i++)
            {
                InventorySlot slot = storage.GetSlot((byte)i);
                if (!slot.HasItem) room += maxStack;
                else if (slot.ItemId == itemId) room += Math.Max(0, maxStack - slot.Quantity);
            }
            return room >= Math.Max(1, quantity);
        }

        /// <summary>Moves items without ever creating or losing any. Returns how many moved.</summary>
        public static int Move(ref IStoragePart source, ref IStoragePart dest, uint itemId, int quantity, int maxStack)
        {
            int available = Math.Min(quantity, Count(source, itemId));
            if (available <= 0) return 0;
            int added = Add(ref dest, itemId, available, maxStack);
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

        /// <summary>How many to throw out now, so that keep are always left.</summary>
        public static int Extra(int stock, int keep, int atOnce) => Math.Max(0, Math.Min(stock - Math.Max(0, keep), atOnce));

        /// <summary>Turns on below low, off at high, and otherwise keeps its last answer.</summary>
        public static bool Refill(bool wasOn, int stock, int low, int high)
        {
            if (high < low) high = low;
            if (stock < low) return true;
            if (stock >= high) return false;
            return wasOn;
        }
    }
}
