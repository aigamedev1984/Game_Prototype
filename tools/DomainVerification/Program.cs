using STL.Core;
using STL.Gameplay.Inventory;
using STL.Gameplay.Harvesting;
using STL.Gameplay.Construction;
using STL.Gameplay.Player;
using STL.Gameplay.Survival;
using STL.Gameplay.TimeWeather;
using STL.Gameplay.Interaction;
using STL.Persistence;
using STL.World.Procedural;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var first = new DeterministicRandom(24681357UL, 17UL);
var second = new DeterministicRandom(24681357UL, 17UL);
for (int i = 0; i < 1000; i++)
    Check(first.NextUInt() == second.NextUInt(), "PCG streams must be reproducible.");
var fullRange = new DeterministicRandom(9UL);
int wideRangeValue = fullRange.Range(int.MinValue, int.MaxValue);
Check(wideRangeValue >= int.MinValue && wideRangeValue < int.MaxValue, "Wide random range overflowed.");

var forward = PlayerMovementRules.CalculateDirection(0, 1, 0);
Check(Math.Abs(forward.East) < 0.000001 && Math.Abs(forward.North + 1) < 0.000001, "Camera-relative forward movement changed.");
var right = PlayerMovementRules.CalculateDirection(1, 0, 0);
Check(Math.Abs(right.East - 1) < 0.000001 && Math.Abs(right.North) < 0.000001, "Camera-relative right movement changed.");
var rotatedForward = PlayerMovementRules.CalculateDirection(0, 1, Math.PI / 2);
Check(Math.Abs(rotatedForward.East + 1) < 0.000001 && Math.Abs(rotatedForward.North) < 0.000001, "Camera yaw rotation is incorrect.");
var diagonal = PlayerMovementRules.CalculateDirection(1, 1, 0);
Check(Math.Abs(diagonal.East * diagonal.East + diagonal.North * diagonal.North - 1) < 0.000001, "Diagonal movement must be normalized.");

var idWood = StableId.Create("stl:item:wood");
var inventory = new InventoryState(2);
Check(inventory.TryAdd(idWood, 25, 20), "Inventory should split a valid stack across slots.");
Check(inventory.Count(idWood) == 25 && inventory.UsedSlots == 2, "Inventory quantities/slots are incorrect.");
Check(!inventory.TryAdd(idWood, 16, 20), "Inventory must reject an overflowing transfer atomically.");
Check(inventory.Count(idWood) == 25, "Rejected inventory transfer must not mutate state.");
Check(inventory.TryRemove(idWood, 5) && inventory.Count(idWood) == 20, "Inventory removal failed.");

var nodeDefinition = new ResourceNodeDefinition(
    StableId.Create("stl:resource:tree"), idWood, hitsToHarvest: 3, yieldQuantity: 3, maximumStackSize: 20);
var harvesting = new HarvestingService();
var nodeId = StableId.Create("stl:node:test-tree");
var node = harvesting.RegisterNode(nodeId, nodeDefinition);
Check(ReferenceEquals(node, harvesting.RegisterNode(nodeId, nodeDefinition)),
    "Re-registering a streamed node must preserve its existing state.");
Check(harvesting.RegisteredNodeCount == 1, "Harvesting service registered duplicate node state.");
var fullInventory = new InventoryState(2);
Check(fullInventory.TryAdd(idWood, 40, 20), "Harvest test setup failed to fill inventory.");
Check(harvesting.ApplyHit(nodeId, fullInventory).Outcome == HarvestOutcome.Damaged, "First resource hit should damage node.");
Check(harvesting.ApplyHit(nodeId, fullInventory).Outcome == HarvestOutcome.Damaged, "Second resource hit should damage node.");
Check(harvesting.ApplyHit(nodeId, fullInventory).Outcome == HarvestOutcome.InventoryFull, "Final hit must be preserved when inventory is full.");
Check(node.HitsRemaining == 1 && !node.IsDepleted, "Full inventory must not deplete the resource node.");
Check(fullInventory.TryRemove(idWood, 40), "Could not clear inventory for harvest test.");
var harvested = harvesting.ApplyHit(nodeId, fullInventory);
Check(harvested.Outcome == HarvestOutcome.Harvested && fullInventory.Count(idWood) == 3,
    "Final harvest should atomically add the configured yield.");
Check(harvesting.ApplyHit(nodeId, fullInventory).Outcome == HarvestOutcome.Unavailable,
    "Depleted resource node must not be harvestable again.");

