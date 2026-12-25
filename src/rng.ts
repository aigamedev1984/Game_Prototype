export type RandomStreamName = 'terrain' | 'objects' | 'bushes' | 'enemySpawn' | 'drops';

const STREAM_SALTS: Record<RandomStreamName, number> = {
  terrain: 0x3c6ef372,
  objects: 0,
  bushes: 0x51ed270b,
  enemySpawn: 0x6a09e667,
  drops: 0xbb67ae85,
};

export type RandomSource = () => number;

export interface NamedRandomStreams {
  terrain: RandomSource;
  objects(chunkX: number, chunkZ: number): RandomSource;
  bushes(chunkX: number, chunkZ: number): RandomSource;
  enemySpawn(dayNumber: number, timeSlice: number): RandomSource;
  drops(spawnId: number, dropIndex?: number): RandomSource;
}

function mulberry32(seed: number): RandomSource {
  let state = seed >>> 0;
  return (): number => {
    state = (state + 0x6d2b79f5) >>> 0;
    let value = state;
    value = Math.imul(value ^ (value >>> 15), value | 1);
    value ^= value + Math.imul(value ^ (value >>> 7), value | 61);
    return ((value ^ (value >>> 14)) >>> 0) / 4294967296;
  };
}

export function createNamedRandomStream(
  worldSeed: number, name: RandomStreamName, scopeX = 0, scopeZ = 0,
): RandomSource {
  const seed = (worldSeed ^ Math.imul(scopeX + 1, 0x9e3779b1)
    ^ Math.imul(scopeZ + 1, 0x85ebca6b) ^ STREAM_SALTS[name]) >>> 0;
  return mulberry32(seed);
}

export function createRandomStreams(worldSeed: number): NamedRandomStreams {
  return {
    terrain: createNamedRandomStream(worldSeed, 'terrain'),
    objects: (x, z) => createNamedRandomStream(worldSeed, 'objects', x, z),
    bushes: (x, z) => createNamedRandomStream(worldSeed, 'bushes', x, z),
    enemySpawn: (day, slice) => createNamedRandomStream(worldSeed, 'enemySpawn', day, slice),
    drops: (spawnId, dropIndex = 0) =>
      createNamedRandomStream(worldSeed, 'drops', spawnId, dropIndex),
  };
}
