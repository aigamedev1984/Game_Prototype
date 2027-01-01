using STL.Core;
using STL.Gameplay.Inventory;
using UnityEngine;

namespace STL.Adapters.Unity.Inventory
{
    [DefaultExecutionOrder(-80)]
    public sealed class InventoryRuntimeAdapter : MonoBehaviour
    {
        [SerializeField, Min(1)] private int slotCapacity = 20;
        private InventoryState _state;

        public InventoryState State => _state;

        private void Awake()
        {
            _state = new InventoryState(Mathf.Max(1, slotCapacity));
        }

        public int Count(string itemId) => Count(StableId.Create(itemId));
        public int Count(StableId itemId) => _state == null ? 0 : _state.Count(itemId);

        public bool TryAdd(string itemId, int quantity, int maximumStackSize) =>
            TryAdd(StableId.Create(itemId), quantity, maximumStackSize);

        public bool TryAdd(StableId itemId, int quantity, int maximumStackSize) =>
            _state != null && _state.TryAdd(itemId, quantity, maximumStackSize);

        public bool TryRemove(string itemId, int quantity) =>
            TryRemove(StableId.Create(itemId), quantity);

        public bool TryRemove(StableId itemId, int quantity) =>
            _state != null && _state.TryRemove(itemId, quantity);

        private void OnValidate()
        {
            slotCapacity = Mathf.Max(1, slotCapacity);
        }
    }
}