var constructionInventory = new InventoryState(20);
var woodId = StableId.Create("stl:item:wood");
var stoneId = StableId.Create("stl:item:stone");
Check(constructionInventory.TryAdd(woodId, 100, 20), "Construction test wood setup failed.");
Check(constructionInventory.TryAdd(stoneId, 10, 20), "Construction test stone setup failed.");
var construction = new ConstructionService(new ConstructionConfig(woodId, stoneId), constructionInventory);
var structureA = construction.CreateStructure();
var floorA = construction.TryPlaceFloor(structureA, new WorldPoint(1.0, 1.0, 0), 0, true, false);
Check(floorA.Succeeded, "Initial floor placement failed.");
var floorPiece = construction.GetStructurePieces(structureA)[0];
Check(Math.Abs(floorPiece.Width - 4.0) < 0.000001 && Math.Abs(floorPiece.Depth - 4.0) < 0.000001,
    "Floor tiles must be square 4m x 4m.");
Check(Math.Abs(floorPiece.Position.Up - 0.06) < 0.000001 && Math.Abs(floorPiece.Position.North) < 0.000001,
    "Floor elevation must use the Up axis, not North.");
Check(construction.TryPlaceFloor(structureA, new WorldPoint(0, 0, 0), 0, true, false).Outcome == ConstructionOutcome.Occupied,
    "Construction must reject overlapping floors.");
int woodBeforeInvalidPlacement = constructionInventory.Count(woodId);
Check(construction.TryPlaceFloor(structureA, new WorldPoint(0, 8, 0), 0, false, false).Outcome == ConstructionOutcome.InvalidLocation,
    "Construction must reject excessive terrain slope.");
Check(construction.TryPlaceWall(structureA, new GridCell(0, 0), WallSide.North, true).Outcome == ConstructionOutcome.InvalidLocation,
    "Construction must reject obstructed wall placement.");
Check(construction.TryPlaceRoof(structureA).Outcome == ConstructionOutcome.IncompleteStructure,
    "Roof must not be placeable before all floor edges are enclosed.");
Check(constructionInventory.Count(woodId) == woodBeforeInvalidPlacement,
    "Rejected construction placements must not consume resources.");
foreach (WallSide side in new[] { WallSide.North, WallSide.South, WallSide.East, WallSide.West })
    Check(construction.TryPlaceWall(structureA, new GridCell(0, 0), side, false).Succeeded, "Starter wall placement failed.");
var firstWallPieces = construction.GetStructurePieces(structureA);
bool sawNorthWall = false, sawSouthWall = false, sawEastWall = false, sawWestWall = false;
for (int i = 0; i < firstWallPieces.Count; i++)
{
    ConstructionPiece piece = firstWallPieces[i];
    if (piece.Type != ConstructionPieceType.Wall || !piece.Side.HasValue) continue;
    if (piece.Side.Value == WallSide.North) { sawNorthWall = true; Check(Math.Abs(piece.Position.North - 2.0) < 0.000001, "North wall must face positive north."); }
    if (piece.Side.Value == WallSide.South) { sawSouthWall = true; Check(Math.Abs(piece.Position.North + 2.0) < 0.000001, "South wall must face negative north."); }
    if (piece.Side.Value == WallSide.East) { sawEastWall = true; Check(Math.Abs(piece.Position.East - 2.0) < 0.000001, "East wall must face positive east."); }
    if (piece.Side.Value == WallSide.West) { sawWestWall = true; Check(Math.Abs(piece.Position.East + 2.0) < 0.000001, "West wall must face negative east."); }
}
Check(sawNorthWall && sawSouthWall && sawEastWall && sawWestWall, "All four starter wall directions must exist.");
Check(construction.TryPlaceRoof(structureA).Succeeded, "Complete structure should accept a roof.");
Check(construction.IsInShelter(new WorldPoint(0, 0, 0)), "Roofed, enclosed floor should provide shelter.");
var secondFloor = construction.TryPlaceFloor(structureA, new WorldPoint(4, 0, 0), 0, true, false);
Check(secondFloor.Succeeded, "Adjacent floor should extend the same structure.");
var roofAfterExpansion = construction.GetStructurePieces(structureA);
ConstructionPiece roofPiece = null!;
for (int i = 0; i < roofAfterExpansion.Count; i++)
    if (roofAfterExpansion[i].Type == ConstructionPieceType.Roof) roofPiece = roofAfterExpansion[i];
