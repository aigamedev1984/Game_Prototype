using System.Collections.Generic;
using STL.Core;
using STL.Gameplay.Construction;
using STL.Adapters.Unity.Inventory;
using STL.Adapters.Unity.World;
using UnityEngine;

namespace STL.Adapters.Unity.Construction
{
    [DefaultExecutionOrder(-60)]
    public sealed class ConstructionRuntimeAdapter : MonoBehaviour
    {
        [SerializeField] private InventoryRuntimeAdapter inventory;
        [SerializeField] private string woodItemId = "stl:item:wood";
        [SerializeField] private string stoneItemId = "stl:item:stone";
        [SerializeField, Min(0.1f)] private float gridSize = 4f;
        [SerializeField, Min(0.01f)] private float floorThickness = 0.12f;
        [SerializeField, Min(0.1f)] private float wallHeight = 6f;
        [SerializeField, Min(0.01f)] private float wallThickness = 0.12f;
        [SerializeField, Min(0.01f)] private float roofThickness = 0.12f;
        [SerializeField, Min(1f)] private float worldHalfExtent = 500f;
        [SerializeField, Range(0f, 1f)] private float maximumSlopeRatio = 0.18f;
        [SerializeField, Min(1)] private int floorCapacity = 512;
        [SerializeField, Min(4)] private int wallCapacity = 2048;
        [SerializeField, Min(1)] private int roofCapacity = 512;

        private ConstructionService _service;

        public ConstructionService Service => _service;
        public float GridSize => gridSize;
        public float MaximumSlopeRatio => maximumSlopeRatio;

        private void Awake()
        {
            if (inventory == null || inventory.State == null)
            {
                Debug.LogError("[Construction] Inventory runtime adapter is required.", this);
                enabled = false;
                return;
            }

            var config = new ConstructionConfig(
                StableId.Create(woodItemId),
                StableId.Create(stoneItemId),
                gridSize,
                floorThickness,
                wallHeight,
                wallThickness,
                roofThickness,
                worldHalfExtent,
                floorCapacity,
                wallCapacity,
                roofCapacity,
                maximumSlopeRatio: maximumSlopeRatio);
            _service = new ConstructionService(config, inventory.State);
        }

        public StableId CreateStructure() => _service.CreateStructure();
        public bool RemoveEmptyStructure(StableId structureId) => _service.RemoveEmptyStructure(structureId);

        public ConstructionResult TryPlaceFloor(StableId structureId, Vector3 hitPoint,
            float groundHeight, bool slopeValid, bool blocked)
        {
            return _service.TryPlaceFloor(structureId, ToWorldPoint(hitPoint), groundHeight, slopeValid, blocked);
        }

        public ConstructionResult TryPlaceWall(StableId structureId, GridCell cell, WallSide side, bool blocked) =>
            _service.TryPlaceWall(structureId, cell, side, blocked);

        public ConstructionResult TryPlaceRoof(StableId structureId) => _service.TryPlaceRoof(structureId);

        public ConstructionResult AddStarterShelter(Vector3 center, float groundHeight, bool blocked) =>
            _service.AddStarterShelter(ToWorldPoint(center), groundHeight, blocked);

        public bool IsInShelter(Vector3 unityPosition) => _service.IsInShelter(ToWorldPoint(unityPosition));

        public bool TryFindNearestFloor(Vector3 unityPosition, float maximumDistance,
            out StableId structureId, out GridCell cell) =>
            _service.TryFindNearestFloor(ToWorldPoint(unityPosition), maximumDistance, out structureId, out cell);

        public IReadOnlyList<ConstructionPiece> GetStructurePieces(StableId structureId) =>
            _service.GetStructurePieces(structureId);

        private static WorldPoint ToWorldPoint(Vector3 position) =>
            UnityWorldCoordinates.ToWorldPoint(position, new WorldPoint(0.0, 0.0, 0.0));

        private void OnValidate()
        {
            gridSize = Mathf.Max(0.1f, gridSize);
            floorThickness = Mathf.Max(0.01f, floorThickness);
            wallHeight = Mathf.Max(0.1f, wallHeight);
            wallThickness = Mathf.Max(0.01f, wallThickness);
            roofThickness = Mathf.Max(0.01f, roofThickness);
            worldHalfExtent = Mathf.Max(gridSize, worldHalfExtent);
            maximumSlopeRatio = Mathf.Clamp(maximumSlopeRatio, 0f, 1f);
            floorCapacity = Mathf.Max(1, floorCapacity);
            wallCapacity = Mathf.Max(4, wallCapacity);
            roofCapacity = Mathf.Max(1, roofCapacity);
        }
    }
}
