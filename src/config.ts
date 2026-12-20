// Shared world settings for deterministic terrain and object placement.
export const GAME_CONFIG = {
  worldSeed: 24681357,
  worldSize: 1000,
  chunkSize: 100,
  terrainSegments: 32,
  spawnClearRadius: 38,
  objectViewDistance: 260,
  harvestRange: 4,
} as const;
