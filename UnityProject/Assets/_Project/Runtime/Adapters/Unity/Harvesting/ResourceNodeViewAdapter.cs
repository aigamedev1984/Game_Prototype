using STL.Gameplay.Harvesting;
using UnityEngine;
using STL.Adapters.Unity.Inventory;

namespace STL.Adapters.Unity.Harvesting
{
    public sealed class ResourceNodeViewAdapter : MonoBehaviour
    {
        [SerializeField] private string persistentNodeId;
        [SerializeField] private ResourceNodeDefinitionAsset definition;
        [SerializeField] private HarvestingRuntimeAdapter harvesting;
        [SerializeField] private InventoryRuntimeAdapter inventory;

        private ResourceNodeState _state;

        private void Awake()
        {
            if (string.IsNullOrWhiteSpace(persistentNodeId) || definition == null || harvesting == null)
            {
                Debug.LogError("[Harvesting] Resource node requires a persistent ID, definition, and harvesting service.", this);
                enabled = false;
                return;
            }

            _state = harvesting.RegisterNode(persistentNodeId, definition.ToDomain());
            if (_state.IsDepleted) SetVisualsEnabled(false);
        }

        public HarvestResult TryHarvest()
        {
            if (!enabled || _state == null || inventory == null)
                return new HarvestResult(HarvestOutcome.Unavailable, 0, default(STL.Core.StableId), 0);

            HarvestResult result = harvesting.ApplyHit(_state.NodeId, inventory);
            if (result.Outcome == HarvestOutcome.Harvested) SetVisualsEnabled(false);
            return result;
        }

        private void SetVisualsEnabled(bool value)
        {
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = value;
            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
                collider.enabled = value;
        }
    }
}
