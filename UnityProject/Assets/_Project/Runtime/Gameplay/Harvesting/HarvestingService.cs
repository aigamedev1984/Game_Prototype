using System;
using System.Collections.Generic;
using STL.Core;
using STL.Gameplay.Inventory;
#nullable enable

namespace STL.Gameplay.Harvesting
{
    /// <summary>Owns persistent node state independently of streamed GameObjects and render meshes.</summary>
    public sealed class HarvestingService
    {
        private readonly Dictionary<StableId, ResourceNodeState> _nodes =
            new Dictionary<StableId, ResourceNodeState>();

        public int RegisteredNodeCount => _nodes.Count;

        public ResourceNodeState RegisterNode(StableId nodeId, ResourceNodeDefinition definition)
        {
            if (!nodeId.IsValid) throw new ArgumentException("Resource node identity is required.", nameof(nodeId));
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (_nodes.TryGetValue(nodeId, out ResourceNodeState? existing))
            {
                if (existing == null || existing.Definition.Id != definition.Id)
                    throw new InvalidOperationException("A stable resource node cannot change its definition.");
                return existing;
            }

            var state = new ResourceNodeState(nodeId, definition);
            _nodes.Add(nodeId, state);
            return state;
        }

        public bool TryGetNode(StableId nodeId, out ResourceNodeState? state) =>
            _nodes.TryGetValue(nodeId, out state);

        public HarvestResult ApplyHit(StableId nodeId, InventoryState inventory)
        {
            if (!_nodes.TryGetValue(nodeId, out ResourceNodeState? node) || node == null)
                return new HarvestResult(HarvestOutcome.Unavailable, 0, default(StableId), 0);
            return HarvestingRules.ApplyHit(node, inventory);
        }
    }
}
