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
  hungerDrainPerSecond: 0.08, // Hunger takes about 21 minutes to reach zero.
  starvationHealthDrainPerSecond: 0.25, // Health lost each second while hunger is empty.
  nightColdHealthDrainPerSecond: 0.6944444, // Intended balance: drains 50 health over one 72-second night.
  berriesPerBush: 3, // Each bush gives three berries once per session.
  berryHungerRestore: 18, // Hunger restored by eating one berry.
  buildGridSize: 1, // Floor placement snaps to one-metre grid cells.
  buildPreviewDistance: 2.5, // Ghost placement distance in front of the player.
  floorPieceCapacity: 512, // Maximum floor pieces in this session's instanced mesh.
  floorThickness: 0.12, // Thickness of each placeholder floor tile.
} as const;
