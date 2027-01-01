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
        Placed, InvalidLocation, Occupied, MissingFloor, AlreadyPlaced,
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
            int floorWoodCost = 2, int wallWoodCost = 3, int roofWoodCost = 2, int roofStoneCost = 1)
        {
            if (!woodItemId.IsValid || !stoneItemId.IsValid) throw new ArgumentException("Construction resource IDs are required.");
            ValidatePositive(gridSize, nameof(gridSize));
            ValidatePositive(floorThickness, nameof(floorThickness));
            ValidatePositive(wallHeight, nameof(wallHeight));
            ValidatePositive(wallThickness, nameof(wallThickness));
            ValidatePositive(roofThickness, nameof(roofThickness));
            ValidatePositive(worldHalfExtent, nameof(worldHalfExtent));
            if (floorCapacity <= 0 || wallCapacity <= 0 || roofCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(floorCapacity));
            if (floorWoodCost < 0 || wallWoodCost < 0 || roofWoodCost < 0 || roofStoneCost < 0)
                throw new ArgumentOutOfRangeException(nameof(floorWoodCost));
            WoodItemId = woodItemId; StoneItemId = stoneItemId;
            GridSize = gridSize; FloorThickness = floorThickness; WallHeight = wallHeight;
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
        public ConstructionPieceType Type { get; }
        public WorldPoint Position { get; }
        public double Width { get; }
        public double Height { get; }
        public double Depth { get; }
        public double RotationRadians { get; }
        public GridCell Cell { get; }
        public WallSide? Side { get; }

        public ConstructionPiece(StableId id, ConstructionPieceType type, WorldPoint position,
            double width, double height, double depth, double rotationRadians,
            GridCell cell, WallSide? side = null)
        {
            if (!id.IsValid) throw new ArgumentException("Construction piece identity is required.", nameof(id));
            if (width <= 0 || height <= 0 || depth <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            Id = id; Type = type; Position = position; Width = width; Height = height;
            Depth = depth; RotationRadians = rotationRadians; Cell = cell; Side = side;
        }
    }

    public readonly struct ConstructionResult
    {
        public ConstructionOutcome Outcome { get; }
        public StableId PieceId { get; }
        public string Message { get; }
        public bool Succeeded => Outcome == ConstructionOutcome.Placed;

        public ConstructionResult(ConstructionOutcome outcome, StableId pieceId, string message)
        {
            Outcome = outcome; PieceId = pieceId; Message = message;
        }
    }

    /// <summary>Owns player-built state; Unity meshes and GameObjects are disposable presentation only.</summary>
    public sealed class ConstructionService
    {
        private readonly ConstructionConfig _config;
        private readonly InventoryState _inventory;
        private readonly Dictionary<GridCell, ConstructionPiece> _floors = new Dictionary<GridCell, ConstructionPiece>();
        private readonly Dictionary<WallEdge, ConstructionPiece> _walls = new Dictionary<WallEdge, ConstructionPiece>();
        private ConstructionPiece? _roof;

        public ConstructionService(ConstructionConfig config, InventoryState inventory)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public int FloorCount => _floors.Count;
        public int WallCount => _walls.Count;
        public bool HasRoof => _roof != null;
        public ConstructionPiece? Roof => _roof;

        public IReadOnlyList<ConstructionPiece> GetPieces()
        {
            var pieces = new List<ConstructionPiece>(_floors.Count + _walls.Count + (_roof == null ? 0 : 1));
            pieces.AddRange(_floors.Values);
            pieces.AddRange(_walls.Values);
            if (_roof != null) pieces.Add(_roof);
            return pieces.AsReadOnly();
        }

        public GridCell SnapToGrid(double east, double north) => new GridCell(
            (int)Math.Round(east / _config.GridSize, MidpointRounding.AwayFromZero),
            (int)Math.Round(north / _config.GridSize, MidpointRounding.AwayFromZero));

        public ConstructionResult TryPlaceFloor(WorldPoint candidate, double groundHeight, bool slopeValid, bool blocked)
        {
            GridCell cell = SnapToGrid(candidate.East, candidate.North);
            double east = cell.X * _config.GridSize;
            double north = cell.Z * _config.GridSize;
            if (!WithinWorld(east, north) || double.IsNaN(groundHeight) || double.IsInfinity(groundHeight) || !slopeValid || blocked)
                return Fail(ConstructionOutcome.InvalidLocation, "Floor placement is invalid here.");
            if (_floors.ContainsKey(cell)) return Fail(ConstructionOutcome.Occupied, "A floor already occupies this cell.");
            if (_floors.Count >= _config.FloorCapacity) return Fail(ConstructionOutcome.CapacityReached, "Floor piece limit reached.");
            if (!_inventory.TryRemove(_config.WoodItemId, _config.FloorWoodCost))
                return Fail(ConstructionOutcome.InventoryFull, "Not enough wood for a floor.");

            var piece = new ConstructionPiece(NewPieceId(), ConstructionPieceType.Floor,
                new WorldPoint(east, groundHeight + _config.FloorThickness / 2.0, north),
                _config.GridSize, _config.FloorThickness, _config.GridSize, 0.0, cell);
            _floors.Add(cell, piece);
            RefitRoof();
            return Success(piece, "Floor placed.");
        }

        public ConstructionResult TryPlaceWall(GridCell cell, WallSide side, bool blocked)
        {
            if (!_floors.TryGetValue(cell, out ConstructionPiece? floor))
                return Fail(ConstructionOutcome.MissingFloor, "Walls must be attached to a floor.");
            var edge = new WallEdge(cell, side);
            if (_walls.ContainsKey(edge)) return Fail(ConstructionOutcome.Occupied, "A wall already occupies this edge.");
            if (_walls.Count >= _config.WallCapacity) return Fail(ConstructionOutcome.CapacityReached, "Wall piece limit reached.");

            double half = _config.GridSize / 2.0;
            double east = floor.Position.East + (side == WallSide.East ? half : side == WallSide.West ? -half : 0.0);
            double north = floor.Position.North + (side == WallSide.South ? half : side == WallSide.North ? -half : 0.0);
            if (!WithinWorld(east, north) || blocked)
                return Fail(ConstructionOutcome.InvalidLocation, "Wall placement is blocked.");

            if (!_inventory.TryRemove(_config.WoodItemId, _config.WallWoodCost))
                return Fail(ConstructionOutcome.InventoryFull, "Not enough wood for a wall.");

            double rotation = side == WallSide.East || side == WallSide.West ? Math.PI / 2.0 : 0.0;
            var piece = new ConstructionPiece(NewPieceId(), ConstructionPieceType.Wall,
                new WorldPoint(east, floor.Position.Up + _config.FloorThickness / 2.0 + _config.WallHeight / 2.0, north),
                _config.GridSize, _config.WallHeight, _config.WallThickness, rotation, cell, side);
            _walls.Add(edge, piece);
            return Success(piece, "Wall placed.");
        }

        public ConstructionResult TryPlaceRoof()
        {
            if (_roof != null) return Fail(ConstructionOutcome.AlreadyPlaced, "A roof is already placed.");
            if (_floors.Count == 0 || !AllFloorsEnclosed())
                return Fail(ConstructionOutcome.IncompleteStructure, "Every floor needs four walls before roofing.");
            if (_roof == null && _config.RoofCapacity < 1)
                return Fail(ConstructionOutcome.CapacityReached, "Roof piece limit reached.");
            if (_inventory.Count(_config.WoodItemId) < _config.RoofWoodCost
                || _inventory.Count(_config.StoneItemId) < _config.RoofStoneCost)
                return Fail(ConstructionOutcome.InventoryFull, "Not enough resources for a roof.");

            _inventory.TryRemove(_config.WoodItemId, _config.RoofWoodCost);
            _inventory.TryRemove(_config.StoneItemId, _config.RoofStoneCost);
            _roof = CreateRoof(NewPieceId());
            return Success(_roof, "Roof placed.");
        }

        public ConstructionResult AddStarterShelter(WorldPoint center, double groundHeight, bool blocked)
        {
            GridCell cell = SnapToGrid(center.East, center.North);
            if (!WithinWorld(cell.X * _config.GridSize, cell.Z * _config.GridSize)
                || double.IsNaN(groundHeight) || double.IsInfinity(groundHeight) || blocked)
                return Fail(ConstructionOutcome.InvalidLocation, "Starter shelter location is invalid.");
            if (_floors.ContainsKey(cell)) return Fail(ConstructionOutcome.Occupied, "Starter shelter location is occupied.");
            if (_floors.Count + 1 > _config.FloorCapacity || _walls.Count + 4 > _config.WallCapacity
                || _config.RoofCapacity < 1)
                return Fail(ConstructionOutcome.CapacityReached, "Starter shelter piece limit reached.");

            var floor = new ConstructionPiece(NewPieceId(), ConstructionPieceType.Floor,
                new WorldPoint(cell.X * _config.GridSize, groundHeight + _config.FloorThickness / 2.0,
                    cell.Z * _config.GridSize), _config.GridSize, _config.FloorThickness,
                _config.GridSize, 0.0, cell);
            _floors.Add(cell, floor);
            foreach (WallSide side in new[] { WallSide.North, WallSide.South, WallSide.East, WallSide.West })
                _walls.Add(new WallEdge(cell, side), CreateWall(floor, cell, side));
            _roof = CreateRoof(NewPieceId());
            return Success(floor, "Starter shelter created.");
        }

        public bool IsInShelter(WorldPoint position)
        {
            if (_roof == null) return false;
            GridCell cell = SnapToGrid(position.East, position.North);
            return _floors.ContainsKey(cell) && HasAllWalls(cell);
        }

        private bool AllFloorsEnclosed()
        {
            foreach (GridCell cell in _floors.Keys)
                if (!HasAllWalls(cell)) return false;
            return true;
        }

        private bool HasAllWalls(GridCell cell) =>
            _walls.ContainsKey(new WallEdge(cell, WallSide.North))
            && _walls.ContainsKey(new WallEdge(cell, WallSide.South))
            && _walls.ContainsKey(new WallEdge(cell, WallSide.East))
            && _walls.ContainsKey(new WallEdge(cell, WallSide.West));

        private ConstructionPiece CreateWall(ConstructionPiece floor, GridCell cell, WallSide side)
        {
            double half = _config.GridSize / 2.0;
            double east = floor.Position.East + (side == WallSide.East ? half : side == WallSide.West ? -half : 0.0);
            double north = floor.Position.North + (side == WallSide.South ? half : side == WallSide.North ? -half : 0.0);
            double rotation = side == WallSide.East || side == WallSide.West ? Math.PI / 2.0 : 0.0;
            return new ConstructionPiece(NewPieceId(), ConstructionPieceType.Wall,
                new WorldPoint(east, floor.Position.Up + _config.FloorThickness / 2.0 + _config.WallHeight / 2.0, north),
                _config.GridSize, _config.WallHeight, _config.WallThickness, rotation, cell, side);
        }

        private ConstructionPiece CreateRoof(StableId id)
        {
            double minEast = double.PositiveInfinity, maxEast = double.NegativeInfinity;
            double minNorth = double.PositiveInfinity, maxNorth = double.NegativeInfinity;
            double top = double.NegativeInfinity;
            foreach (ConstructionPiece floor in _floors.Values)
            {
                minEast = Math.Min(minEast, floor.Position.East - _config.GridSize / 2.0);
                maxEast = Math.Max(maxEast, floor.Position.East + _config.GridSize / 2.0);
                minNorth = Math.Min(minNorth, floor.Position.North - _config.GridSize / 2.0);
                maxNorth = Math.Max(maxNorth, floor.Position.North + _config.GridSize / 2.0);
                top = Math.Max(top, floor.Position.Up + _config.FloorThickness / 2.0 + _config.WallHeight);
            }
            return new ConstructionPiece(id, ConstructionPieceType.Roof,
                new WorldPoint((minEast + maxEast) / 2.0, top + _config.RoofThickness / 2.0, (minNorth + maxNorth) / 2.0),
                maxEast - minEast, _config.RoofThickness, maxNorth - minNorth, 0.0, default(GridCell));
        }

        private void RefitRoof()
        {
            if (_roof != null) _roof = CreateRoof(_roof.Id);
        }

        private bool WithinWorld(double east, double north) =>
            Math.Abs(east) <= _config.WorldHalfExtent - _config.GridSize / 2.0
            && Math.Abs(north) <= _config.WorldHalfExtent - _config.GridSize / 2.0;

        private static StableId NewPieceId() => StableId.Create("stl:construction:" + Guid.NewGuid().ToString("N"));
        private static ConstructionResult Fail(ConstructionOutcome outcome, string message) =>
            new ConstructionResult(outcome, default(StableId), message);
        private static ConstructionResult Success(ConstructionPiece piece, string message) =>
            new ConstructionResult(ConstructionOutcome.Placed, piece.Id, message);
    }
}
