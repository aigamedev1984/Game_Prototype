using System;
using STL.Core;
using STL.Gameplay.Inventory;

namespace STL.Gameplay.Harvesting
{
    public sealed class ResourceNodeDefinition
    {
        public StableId Id { get; }
        public StableId YieldItemId { get; }
        public int HitsToHarvest { get; }
        public int YieldQuantity { get; }
        public int MaximumStackSize { get; }

        public ResourceNodeDefinition(StableId id, StableId yieldItemId, int hitsToHarvest,
            int yieldQuantity, int maximumStackSize)
        {
            if (!id.IsValid) throw new ArgumentException("Resource definition ID is required.", nameof(id));
            if (!yieldItemId.IsValid) throw new ArgumentException("Yield item ID is required.", nameof(yieldItemId));
            if (hitsToHarvest <= 0) throw new ArgumentOutOfRangeException(nameof(hitsToHarvest));
            if (yieldQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(yieldQuantity));
            if (maximumStackSize <= 0) throw new ArgumentOutOfRangeException(nameof(maximumStackSize));
            Id = id; YieldItemId = yieldItemId; HitsToHarvest = hitsToHarvest;
            YieldQuantity = yieldQuantity; MaximumStackSize = maximumStackSize;
        }
    }

    /// <summary>Persistent node state is separate from its GameObject/mesh presentation.</summary>
    public sealed class ResourceNodeState
    {
        public StableId NodeId { get; }
        public ResourceNodeDefinition Definition { get; }
        public int HitsRemaining { get; private set; }
        public bool IsDepleted => HitsRemaining == 0;

        public ResourceNodeState(StableId nodeId, ResourceNodeDefinition definition, int hitsRemaining = -1)
        {
            if (!nodeId.IsValid) throw new ArgumentException("Resource node identity is required.", nameof(nodeId));
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (hitsRemaining == -1) hitsRemaining = definition.HitsToHarvest;
            if (hitsRemaining < 0 || hitsRemaining > definition.HitsToHarvest)
                throw new ArgumentOutOfRangeException(nameof(hitsRemaining));
            NodeId = nodeId; HitsRemaining = hitsRemaining;
        }

        internal void ApplyHit()
        {
            if (HitsRemaining > 0) HitsRemaining--;
        }
    }

    public enum HarvestOutcome { OutOfRange, Unavailable, Damaged, Harvested, InventoryFull }

    public readonly struct HarvestResult
    {
        public HarvestOutcome Outcome { get; }
        public int HitsRemaining { get; }
        public StableId ItemId { get; }
        public int YieldQuantity { get; }

        public HarvestResult(HarvestOutcome outcome, int hitsRemaining, StableId itemId, int yieldQuantity)
        {
            Outcome = outcome; HitsRemaining = hitsRemaining; ItemId = itemId; YieldQuantity = yieldQuantity;
        }
    }

    /// <summary>Harvest rules are independent of input, range queries, colliders, and visuals.</summary>
    public static class HarvestingRules
    {
        public static HarvestResult ApplyHit(ResourceNodeState node, InventoryState inventory)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            ResourceNodeDefinition definition = node.Definition;
            if (node.IsDepleted)
                return new HarvestResult(HarvestOutcome.Unavailable, 0, definition.YieldItemId, 0);

            // Preserve the legacy rule: do not consume the final hit unless the full yield can be stored.
            if (node.HitsRemaining == 1
                && !inventory.TryAdd(definition.YieldItemId, definition.YieldQuantity, definition.MaximumStackSize))
                return new HarvestResult(HarvestOutcome.InventoryFull, 1, definition.YieldItemId, 0);

            node.ApplyHit();
            return node.IsDepleted
                ? new HarvestResult(HarvestOutcome.Harvested, 0, definition.YieldItemId, definition.YieldQuantity)
                : new HarvestResult(HarvestOutcome.Damaged, node.HitsRemaining, definition.YieldItemId, 0);
        }
    }
}
