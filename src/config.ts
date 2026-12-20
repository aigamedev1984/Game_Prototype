// Shared world and gameplay tuning values.
export const GAME_CONFIG = {
  worldSeed: 24681357,
  worldSize: 1000,
  chunkSize: 100,
  terrainSegments: 32,
  spawnClearRadius: 38,
  objectViewDistance: 260,
  harvestRange: 4,
  dayLengthSeconds: 240, // One complete in-game day lasts four real minutes.
} as const;
