// Deterministic value noise. The same seed and coordinates always produce the same result.
function hash2D(x: number, z: number, seed: number): number {
  let value = Math.imul(x, 374761393) + Math.imul(z, 668265263) + Math.imul(seed, 1442695041);
  value = Math.imul(value ^ (value >>> 13), 1274126177);
  return ((value ^ (value >>> 16)) >>> 0) / 4294967295;
}

function smooth(value: number): number {
  return value * value * (3 - 2 * value);
}

function lerp(a: number, b: number, amount: number): number {
  return a + (b - a) * amount;
}

function valueNoise(x: number, z: number, seed: number): number {
  const x0 = Math.floor(x);
  const z0 = Math.floor(z);
  const tx = smooth(x - x0);
  const tz = smooth(z - z0);
  const a = lerp(hash2D(x0, z0, seed), hash2D(x0 + 1, z0, seed), tx);
  const b = lerp(hash2D(x0, z0 + 1, seed), hash2D(x0 + 1, z0 + 1, seed), tx);
  return lerp(a, b, tz) * 2 - 1;
}

export function createHeightSampler(seed: number): (x: number, z: number) => number {
  return (x: number, z: number): number => {
    const broad = valueNoise(x * 0.0022, z * 0.0022, seed) * 22;
    const hills = valueNoise(x * 0.006, z * 0.006, seed + 11) * 8;
    const detail = valueNoise(x * 0.018, z * 0.018, seed + 29) * 2.2;
    return 12 + broad + hills + detail;
  };
}

export function createDensitySampler(seed: number): (x: number, z: number) => number {
  return (x: number, z: number): number => {
    const broadPatches = (valueNoise(x * 0.0032, z * 0.0032, seed + 701) + 1) * 0.5;
    const smallerPatches = (valueNoise(x * 0.009, z * 0.009, seed + 809) + 1) * 0.5;
    return broadPatches * 0.72 + smallerPatches * 0.28;
  };
}
