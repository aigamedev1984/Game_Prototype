using System;
using System.Collections.Generic;
using STL.Core;
using STL.Gameplay.Inventory;
#nullable enable

namespace STL.Gameplay.Construction
{
    public enum ConstructionPieceType { Floor, Wall, Roof }
    public enum WallSide { North, South, East, West }
    public enum ConstructionOutcome
    {
        Placed, InvalidLocation, Occupied, MissingStructure, MissingFloor, AlreadyPlaced,
        IncompleteStructure, InventoryFull, CapacityReached
    }

    public readonly struct GridCell : IEquatable<GridCell>
    {
        public int X { get; }
        public int Z { get; }
        public GridCell(int x, int z) { X = x; Z = z; }
        public bool Equals(GridCell other) => X == other.X && Z == other.Z;
        public override bool Equals(object? obj) => obj is GridCell other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Z);
        public static bool operator ==(GridCell left, GridCell right) => left.Equals(right);
        public static bool operator !=(GridCell left, GridCell right) => !left.Equals(right);
    }

    public readonly struct WallEdge : IEquatable<WallEdge>
    {
        public GridCell Cell { get; }
        public WallSide Side { get; }
        public WallEdge(GridCell cell, WallSide side) { Cell = cell; Side = side; }
        public bool Equals(WallEdge other) => Cell == other.Cell && Side == other.Side;
        public override bool Equals(object? obj) => obj is WallEdge other && Equals(other);
        public override int GetHashCode() => unchecked((Cell.GetHashCode() * 397) ^ (int)Side);
    }

    public sealed class ConstructionConfig
    {
        public double GridSize { get; }
        public double FloorThickness { get; }
        public double WallHeight { get; }
        public double WallThickness { get; }
        public double RoofThickness { get; }
        public double WorldHalfExtent { get; }
        public double MaximumSlopeRatio { get; }
        public int FloorCapacity { get; }
        public int WallCapacity { get; }
        public int RoofCapacity { get; }
        public int FloorWoodCost { get; }
        public int WallWoodCost { get; }
        public int RoofWoodCost { get; }
        public int RoofStoneCost { get; }
        public StableId WoodItemId { get; }
        public StableId StoneItemId { get; }

        public ConstructionConfig(StableId woodItemId, StableId stoneItemId,
            double gridSize = 4.0, double floorThickness = 0.12, double wallHeight = 6.0,
            double wallThickness = 0.12, double roofThickness = 0.12, double worldHalfExtent = 500.0,
            int floorCapacity = 512, int wallCapacity = 2048, int roofCapacity = 512,
            int floorWoodCost = 2, int wallWoodCost = 3, int roofWoodCost = 2, int roofStoneCost = 1,
            double maximumSlopeRatio = 0.18)
        {
            if (!woodItemId.IsValid || !stoneItemId.IsValid) throw new ArgumentException("Construction resource IDs are required.");
            ValidatePositive(gridSize, nameof(gridSize));
            ValidatePositive(floorThickness, nameof(floorThickness));
            ValidatePositive(wallHeight, nameof(wallHeight));
            ValidatePositive(wallThickness, nameof(wallThickness));
            ValidatePositive(roofThickness, nameof(roofThickness));
            ValidatePositive(worldHalfExtent, nameof(worldHalfExtent));
            if (worldHalfExtent <= gridSize / 2.0) throw new ArgumentOutOfRangeException(nameof(worldHalfExtent));
            if (double.IsNaN(maximumSlopeRatio) || double.IsInfinity(maximumSlopeRatio) || maximumSlopeRatio < 0.0) throw new ArgumentOutOfRangeException(nameof(maximumSlopeRatio));
            if (floorCapacity <= 0 || wallCapacity <= 0 || roofCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(floorCapacity));
            if (floorWoodCost < 0 || wallWoodCost < 0 || roofWoodCost < 0 || roofStoneCost < 0)
                throw new ArgumentOutOfRangeException(nameof(floorWoodCost));
            WoodItemId = woodItemId; StoneItemId = stoneItemId;
            GridSize = gridSize; FloorThickness = floorThickness; WallHeight = wallHeight;
            MaximumSlopeRatio = maximumSlopeRatio;
            WallThickness = wallThickness; RoofThickness = roofThickness; WorldHalfExtent = worldHalfExtent;
            FloorCapacity = floorCapacity; WallCapacity = wallCapacity; RoofCapacity = roofCapacity;
            FloorWoodCost = floorWoodCost; WallWoodCost = wallWoodCost;
            RoofWoodCost = roofWoodCost; RoofStoneCost = roofStoneCost;
        }

        private static void ValidatePositive(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0.0)
                throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class ConstructionPiece
    {
        public StableId Id { get; }
        public StableId StructureId { get; }
        public ConstructionPieceType Type { get; }
        public WorldPoint Position { get; }
        public double Width { get; }
        public double Height { get; }
        public double Depth { get; }
        public double RotationRadians { get; }
        public GridCell Cell { get; }
        public WallSide? Side { get; }

        public ConstructionPiece(StableId id, StableId structureId, ConstructionPieceType type,
            WorldPoint position, double width, double height, double depth, double rotationRadians,
            GridCell cell, WallSide? side = null)
        {
            if (!id.IsValid || !structureId.IsValid) throw new ArgumentException("Piece and structure identities are required.");
            if (width <= 0 || height <= 0 || depth <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (double.IsNaN(rotationRadians) || double.IsInfinity(rotationRadians))
                throw new ArgumentOutOfRangeException(nameof(rotationRadians));
            Id = id; StructureId = structureId; Type = type; Position = position;
            Width = width; Height = height; Depth = depth; RotationRadians = rotationRadians;
            Cell = cell; Side = side;
        }
    }

    public readonly struct ConstructionResult
    {
        public ConstructionOutcome Outcome { get; }
        public StableId StructureId { get; }
        public StableId PieceId { get; }
        public string Message { get; }
        public bool Succeeded => Outcome == ConstructionOutcome.Placed;

        public ConstructionResult(ConstructionOutcome outcome, StableId structureId, StableId pieceId, string message)
        {
            Outcome = outcome; StructureId = structureId; PieceId = pieceId; Message = message;
        }
    }

    internal sealed class ConstructionStructureState
    {
        public StableId Id { get; }
        public Dictionary<GridCell, ConstructionPiece> Floors { get; } = new Dictionary<GridCell, ConstructionPiece>();
        public Dictionary<WallEdge, ConstructionPiece> Walls { get; } = new Dictionary<WallEdge, ConstructionPiece>();
        public ConstructionPiece? Roof { get; set; }
        public ConstructionStructureState(StableId id) { Id = id; }
    }

    /// <summary>Owns independent player-built structures; Unity meshes and GameObjects are disposable presentation only.</summary>
    public sealed class ConstructionService
    {
        private readonly ConstructionConfig _config;
        private readonly InventoryState _inventory;
        private readonly Dictionary<StableId, ConstructionStructureState> _structures =
            new Dictionary<StableId, ConstructionStructureState>();
        private readonly Dictionary<GridCell, StableId> _floorOwners = new Dictionary<GridCell, StableId>();
        private readonly Dictionary<WallEdge, StableId> _wallOwners = new Dictionary<WallEdge, StableId>();

        public ConstructionService(ConstructionConfig config, InventoryState inventory)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public int StructureCount => _structures.Count;
        public int FloorCount => _floorOwners.Count;
        public int WallCount => _wallOwners.Count;
        public double GridSize => _config.GridSize;

        public StableId CreateStructure()
        {
            StableId id = NewStructureId();
            _structures.Add(id, new ConstructionStructureState(id));
            return id;
        }

        public bool RemoveEmptyStructure(StableId structureId)
        {
            if (!_structures.TryGetValue(structureId, out ConstructionStructureState? state)
                || state == null || state.Floors.Count != 0 || state.Walls.Count != 0 || state.Roof != null)
                return false;
            return _structures.Remove(structureId);
        }

        public GridCell SnapToGrid(double east, double north)
        {
            if (!Finite(east) || !Finite(north)) throw new ArgumentOutOfRangeException(nameof(east));
            double x = Math.Round(east / _config.GridSize, MidpointRounding.AwayFromZero);
            double z = Math.Round(north / _config.GridSize, MidpointRounding.AwayFromZero);
            if (Math.Abs(x) > int.MaxValue || Math.Abs(z) > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(east), "Grid coordinate exceeds supported range.");
            return new GridCell((int)x, (int)z);
        }

        public IReadOnlyList<ConstructionPiece> GetPieces()
        {
            var pieces = new List<ConstructionPiece>(_floorOwners.Count + _wallOwners.Count + _structures.Count);
            foreach (ConstructionStructureState state in _structures.Values)
            {
                pieces.AddRange(state.Floors.Values);
                pieces.AddRange(state.Walls.Values);
                if (state.Roof != null) pieces.Add(state.Roof);
            }
            return pieces.AsReadOnly();
        }

        public IReadOnlyList<ConstructionPiece> GetStructurePieces(StableId structureId)
        {
            if (!_structures.TryGetValue(structureId, out ConstructionStructureState? state) || state == null)
                return Array.Empty<ConstructionPiece>();
            var pieces = new List<ConstructionPiece>(state.Floors.Count + state.Walls.Count + (state.Roof == null ? 0 : 1));
            pieces.AddRange(state.Floors.Values);
            pieces.AddRange(state.Walls.Values);
            if (state.Roof != null) pieces.Add(state.Roof);
            return pieces.AsReadOnly();
        }

        public bool TryFindNearestStructure(WorldPoint position, double maximumDistance, out StableId structureId)
        {
            return TryFindNearestFloor(position, maximumDistance, out structureId, out _);
        }

        public bool TryFindNearestFloor(WorldPoint position, double maximumDistance,
            out StableId structureId, out GridCell cell)
        {
            if (!Finite(maximumDistance) || maximumDistance < 0.0) throw new ArgumentOutOfRangeException(nameof(maximumDistance));
            double nearestSquared = maximumDistance * maximumDistance;
            structureId = default(StableId);
            cell = default(GridCell);
            bool found = false;
            foreach (ConstructionStructureState state in _structures.Values)
            {
                foreach (KeyValuePair<GridCell, ConstructionPiece> pair in state.Floors)
                {
                    double distanceSquared = pair.Value.Position.HorizontalDistanceSquared(position);
                    if (distanceSquared <= nearestSquared)
                    {
                        nearestSquared = distanceSquared;
                        structureId = state.Id;
                        cell = pair.Key;
                        found = true;
                    }
                }
            }
            return found;
        }

        public ConstructionResult TryPlaceFloor(StableId structureId, WorldPoint candidate,
            double groundHeight, bool slopeValid, bool blocked)
        {
            if (!_structures.TryGetValue(structureId, out ConstructionStructureState? state) || state == null)
                return Fail(ConstructionOutcome.MissingStructure, structureId, "Construction structure does not exist.");
            GridCell cell = SnapToGrid(candidate.East, candidate.North);
            double east = cell.X * _config.GridSize;
            double north = cell.Z * _config.GridSize;
            if (!WithinWorld(east, north) || !Finite(groundHeight) || !slopeValid || blocked)
                return Fail(ConstructionOutcome.InvalidLocation, structureId, "Floor placement is invalid here.");
            if (_floorOwners.ContainsKey(cell)) return Fail(ConstructionOutcome.Occupied, structureId, "A floor already occupies this cell.");
            if (HasAdjacentForeignFloor(cell, structureId))
                return Fail(ConstructionOutcome.InvalidLocation, structureId, "Attach new floors to the existing nearby structure.");
            if (_floorOwners.Count >= _config.FloorCapacity)
                return Fail(ConstructionOutcome.CapacityReached, structureId, "Floor piece limit reached.");
            if (!_inventory.TryRemove(_config.WoodItemId, _config.FloorWoodCost))
                return Fail(ConstructionOutcome.InventoryFull, structureId, "Not enough wood for a floor.");

            var piece = new ConstructionPiece(NewPieceId(), structureId, ConstructionPieceType.Floor,
                new WorldPoint(east, groundHeight + _config.FloorThickness / 2.0, north),
                _config.GridSize, _config.FloorThickness, _config.GridSize, 0.0, cell);
            state.Floors.Add(cell, piece);
            _floorOwners.Add(cell, structureId);
            RefitRoof(state);
            return Success(structureId, piece, "Floor placed.");
        }

        public ConstructionResult TryPlaceWall(StableId structureId, GridCell cell, WallSide side, bool blocked)
        {
            if (!_structures.TryGetValue(structureId, out ConstructionStructureState? state) || state == null)
                return Fail(ConstructionOutcome.MissingStructure, structureId, "Construction structure does not exist.");
            if (!state.Floors.TryGetValue(cell, out ConstructionPiece? floor) || floor == null)
                return Fail(ConstructionOutcome.MissingFloor, structureId, "Walls must be attached to a floor.");
            var edge = new WallEdge(cell, side);
            WallEdge opposite = Opposite(edge);
            if (_wallOwners.ContainsKey(edge) || _wallOwners.ContainsKey(opposite))
                return Fail(ConstructionOutcome.Occupied, structureId, "A wall already occupies this edge.");
            if (_wallOwners.Count >= _config.WallCapacity)
                return Fail(ConstructionOutcome.CapacityReached, structureId, "Wall piece limit reached.");

            double half = _config.GridSize / 2.0;
            double east = floor.Position.East + (side == WallSide.East ? half : side == WallSide.West ? -half : 0.0);
            double north = floor.Position.North + (side == WallSide.North ? half : side == WallSide.South ? -half : 0.0);
            if (!WithinWorld(east, north) || blocked)
                return Fail(ConstructionOutcome.InvalidLocation, structureId, "Wall placement is blocked.");
            if (!_inventory.TryRemove(_config.WoodItemId, _config.WallWoodCost))
                return Fail(ConstructionOutcome.InventoryFull, structureId, "Not enough wood for a wall.");

            ConstructionPiece piece = CreateWall(structureId, floor, cell, side);
            state.Walls.Add(edge, piece);
            _wallOwners.Add(edge, structureId);
            return Success(structureId, piece, "Wall placed.");
        }

        public ConstructionResult TryPlaceRoof(StableId structureId)
        {
            if (!_structures.TryGetValue(structureId, out ConstructionStructureState? state) || state == null)
                return Fail(ConstructionOutcome.MissingStructure, structureId, "Construction structure does not exist.");
            if (state.Roof != null) return Fail(ConstructionOutcome.AlreadyPlaced, structureId, "A roof is already placed.");
            if (state.Floors.Count == 0 || !AllFloorsEnclosed(state))
                return Fail(ConstructionOutcome.IncompleteStructure, structureId, "Every floor needs four walls before roofing.");
            int roofs = 0;
            foreach (ConstructionStructureState item in _structures.Values) if (item.Roof != null) roofs++;
            if (roofs >= _config.RoofCapacity)
                return Fail(ConstructionOutcome.CapacityReached, structureId, "Roof piece limit reached.");
            if (_inventory.Count(_config.WoodItemId) < _config.RoofWoodCost
                || _inventory.Count(_config.StoneItemId) < _config.RoofStoneCost)
                return Fail(ConstructionOutcome.InventoryFull, structureId, "Not enough resources for a roof.");

            _inventory.TryRemove(_config.WoodItemId, _config.RoofWoodCost);
            _inventory.TryRemove(_config.StoneItemId, _config.RoofStoneCost);
            state.Roof = CreateRoof(state, NewPieceId());
            return Success(structureId, state.Roof, "Roof placed.");
        }

        public ConstructionResult AddStarterShelter(WorldPoint center, double groundHeight, bool blocked)
        {
            GridCell cell = SnapToGrid(center.East, center.North);
            double east = cell.X * _config.GridSize;
            double north = cell.Z * _config.GridSize;
            if (!WithinWorld(east, north) || !Finite(groundHeight) || blocked)
                return Fail(ConstructionOutcome.InvalidLocation, default(StableId), "Starter shelter location is invalid.");
            if (_floorOwners.ContainsKey(cell))
                return Fail(ConstructionOutcome.Occupied, default(StableId), "Starter shelter location is occupied.");
            if (HasAnyAdjacentFloor(cell))
                return Fail(ConstructionOutcome.InvalidLocation, default(StableId), "Starter shelter must be placed separately from existing structures.");
            foreach (WallSide side in new[] { WallSide.North, WallSide.South, WallSide.East, WallSide.West })
            {
                WallEdge edge = new WallEdge(cell, side);
                if (_wallOwners.ContainsKey(edge) || _wallOwners.ContainsKey(Opposite(edge)))
                    return Fail(ConstructionOutcome.Occupied, default(StableId), "Starter shelter wall edge is already occupied.");
            }
            int roofs = 0;
            foreach (ConstructionStructureState item in _structures.Values) if (item.Roof != null) roofs++;
            if (_floorOwners.Count + 1 > _config.FloorCapacity || _wallOwners.Count + 4 > _config.WallCapacity
                || roofs + 1 > _config.RoofCapacity)
                return Fail(ConstructionOutcome.CapacityReached, default(StableId), "Starter shelter piece limit reached.");

            StableId structureId = CreateStructure();
            ConstructionStructureState state = _structures[structureId];
            var floor = new ConstructionPiece(NewPieceId(), structureId, ConstructionPieceType.Floor,
                new WorldPoint(east, groundHeight + _config.FloorThickness / 2.0, north),
                _config.GridSize, _config.FloorThickness, _config.GridSize, 0.0, cell);
            state.Floors.Add(cell, floor);
            _floorOwners.Add(cell, structureId);
            foreach (WallSide side in new[] { WallSide.North, WallSide.South, WallSide.East, WallSide.West })
            {
                WallEdge edge = new WallEdge(cell, side);
                ConstructionPiece wall = CreateWall(structureId, floor, cell, side);
                state.Walls.Add(edge, wall);
                _wallOwners.Add(edge, structureId);
            }
            state.Roof = CreateRoof(state, NewPieceId());
            return Success(structureId, floor, "Starter shelter created.");
        }

        public bool IsInShelter(WorldPoint position)
        {
            GridCell cell = SnapToGrid(position.East, position.North);
            if (!_floorOwners.TryGetValue(cell, out StableId structureId)
                || !_structures.TryGetValue(structureId, out ConstructionStructureState? state) || state == null)
                return false;
            return state.Roof != null && state.Floors.ContainsKey(cell) && HasAllWalls(state, cell);
        }

        private bool AllFloorsEnclosed(ConstructionStructureState state)
        {
            foreach (GridCell cell in state.Floors.Keys)
                if (!HasAllWalls(state, cell)) return false;
            return true;
        }

        private bool HasAllWalls(ConstructionStructureState state, GridCell cell) =>
            HasWall(state, new WallEdge(cell, WallSide.North))
            && HasWall(state, new WallEdge(cell, WallSide.South))
            && HasWall(state, new WallEdge(cell, WallSide.East))
            && HasWall(state, new WallEdge(cell, WallSide.West));

        private static bool HasWall(ConstructionStructureState state, WallEdge edge) =>
            state.Walls.ContainsKey(edge) || state.Walls.ContainsKey(Opposite(edge));

        private ConstructionPiece CreateWall(StableId structureId, ConstructionPiece floor, GridCell cell, WallSide side)
        {
            double half = _config.GridSize / 2.0;
            double east = floor.Position.East + (side == WallSide.East ? half : side == WallSide.West ? -half : 0.0);
            double north = floor.Position.North + (side == WallSide.North ? half : side == WallSide.South ? -half : 0.0);
            double rotation = side == WallSide.East || side == WallSide.West ? Math.PI / 2.0 : 0.0;
            return new ConstructionPiece(NewPieceId(), structureId, ConstructionPieceType.Wall,
                new WorldPoint(east, floor.Position.Up + _config.FloorThickness / 2.0 + _config.WallHeight / 2.0, north),
                _config.GridSize, _config.WallHeight, _config.WallThickness, rotation, cell, side);
        }

        private ConstructionPiece CreateRoof(ConstructionStructureState state, StableId id)
        {
            double minEast = double.PositiveInfinity, maxEast = double.NegativeInfinity;
            double minNorth = double.PositiveInfinity, maxNorth = double.NegativeInfinity;
            double top = double.NegativeInfinity;
            foreach (ConstructionPiece floor in state.Floors.Values)
            {
                minEast = Math.Min(minEast, floor.Position.East - _config.GridSize / 2.0);
                maxEast = Math.Max(maxEast, floor.Position.East + _config.GridSize / 2.0);
                minNorth = Math.Min(minNorth, floor.Position.North - _config.GridSize / 2.0);
                maxNorth = Math.Max(maxNorth, floor.Position.North + _config.GridSize / 2.0);
                top = Math.Max(top, floor.Position.Up + _config.FloorThickness / 2.0 + _config.WallHeight);
            }
            return new ConstructionPiece(id, state.Id, ConstructionPieceType.Roof,
                new WorldPoint((minEast + maxEast) / 2.0, top + _config.RoofThickness / 2.0, (minNorth + maxNorth) / 2.0),
                maxEast - minEast, _config.RoofThickness, maxNorth - minNorth, 0.0, default(GridCell));
        }

        private void RefitRoof(ConstructionStructureState state)
        {
            if (state.Roof != null) state.Roof = CreateRoof(state, state.Roof.Id);
        }

        private bool HasAdjacentForeignFloor(GridCell cell, StableId structureId)
        {
            GridCell[] neighbours =
            {
                new GridCell(cell.X - 1, cell.Z), new GridCell(cell.X + 1, cell.Z),
                new GridCell(cell.X, cell.Z - 1), new GridCell(cell.X, cell.Z + 1)
            };
            foreach (GridCell neighbour in neighbours)
                if (_floorOwners.TryGetValue(neighbour, out StableId owner) && owner != structureId) return true;
            return false;
        }

        private bool HasAnyAdjacentFloor(GridCell cell)
        {
            GridCell[] neighbours =
            {
                new GridCell(cell.X - 1, cell.Z), new GridCell(cell.X + 1, cell.Z),
                new GridCell(cell.X, cell.Z - 1), new GridCell(cell.X, cell.Z + 1)
            };
            foreach (GridCell neighbour in neighbours)
                if (_floorOwners.ContainsKey(neighbour)) return true;
            return false;
        }

        private bool WithinWorld(double east, double north) =>
            Math.Abs(east) <= _config.WorldHalfExtent - _config.GridSize / 2.0
            && Math.Abs(north) <= _config.WorldHalfExtent - _config.GridSize / 2.0;

        private static WallEdge Opposite(WallEdge edge)
        {
            GridCell cell = edge.Cell;
            switch (edge.Side)
            {
                case WallSide.North: return new WallEdge(new GridCell(cell.X, cell.Z + 1), WallSide.South);
                case WallSide.South: return new WallEdge(new GridCell(cell.X, cell.Z - 1), WallSide.North);
                case WallSide.East: return new WallEdge(new GridCell(cell.X + 1, cell.Z), WallSide.West);
                default: return new WallEdge(new GridCell(cell.X - 1, cell.Z), WallSide.East);
            }
        }

        private static StableId NewStructureId() => StableId.Create("stl:structure:" + Guid.NewGuid().ToString("N"));
        private static StableId NewPieceId() => StableId.Create("stl:construction:" + Guid.NewGuid().ToString("N"));
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static ConstructionResult Fail(ConstructionOutcome outcome, StableId structureId, string message) =>
            new ConstructionResult(outcome, structureId, default(StableId), message);
        private static ConstructionResult Success(StableId structureId, ConstructionPiece piece, string message) =>
            new ConstructionResult(ConstructionOutcome.Placed, structureId, piece.Id, message);
    }
}
