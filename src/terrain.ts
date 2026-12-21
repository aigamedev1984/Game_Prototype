import * as THREE from 'three';
import { GAME_CONFIG } from './config';
import { createHeightSampler } from './noise';

const TERRAIN_COLORS = [
  new THREE.Color(0x667d58),
  new THREE.Color(0x789263),
  new THREE.Color(0x87966b),
  new THREE.Color(0x9b9a78),
  new THREE.Color(0xb5ad98),
];

function terrainColor(height: number): THREE.Color {
  if (height < 5) return TERRAIN_COLORS[0];
  if (height < 14) return TERRAIN_COLORS[1];
  if (height < 25) return TERRAIN_COLORS[2];
  if (height < 36) return TERRAIN_COLORS[3];
  return TERRAIN_COLORS[4];
}

function createChunk(
  originX: number,
  originZ: number,
  sampleHeight: (x: number, z: number) => number,
  material: THREE.MeshStandardMaterial,
): THREE.Mesh {
  const segments = GAME_CONFIG.terrainSegments;
  const size = GAME_CONFIG.chunkSize;
  const positions: number[] = [];
  const colors: number[] = [];
  const indices: number[] = [];

  for (let row = 0; row <= segments; row += 1) {
    for (let column = 0; column <= segments; column += 1) {
      const localX = (column / segments) * size;
      const localZ = (row / segments) * size;
      const height = sampleHeight(originX + localX, originZ + localZ);
      const color = terrainColor(height);
      positions.push(localX, height, localZ);
      colors.push(color.r, color.g, color.b);
    }
  }

  for (let row = 0; row < segments; row += 1) {
    for (let column = 0; column < segments; column += 1) {
      const a = row * (segments + 1) + column;
      const b = a + segments + 1;
      indices.push(a, b, a + 1, b, b + 1, a + 1);
    }
  }

  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.setAttribute('color', new THREE.Float32BufferAttribute(colors, 3));
  geometry.setIndex(indices);
  geometry.computeVertexNormals();

  const mesh = new THREE.Mesh(geometry, material);
  mesh.position.set(originX, 0, originZ);
  mesh.receiveShadow = true;
  return mesh;
}

export function createTerrain(): THREE.Group {
  const group = new THREE.Group();
  const sampleHeight = createHeightSampler(GAME_CONFIG.worldSeed);
  const material = new THREE.MeshStandardMaterial({
    vertexColors: true,
    roughness: 1,
    metalness: 0,
  });
  const chunksPerSide = GAME_CONFIG.worldSize / GAME_CONFIG.chunkSize;
  const halfWorld = GAME_CONFIG.worldSize / 2;

  for (let z = 0; z < chunksPerSide; z += 1) {
    for (let x = 0; x < chunksPerSide; x += 1) {
      const originX = -halfWorld + x * GAME_CONFIG.chunkSize;
      const originZ = -halfWorld + z * GAME_CONFIG.chunkSize;
      group.add(createChunk(originX, originZ, sampleHeight, material));
    }
  }
  return group;
}
