import * as THREE from 'three';
import { GAME_CONFIG } from './config';
import { createDensitySampler, createHeightSampler } from './noise';

type HarvestableKind = 'tree' | 'rock';
type HarvestResource = 'wood' | 'stone';

interface InstanceHandle {
  mesh: THREE.InstancedMesh;
  index: number;
}

interface HarvestableObject {
  kind: HarvestableKind;
  position: THREE.Vector3;
  hitsRemaining: number;
  removed: boolean;
  instances: InstanceHandle[];
}

interface TreeInstance {
  x: number;
  z: number;
  y: number;
  height: number;
  scale: number;
  rotation: number;
  variant: number;
  harvestable: HarvestableObject;
}

interface RockInstance {
  x: number;
  z: number;
  y: number;
  scale: number;
  rotationX: number;
  rotationY: number;
  rotationZ: number;
  harvestable: HarvestableObject;
}

interface ObjectChunk {
  group: THREE.Group;
  minX: number;
  minZ: number;
}

export interface HarvestableTarget {
  kind: HarvestableKind;
  distance: number;
  hitsRemaining: number;
}

export interface HarvestResult extends HarvestableTarget {
  removed: boolean;
  resource: HarvestResource;
  inventoryFull: boolean;
}

export interface WorldObjects {
  group: THREE.Group;
  updateVisibility(position: THREE.Vector3): void;
  getNearestHarvestable(position: THREE.Vector3): HarvestableTarget | null;
  harvestNearest(
    position: THREE.Vector3,
    addResource: (resource: HarvestResource) => boolean,
  ): HarvestResult | null;
  isBuildBlocked(x: number, z: number, radius: number): boolean;
}

function createSeededRandom(seed: number): () => number {
  let state = seed >>> 0;
  return (): number => {
    state = (state + 0x6d2b79f5) >>> 0;
    let value = state;
    value = Math.imul(value ^ (value >>> 15), value | 1);
    value ^= value + Math.imul(value ^ (value >>> 7), value | 61);
    return ((value ^ (value >>> 14)) >>> 0) / 4294967296;
  };
}

function chunkSeed(seed: number, x: number, z: number): number {
  return (seed ^ Math.imul(x + 1, 0x9e3779b1) ^ Math.imul(z + 1, 0x85ebca6b)) >>> 0;
}

function isSteep(
  x: number,
  z: number,
  sampleHeight: (x: number, z: number) => number,
): boolean {
  const sampleOffset = 2.5;
  const slopeX = (sampleHeight(x + sampleOffset, z) - sampleHeight(x - sampleOffset, z)) / (sampleOffset * 2);
  const slopeZ = (sampleHeight(x, z + sampleOffset) - sampleHeight(x, z - sampleOffset)) / (sampleOffset * 2);
  return Math.hypot(slopeX, slopeZ) > 0.65;
}

function setInstance(
  mesh: THREE.InstancedMesh,
  index: number,
  dummy: THREE.Object3D,
  position: THREE.Vector3,
  scale: THREE.Vector3,
  rotation: THREE.Euler,
): void {
  dummy.position.copy(position);
  dummy.scale.copy(scale);
  dummy.rotation.copy(rotation);
  dummy.updateMatrix();
  mesh.setMatrixAt(index, dummy.matrix);
}

function createHarvestable(
  kind: HarvestableKind,
  x: number,
  y: number,
  z: number,
): HarvestableObject {
  return {
    kind,
    position: new THREE.Vector3(x, y, z),
    hitsRemaining: 3,
    removed: false,
    instances: [],
  };
}