Check(roofPiece != null && Math.Abs(roofPiece.Width - 8.0) < 0.000001,
    "Roof must dynamically expand to fit all floor tiles.");
Check(Math.Abs(roofPiece!.Position.Up - 6.18) < 0.000001 && Math.Abs(roofPiece.Position.North) < 0.000001,
    "Roof elevation must use the Up axis, not North.");
Check(!construction.IsInShelter(new WorldPoint(4, 0, 0)), "Unwalled extension must not count as sheltered.");
foreach (WallSide side in new[] { WallSide.North, WallSide.South, WallSide.East })
    Check(construction.TryPlaceWall(structureA, new GridCell(1, 0), side, false).Succeeded,
        "Second floor perimeter wall placement failed.");
Check(construction.IsInShelter(new WorldPoint(4, 0, 0)), "Enclosed extension should become sheltered.");
var structureB = construction.CreateStructure();
Check(structureB != structureA, "Separate buildings require independent structure identities.");
Check(construction.TryPlaceFloor(structureB, new WorldPoint(20, 0, 0), 0, true, false).Succeeded,
    "Second independent structure floor failed.");
var inventoryBeforeStarter = constructionInventory.Count(woodId) + constructionInventory.Count(stoneId);
var starter = construction.AddStarterShelter(new WorldPoint(40, 0, 0), 0, false);
Check(starter.Succeeded && construction.IsInShelter(new WorldPoint(40, 0, 0)),
    "Pre-made starter shelter should be complete and sheltered.");
Check(constructionInventory.Count(woodId) + constructionInventory.Count(stoneId) == inventoryBeforeStarter,
    "Starter shelter should not consume player resources.");

var clock = new WorldClock(240.0);
var atStart = clock.Advance(0.0);
var atNight = clock.Advance(168.0);
Check(atStart.DayNumber == 1 && atStart.Phase == TimeOfDayPhase.Dawn, "Clock start state is incorrect.");
Check(atNight.Phase == TimeOfDayPhase.Night, "Clock night transition is incorrect.");
var nextDay = clock.Advance(72.0);
Check(nextDay.DayNumber == 2 && nextDay.Phase == TimeOfDayPhase.Dawn, "Clock day rollover is incorrect.");

var vitals = new SurvivalVitals();
var rules = new SurvivalRules(new SurvivalRates(0.08, 0.25, 0.6944444, 0.35));
var step = rules.Step(vitals, 10.0, exposedToNight: true, resting: false);
Check(Math.Abs(step.HungerLost - 0.8) < 0.000001, "Hunger drain differs from the legacy prototype.");
Check(Math.Abs(step.HealthLost - 6.944444) < 0.00001, "Night exposure damage differs from the legacy prototype.");
var healing = rules.Step(vitals, 10.0, exposedToNight: false, resting: true);
Check(healing.HealthRestored > 0.0, "Resting should restore health.");

var roadId = StableId.Create("stl:road:fixture-1");
var buildingId = StableId.Create("stl:building:fixture-1");
var frameId = StableId.Create("stl:frame:local-test");
var road = new CityRoadDefinition(roadId, "residential", new[] {
    new WorldPoint(0, 0, 0), new WorldPoint(100, 0, 0)
});
var building = new CityBuildingDefinition(buildingId, "residential_lowrise", new[] {
    new WorldPoint(10, 10, 0), new WorldPoint(20, 10, 0), new WorldPoint(20, 20, 0), new WorldPoint(10, 20, 0)
}, BuildingHeightBasis.Estimated, 8.5);
var blueprint = new CityWorldBlueprint("offline-fixture", frameId, 123UL, new[] { road }, new[] { building });
Check(blueprint.Roads.Count == 1 && blueprint.Buildings.Count == 1, "Local city blueprint did not retain its features.");
var mutableRoadPoints = new[] { new WorldPoint(1, 2, 0), new WorldPoint(3, 4, 0) };
var immutableRoad = new CityRoadDefinition(StableId.Create("stl:road:immutable"), "local", mutableRoadPoints);
mutableRoadPoints[0] = new WorldPoint(999, 999, 999);
Check(immutableRoad.Centreline[0].East == 1, "Road geometry must be defensively copied.");
var mutableRoads = new[] { road };
var immutableBlueprint = new CityWorldBlueprint("immutable-fixture", frameId, 124UL, mutableRoads, new[] { building });
mutableRoads[0] = null!;
Check(immutableBlueprint.Roads[0] != null, "Blueprint collections must be defensively copied.");
int variantA = ProceduralVariation.SelectVariant(123UL, buildingId, "appearance-1", 7);
int variantB = ProceduralVariation.SelectVariant(123UL, buildingId, "appearance-1", 7);
Check(variantA == variantB && variantA >= 0 && variantA < 7, "Appearance variation must be deterministic and bounded.");

