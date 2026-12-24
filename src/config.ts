// Shared world and gameplay tuning values.
const BUILD_GRID_SIZE = 4;

export const GAME_CONFIG = {
  worldSeed: 24681357, worldSize: 1000, chunkSize: 100, terrainSegments: 32,
  spawnClearRadius: 38, objectViewDistance: 260, harvestRange: 4,
  dayLengthSeconds: 240, hungerDrainPerSecond: 0.08,
  starvationHealthDrainPerSecond: 0.25, nightColdHealthDrainPerSecond: 0.6944444,
  restTimeMultiplier: 8, restHealthRestorePerSecond: 0.35,
  berriesPerBush: 3, berryHungerRestore: 18,
  buildGridSize: BUILD_GRID_SIZE, // Square floor footprint.
  buildPreviewDistance: 2.5,
  floorPieceCapacity: 512, floorThickness: 0.12,
  wallHeight: 6, wallWidth: BUILD_GRID_SIZE, wallThickness: 0.12,
  roofThickness: 0.12, floorSlopeLimit: 0.18,
  buildObstacleRadius: 0.65, treeBuildRadius: 1.4, rockBuildRadius: 0.9,
  wallPieceCapacity: 2048, roofPieceCapacity: 512,
  floorCostWood: 2, wallCostWood: 3, roofCostWood: 2, roofCostStone: 1,
} as const;
