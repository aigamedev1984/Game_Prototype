import * as THREE from 'three';
import { GAME_CONFIG } from './config';

export type PieceType = 'floor' | 'wall' | 'roof';
export interface BuildPieceRenderer {
  showGhost(type: PieceType, position: THREE.Vector3, rotation: number, valid: boolean): void;
  hideGhost(): void;
  place(type: PieceType, position: THREE.Vector3, rotation: number): boolean;
  dispose(): void;
}

export function createBuildPieces(scene: THREE.Scene): BuildPieceRenderer {
  const group = new THREE.Group();
  group.name = 'Player-built pieces';
  const geometries: Record<PieceType, THREE.BufferGeometry> = {
    floor: new THREE.BoxGeometry(GAME_CONFIG.buildGridSize, GAME_CONFIG.floorThickness, GAME_CONFIG.buildGridSize),
    wall: new THREE.BoxGeometry(GAME_CONFIG.buildGridSize, GAME_CONFIG.wallHeight, GAME_CONFIG.wallThickness),
    roof: new THREE.BoxGeometry(GAME_CONFIG.buildGridSize, GAME_CONFIG.roofThickness, GAME_CONFIG.buildGridSize),
  };
  const materials: Record<PieceType, THREE.MeshStandardMaterial> = {
    floor: new THREE.MeshStandardMaterial({ color: 0x9b805b, roughness: 0.95, flatShading: true }),
    wall: new THREE.MeshStandardMaterial({ color: 0x806044, roughness: 0.95, flatShading: true }),
    roof: new THREE.MeshStandardMaterial({ color: 0x626b70, roughness: 0.9, flatShading: true }),
  };
  const capacities: Record<PieceType, number> = {
    floor: GAME_CONFIG.floorPieceCapacity, wall: GAME_CONFIG.wallPieceCapacity,
    roof: GAME_CONFIG.roofPieceCapacity,
  };
  const meshes = {} as Record<PieceType, THREE.InstancedMesh>;
  const ghosts = {} as Record<PieceType, THREE.Mesh>;
  const counts: Record<PieceType, number> = { floor: 0, wall: 0, roof: 0 };
  for (const type of ['floor', 'wall', 'roof'] as const) {
    const mesh = new THREE.InstancedMesh(geometries[type], materials[type], capacities[type]);
    mesh.name = 'Placed ' + type + ' pieces';
    mesh.count = 0;
    mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    meshes[type] = mesh;
    group.add(mesh);
    const ghostMaterial = new THREE.MeshStandardMaterial({
      color: 0x35d66b, transparent: true, opacity: 0.48, roughness: 0.8, depthWrite: false,
    });
    const ghost = new THREE.Mesh(geometries[type], ghostMaterial);
    ghost.visible = false;
    ghost.name = type + ' placement preview';
    ghosts[type] = ghost;
    group.add(ghost);
  }
  scene.add(group);
  const dummy = new THREE.Object3D();
  return {
    showGhost(type, position, rotation, valid): void {
      for (const ghost of Object.values(ghosts)) ghost.visible = false;
      const ghost = ghosts[type];
      ghost.visible = true;
      ghost.position.copy(position);
      ghost.rotation.set(0, rotation, 0);
      (ghost.material as THREE.MeshStandardMaterial).color.setHex(valid ? 0x35d66b : 0xe54848);
    },
    hideGhost(): void { Object.values(ghosts).forEach((ghost) => { ghost.visible = false; }); },
    place(type, position, rotation): boolean {
      if (counts[type] >= capacities[type]) return false;
      dummy.position.copy(position);
      dummy.rotation.set(0, rotation, 0);
      dummy.updateMatrix();
      meshes[type].setMatrixAt(counts[type], dummy.matrix);
      counts[type] += 1;
      meshes[type].count = counts[type];
      meshes[type].instanceMatrix.needsUpdate = true;
      meshes[type].computeBoundingSphere();
      return true;
    },
    dispose(): void {
      scene.remove(group);
      Object.values(geometries).forEach((geometry) => geometry.dispose());
      Object.values(materials).forEach((material) => material.dispose());
      Object.values(ghosts).forEach((ghost) => (ghost.material as THREE.Material).dispose());
    },
  };
}
