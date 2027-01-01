using System;
using STL.Core;

namespace STL.Gameplay.Inventory
{
    public readonly struct InventorySlot
    {
        public StableId ItemId { get; }
        public int Quantity { get; }
        public bool IsEmpty => !ItemId.IsValid || Quantity <= 0;

        public InventorySlot(StableId itemId, int quantity)
        {
            if (!itemId.IsValid) throw new ArgumentException("An inventory slot requires a stable item ID.", nameof(itemId));
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
            ItemId = itemId; Quantity = quantity;
        }
    }

    /// <summary>Bounded slot inventory with all-or-nothing transfers. Item definitions own stack limits.</summary>
    public sealed class InventoryState
    {
        private readonly InventorySlot?[] _slots;
        public int Capacity => _slots.Length;
        public int UsedSlots
        {
            get { int count = 0; for (int i = 0; i < _slots.Length; i++) if (_slots[i].HasValue) count++; return count; }
        }

        public InventoryState(int capacity = 20)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _slots = new InventorySlot?[capacity];
        }

        public int Count(StableId itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].HasValue) total += _slots[i].GetValueOrDefault().ItemId == itemId ? _slots[i].GetValueOrDefault().Quantity : 0;
            return total;
        }

        public bool TryAdd(StableId itemId, int quantity, int maximumStackSize)
        {
            if (!itemId.IsValid || quantity <= 0 || maximumStackSize <= 0) return false;
            int available = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].HasValue && _slots[i].GetValueOrDefault().ItemId == itemId)
                    available += maximumStackSize - _slots[i].GetValueOrDefault().Quantity;
                else if (!_slots[i].HasValue)
                    available += maximumStackSize;
            }
            if (available < quantity) return false;

            int remaining = quantity;
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (!_slots[i].HasValue) continue;
                InventorySlot current = _slots[i].GetValueOrDefault();
                if (current.ItemId != itemId) continue;
                int moved = Math.Min(remaining, maximumStackSize - current.Quantity);
                if (moved > 0) { _slots[i] = new InventorySlot(itemId, current.Quantity + moved); remaining -= moved; }
            }
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].HasValue) continue;
                int moved = Math.Min(remaining, maximumStackSize);
                _slots[i] = new InventorySlot(itemId, moved);
                remaining -= moved;
            }
            return remaining == 0;
        }

        public bool TryRemove(StableId itemId, int quantity)
        {
            if (!itemId.IsValid || quantity <= 0 || Count(itemId) < quantity) return false;
            int remaining = quantity;
            for (int i = _slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (!_slots[i].HasValue) continue;
                InventorySlot current = _slots[i].GetValueOrDefault();
                if (current.ItemId != itemId) continue;
                int removed = Math.Min(remaining, current.Quantity);
                remaining -= removed;
                _slots[i] = removed == current.Quantity ? (InventorySlot?)null
                    : new InventorySlot(itemId, current.Quantity - removed);
            }
            return remaining == 0;
        }

        public InventorySlot? GetSlot(int index) => _slots[index];
    }
}
