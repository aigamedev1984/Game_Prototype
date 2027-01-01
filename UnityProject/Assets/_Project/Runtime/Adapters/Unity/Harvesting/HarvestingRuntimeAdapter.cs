using STL.Core;
using STL.Gameplay.Harvesting;
using UnityEngine;
using STL.Adapters.Unity.Inventory;

namespace STL.Adapters.Unity.Harvesting
{
    [DefaultExecutionOrder(-70)]
    public sealed class HarvestingRuntimeAdapter : MonoBehaviour
    {
        private HarvestingService _service;

        private void Awake()
        {
            _service = new HarvestingService();
        }

        public ResourceNodeState RegisterNode(string nodeId, ResourceNodeDefinition definition) =>
            RegisterNode(StableId.Create(nodeId), definition);

        public ResourceNodeState RegisterNode(StableId nodeId, ResourceNodeDefinition definition) =>
            _service.RegisterNode(nodeId, definition);

        public HarvestResult ApplyHit(string nodeId, InventoryRuntimeAdapter inventory) =>
            ApplyHit(StableId.Create(nodeId), inventory);

        public HarvestResult ApplyHit(StableId nodeId, InventoryRuntimeAdapter inventory)
        {
            if (inventory == null || inventory.State == null)
                throw new System.InvalidOperationException("Inventory runtime adapter is not initialized.");
            return _service.ApplyHit(nodeId, inventory.State);
        }

        public bool TryGetNode(string nodeId, out ResourceNodeState state) =>
            _service.TryGetNode(StableId.Create(nodeId), out state);
    }
}