function createChunkObjects(
  chunkX: number,
  chunkZ: number,
  originX: number,
  originZ: number,
  sampleHeight: (x: number, z: number) => number,
  sampleDensity: (x: number, z: number) => number,
  trunkGeometry: THREE.BufferGeometry,
  canopyGeometries: THREE.BufferGeometry[],
  rockGeometry: THREE.BufferGeometry,
  trunkMaterial: THREE.Material,
  canopyMaterials: THREE.Material[],
  rockMaterial: THREE.Material,
  harvestables: HarvestableObject[],
): THREE.Group {
  const random = createSeededRandom(chunkSeed(GAME_CONFIG.worldSeed, chunkX, chunkZ));
  const trees: TreeInstance[][] = [[], [], []];
  const rocks: RockInstance[] = [];
  const cellsPerSide = 4;
  const cellSize = GAME_CONFIG.chunkSize / cellsPerSide;
  const spawnRadiusSquared = GAME_CONFIG.spawnClearRadius ** 2;

  for (let cellZ = 0; cellZ < cellsPerSide; cellZ += 1) {
    for (let cellX = 0; cellX < cellsPerSide; cellX += 1) {
      const x = originX + (cellX + 0.15 + random() * 0.7) * cellSize;
      const z = originZ + (cellZ + 0.15 + random() * 0.7) * cellSize;
      if (x * x + z * z < spawnRadiusSquared || isSteep(x, z, sampleHeight)) continue;

      const y = sampleHeight(x, z);
      const density = sampleDensity(x, z);
      const treeChance = 0.12 + density * 0.48;

      if (random() < treeChance) {
        const variant = Math.min(2, Math.floor(random() * 3));
        const harvestable = createHarvestable('tree', x, y, z);
        harvestables.push(harvestable);
        trees[variant].push({
          x: x - originX,
          z: z - originZ,
          y,
          height: 5 + random() * 2.8,
          scale: 0.85 + random() * 0.3,
          rotation: random() * Math.PI * 2,
          variant,
          harvestable,
        });
      } else if (random() < 0.18) {
        const harvestable = createHarvestable('rock', x, y, z);
        harvestables.push(harvestable);
        rocks.push({
          x: x - originX,
          z: z - originZ,
          y,
          scale: 0.45 + random() * 0.7,
          rotationX: random() * 0.35,
          rotationY: random() * Math.PI * 2,
          rotationZ: random() * 0.35,
          harvestable,
        });
      }
    }
  }

  const group = new THREE.Group();
  const dummy = new THREE.Object3D();
  const allTrees = trees.flat();

  if (allTrees.length > 0) {
    const trunks = new THREE.InstancedMesh(trunkGeometry, trunkMaterial, allTrees.length);
    trunks.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    allTrees.forEach((tree, index) => {
      const trunkHeight = tree.height * 0.72;
      setInstance(
        trunks,
        index,
        dummy,
        new THREE.Vector3(tree.x, tree.y + trunkHeight * 0.5, tree.z),
        new THREE.Vector3(tree.scale, trunkHeight, tree.scale),
        new THREE.Euler(0, tree.rotation, 0),
      );
      tree.harvestable.instances.push({ mesh: trunks, index });
    });
    trunks.instanceMatrix.needsUpdate = true;
    trunks.computeBoundingSphere();
    group.add(trunks);
  }

  trees.forEach((variantTrees, variant) => {
    if (variantTrees.length === 0) return;
    const canopy = new THREE.InstancedMesh(
      canopyGeometries[variant],
      canopyMaterials[variant],
      variantTrees.length,
    );
    canopy.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    variantTrees.forEach((tree, index) => {
      const radius = tree.height * (variant === 1 ? 0.25 : 0.2) * tree.scale;
      const canopyHeight = tree.height * (variant === 2 ? 0.34 : 0.62) * tree.scale;
      setInstance(
        canopy,
        index,
        dummy,
        new THREE.Vector3(tree.x, tree.y + tree.height * 0.76, tree.z),
        new THREE.Vector3(radius * (variant === 1 ? 1.25 : 1), canopyHeight, radius),
        new THREE.Euler(0, tree.rotation, 0),
      );
      tree.harvestable.instances.push({ mesh: canopy, index });
    });
    canopy.instanceMatrix.needsUpdate = true;
    canopy.computeBoundingSphere();
    group.add(canopy);
  });

  if (rocks.length > 0) {
    const rockMesh = new THREE.InstancedMesh(rockGeometry, rockMaterial, rocks.length);
    rockMesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    rocks.forEach((rock, index) => {
      const size = rock.scale;
      setInstance(
        rockMesh,
        index,
        dummy,
        new THREE.Vector3(rock.x, rock.y + size * 0.45, rock.z),
        new THREE.Vector3(size * 1.25, size * 0.8, size),
        new THREE.Euler(rock.rotationX, rock.rotationY, rock.rotationZ),
      );
      rock.harvestable.instances.push({ mesh: rockMesh, index });
    });
    rockMesh.instanceMatrix.needsUpdate = true;
    rockMesh.computeBoundingSphere();
    group.add(rockMesh);
  }

  group.position.set(originX, 0, originZ);
  return group;
}