var targetId = StableId.Create("stl:interaction:target-1");
var actionId = StableId.Create("stl:interaction:harvest");
var actorId = StableId.Create("game:player:local");
var targetResolver = new TestInteractionTargetResolver(
    new InteractionTargetSnapshot(targetId, new WorldPoint(3, 4, 0), true));
var interactions = new InteractionService(targetResolver);
interactions.RegisterHandler(new TestInteractionHandler(actionId));
var interactionRequest = new InteractionRequest(actorId, targetId, actionId,
    new WorldPoint(0, 0, 0), 5.0, hasLineOfSight: true);
Check(interactions.Execute(interactionRequest).Outcome == InteractionOutcome.Succeeded,
    "Valid visible in-range interaction should dispatch successfully.");
Check(interactions.Execute(new InteractionRequest(actorId, targetId, actionId,
    new WorldPoint(0, 0, 0), 4.9, hasLineOfSight: true)).Outcome == InteractionOutcome.OutOfRange,
    "Interaction service must enforce range.");
Check(interactions.Execute(new InteractionRequest(actorId, targetId, actionId,
    new WorldPoint(0, 0, 0), 5.0, hasLineOfSight: false)).Outcome == InteractionOutcome.Occluded,
    "Interaction service must enforce line of sight.");
Check(interactions.Execute(new InteractionRequest(actorId, targetId, StableId.Create("stl:interaction:unknown"),
    new WorldPoint(0, 0, 0), 5.0, hasLineOfSight: true)).Outcome == InteractionOutcome.UnsupportedAction,
    "Unknown interaction actions must fail explicitly.");

var moduleId = StableId.Create("stl:save-module:inventory");
var payload = new byte[] { 1, 2, 3 };
var moduleSnapshot = new SaveModuleSnapshot(moduleId, 1, payload);
payload[0] = 9;
Check(moduleSnapshot.CopyPayload()[0] == 1, "Save module snapshot must defensively copy input payloads.");
var payloadCopy = moduleSnapshot.CopyPayload();
payloadCopy[0] = 8;
Check(moduleSnapshot.CopyPayload()[0] == 1, "Save module snapshot must not expose mutable internal payloads.");
var saveSnapshot = new SaveGameSnapshot(StableId.Create("game:save:slot-1"), 123UL,
    "sha256:offline-city-fixture", DateTimeOffset.UtcNow, new[] { moduleSnapshot });
Check(saveSnapshot.Modules.Count == 1 && saveSnapshot.CreatedUtc.Offset == TimeSpan.Zero,
    "Save envelope must preserve module snapshots and normalize UTC timestamps.");
bool duplicateSaveModuleRejected = false;
try
{
    _ = new SaveGameSnapshot(StableId.Create("game:save:duplicate"), 123UL,
        "sha256:offline-city-fixture", DateTimeOffset.UtcNow, new[] { moduleSnapshot, moduleSnapshot });
}
catch (ArgumentException) { duplicateSaveModuleRejected = true; }
Check(duplicateSaveModuleRejected, "Save envelope must reject duplicate module identities.");

Console.WriteLine("PASS: deterministic RNG, player movement, inventory, harvesting, interaction validation, versioned save contracts, world clock, survival rules, immutable local city blueprint, and stable procedural variation.");

sealed class TestInteractionTargetResolver : IInteractionTargetResolver
{
    private readonly InteractionTargetSnapshot _target;
    public TestInteractionTargetResolver(InteractionTargetSnapshot target) { _target = target; }
    public bool TryResolve(StableId targetId, out InteractionTargetSnapshot target)
    {
        target = _target;
        return _target.Id == targetId;
    }
}

sealed class TestInteractionHandler : IInteractionHandler
{
    public StableId ActionId { get; }
    public TestInteractionHandler(StableId actionId) { ActionId = actionId; }
    public InteractionResult Execute(in InteractionContext context) =>
        new InteractionResult(InteractionOutcome.Succeeded, "Accepted.");
}

