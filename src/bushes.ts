import * as THREE from 'three';
import { GAME_CONFIG } from './config';
import { createDensitySampler, createHeightSampler } from './noise';

interface Bush {
  position: THREE.Vector3;
  removed: boolean;
  foliage: THREE.InstancedMesh;
  berries: THREE.InstancedMesh;
  index: number;
}
interface BushChunk { group: THREE.Group; x: number; z: number; }

export interface BerryBushTarget { kind: 'bush'; distance: number; }
export interface BerryBushes {
  group: THREE.Group;
  updateVisibility(position: THREE.Vector3): void;
  getNearest(position: THREE.Vector3): BerryBushTarget | null;
  harvestNearest(position: THREE.Vector3, addBerries: (amount: number) => boolean):
    { amount: number; inventoryFull: boolean } | null;
}

function randomFor(seed: number): () => number {
  let state = seed >>> 0;
  return () => {
    state = (state + 0x6d2b79f5) >>> 0;
    let value = state;
    value = Math.imul(value ^ (value >>> 15), value | 1);
    value ^= value + Math.imul(value ^ (value >>> 7), value | 61);
    return ((value ^ (value >>> 14)) >>> 0) / 4294967296;
  };
}

function steep(x: number, z: number, height: (x: number, z: number) => number): boolean {
  const step = 2.5;
  const dx = (height(x + step, z) - height(x - step, z)) / (step * 2);
  const dz = (height(x, z + step) - height(x, z - step)) / (step * 2);
  return Math.hypot(dx, dz) > 0.65;
}

export function createBerryBushes(): BerryBushes {
  const group = new THREE.Group();
  group.name = 'Seeded berry bushes';
  const height = createHeightSampler(GAME_CONFIG.worldSeed);
  const density = createDensitySampler(GAME_CONFIG.worldSeed);
  const foliageGeometry = new THREE.IcosahedronGeometry(0.72, 1);
  const berryGeometry = new THREE.SphereGeometry(0.12, 6, 5);
  const foliageMaterial = new THREE.MeshStandardMaterial({ color: 0x477b43, flatShading: true });
  const berryMaterial = new THREE.MeshStandardMaterial({ color: 0xb52d45, flatShading: true });
  const chunks: BushChunk[] = [];
  const bushes: Bush[] = [];
  const perSide = GAME_CONFIG.worldSize / GAME_CONFIG.chunkSize;
  const half = GAME_CONFIG.worldSize / 2;
  const dummy = new THREE.Object3D();
  const viewSquared = GAME_CONFIG.objectViewDistance ** 2;
  const rangeSquared = GAME_CONFIG.harvestRange ** 2;

  for (let cz = 0; cz < perSide; cz += 1) {
    for (let cx = 0; cx < perSide; cx += 1) {
      const originX = -half + cx * GAME_CONFIG.chunkSize;
      const originZ = -half + cz * GAME_CONFIG.chunkSize;
      const seed = (GAME_CONFIG.worldSeed ^ Math.imul(cx + 1, 0x9e3779b1)
        ^ Math.imul(cz + 1, 0x85ebca6b) ^ 0x51ed270b) >>> 0;
      const random = randomFor(seed);
      const candidates: { x: number; z: number; y: number }[] = [];
      for (let i = 0; i < 9; i += 1) {
        const x = originX + (0.1 + random() * 0.8) * GAME_CONFIG.chunkSize;
        const z = originZ + (0.1 + random() * 0.8) * GAME_CONFIG.chunkSize;
        if (x * x + z * z < GAME_CONFIG.spawnClearRadius ** 2) continue;
        if (steep(x, z, height) || random() > 0.25 + density(x, z) * 0.55) continue;
        candidates.push({ x: x - originX, z: z - originZ, y: height(x, z) });
      }
      if (!candidates.length) continue;

      const foliage = new THREE.InstancedMesh(foliageGeometry, foliageMaterial, candidates.length);
      const berries = new THREE.InstancedMesh(berryGeometry, berryMaterial, candidates.length * 3);
      foliage.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
      berries.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
      candidates.forEach((candidate, index) => {
        const scale = 0.75 + random() * 0.35;
        dummy.position.set(candidate.x, candidate.y + 0.62 * scale, candidate.z);
        dummy.scale.set(scale, scale * 0.8, scale);
        dummy.rotation.set(0, random() * Math.PI, 0);
        dummy.updateMatrix();
        foliage.setMatrixAt(index, dummy.matrix);
        for (let berry = 0; berry < 3; berry += 1) {
          const angle = berry * Math.PI * 2 / 3;
          dummy.position.set(candidate.x + Math.cos(angle) * 0.42,
            candidate.y + 0.7 * scale + (berry % 2) * 0.18,
            candidate.z + Math.sin(angle) * 0.42);
          dummy.scale.setScalar(1);
          dummy.rotation.set(0, 0, 0);
          dummy.updateMatrix();
          berries.setMatrixAt(index * 3 + berry, dummy.matrix);
        }
        bushes.push({ position: new THREE.Vector3(originX + candidate.x, candidate.y,
          originZ + candidate.z), removed: false, foliage, berries, index });
      });
      foliage.instanceMatrix.needsUpdate = true;
      berries.instanceMatrix.needsUpdate = true;
      foliage.computeBoundingSphere();
      berries.computeBoundingSphere();
      const chunk = new THREE.Group();
      chunk.position.set(originX, 0, originZ);
      chunk.add(foliage, berries);
      group.add(chunk);
      chunks.push({ group: chunk, x: originX, z: originZ });
    }
  }

  const hidden = new THREE.Object3D();
  hidden.scale.set(0, 0, 0);
  hidden.updateMatrix();
  function nearest(position: THREE.Vector3): { bush: Bush; distance: number } | null {
    let found: Bush | null = null;
    let best = rangeSquared;
    for (const bush of bushes) {
      if (bush.removed) continue;
      const distance = bush.position.distanceToSquared(position);
      if (distance < best) { found = bush; best = distance; }
    }
    return found ? { bush: found, distance: Math.sqrt(best) } : null;
  }

  return {
    group,
    updateVisibility(position): void {
      for (const chunk of chunks) {
        const x = THREE.MathUtils.clamp(position.x, chunk.x, chunk.x + GAME_CONFIG.chunkSize);
        const z = THREE.MathUtils.clamp(position.z, chunk.z, chunk.z + GAME_CONFIG.chunkSize);
        chunk.group.visible = (position.x - x) ** 2 + (position.z - z) ** 2 <= viewSquared;
      }
    },
    getNearest(position): BerryBushTarget | null {
      const result = nearest(position);
      return result ? { kind: 'bush', distance: result.distance } : null;
    },
    harvestNearest(position, addBerries) {
      const result = nearest(position);
      if (!result) return null;
      const amount = GAME_CONFIG.berriesPerBush;
      if (!addBerries(amount)) return { amount: 0, inventoryFull: true };
      const bush = result.bush;
      bush.removed = true;
      bush.foliage.setMatrixAt(bush.index, hidden.matrix);
      for (let i = 0; i < 3; i += 1) bush.berries.setMatrixAt(bush.index * 3 + i, hidden.matrix);
      bush.foliage.instanceMatrix.needsUpdate = true;
      bush.berries.instanceMatrix.needsUpdate = true;
      return { amount, inventoryFull: false };
    },
  };
}