export function createWorldObjects(): WorldObjects {
  const group = new THREE.Group();
  group.name = 'Seeded world objects';
  const sampleHeight = createHeightSampler(GAME_CONFIG.worldSeed);
  const sampleDensity = createDensitySampler(GAME_CONFIG.worldSeed);
  const trunkGeometry = new THREE.CylinderGeometry(0.12, 0.2, 1, 6);
  const canopyGeometries = [
    new THREE.ConeGeometry(0.5, 1, 6),
    new THREE.ConeGeometry(0.5, 1, 7),
    new THREE.DodecahedronGeometry(0.5, 0),
  ];
  const rockGeometry = new THREE.DodecahedronGeometry(1, 0);
  const trunkMaterial = new THREE.MeshStandardMaterial({ color: 0x725039, flatShading: true });
  const canopyMaterials = [
    new THREE.MeshStandardMaterial({ color: 0x315b3d, flatShading: true }),
    new THREE.MeshStandardMaterial({ color: 0x426b43, flatShading: true }),
    new THREE.MeshStandardMaterial({ color: 0x58774a, flatShading: true }),
  ];
  const rockMaterial = new THREE.MeshStandardMaterial({ color: 0x777b73, flatShading: true });
  const chunks: ObjectChunk[] = [];
  const harvestables: HarvestableObject[] = [];
  const chunksPerSide = GAME_CONFIG.worldSize / GAME_CONFIG.chunkSize;
  const halfWorld = GAME_CONFIG.worldSize / 2;

  for (let z = 0; z < chunksPerSide; z += 1) {
    for (let x = 0; x < chunksPerSide; x += 1) {
      const minX = -halfWorld + x * GAME_CONFIG.chunkSize;
      const minZ = -halfWorld + z * GAME_CONFIG.chunkSize;
      const chunk = createChunkObjects(
        x,
        z,
        minX,
        minZ,
        sampleHeight,
        sampleDensity,
        trunkGeometry,
        canopyGeometries,
        rockGeometry,
        trunkMaterial,
        canopyMaterials,
        rockMaterial,
        harvestables,
      );
      group.add(chunk);
      chunks.push({ group: chunk, minX, minZ });
    }
  }

  const viewDistanceSquared = GAME_CONFIG.objectViewDistance ** 2;
  const harvestRangeSquared = GAME_CONFIG.harvestRange ** 2;
  const hiddenObject = new THREE.Object3D();
  hiddenObject.scale.set(0, 0, 0);
  hiddenObject.updateMatrix();

  const findNearest = (
    position: THREE.Vector3,
  ): { object: HarvestableObject; distance: number } | null => {
    let nearest: HarvestableObject | null = null;
    let nearestDistanceSquared = harvestRangeSquared;

    for (const object of harvestables) {
      if (object.removed) continue;
      const distanceSquared = object.position.distanceToSquared(position);
      if (distanceSquared < nearestDistanceSquared) {
        nearest = object;
        nearestDistanceSquared = distanceSquared;
      }
    }

    if (!nearest) return null;
    return { object: nearest, distance: Math.sqrt(nearestDistanceSquared) };
  };

  const hideHarvestable = (object: HarvestableObject): void => {
    for (const instance of object.instances) {
      instance.mesh.setMatrixAt(instance.index, hiddenObject.matrix);
      instance.mesh.instanceMatrix.needsUpdate = true;
    }
  };

  return {
    group,

    updateVisibility(position): void {
      for (const chunk of chunks) {
        const nearestX = THREE.MathUtils.clamp(
          position.x,
          chunk.minX,
          chunk.minX + GAME_CONFIG.chunkSize,
        );
        const nearestZ = THREE.MathUtils.clamp(
          position.z,
          chunk.minZ,
          chunk.minZ + GAME_CONFIG.chunkSize,
        );
        const distanceX = position.x - nearestX;
        const distanceZ = position.z - nearestZ;
        chunk.group.visible =
          distanceX * distanceX + distanceZ * distanceZ <= viewDistanceSquared;
      }
    },

    getNearestHarvestable(position): HarvestableTarget | null {
      const nearest = findNearest(position);
      if (!nearest) return null;
      return {
        kind: nearest.object.kind,
        distance: nearest.distance,
        hitsRemaining: nearest.object.hitsRemaining,
      };
    },

    isBuildBlocked(x, z, radius): boolean {
      for (const object of harvestables) {
        if (object.removed) continue;
        const objectRadius = object.kind === 'tree'
          ? GAME_CONFIG.treeBuildRadius : GAME_CONFIG.rockBuildRadius;
        const dx = object.position.x - x;
        const dz = object.position.z - z;
        const combinedRadius = radius + objectRadius;
        if (dx * dx + dz * dz < combinedRadius * combinedRadius) return true;
      }
      return false;
    },

    harvestNearest(position, addResource): HarvestResult | null {
      const nearest = findNearest(position);
      if (!nearest) return null;

      const object = nearest.object;
      const resource: HarvestResource = object.kind === 'tree' ? 'wood' : 'stone';

      // Do not spend the final hit if the matching inventory stack is full.
      if (object.hitsRemaining === 1 && !addResource(resource)) {
        return {
          kind: object.kind,
          distance: nearest.distance,
          hitsRemaining: object.hitsRemaining,
          removed: false,
          resource,
          inventoryFull: true,
        };
      }

      object.hitsRemaining -= 1;
      const removed = object.hitsRemaining <= 0;
      if (removed) {
        object.removed = true;
        hideHarvestable(object);
      }

      return {
        kind: object.kind,
        distance: nearest.distance,
        hitsRemaining: object.hitsRemaining,
        removed,
        resource,
        inventoryFull: false,
      };
    },
  };
}
