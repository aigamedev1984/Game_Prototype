import * as THREE from 'three';
import { GAME_CONFIG } from './config';
import { createHeightSampler } from './noise';

export interface BuildMode {
  readonly active: boolean;
  toggle(): boolean;
  exit(): void;
  selectFloor(): void;
  rotate(): void;
  handleKeyDown(event: KeyboardEvent, showMessage: (message: string) => void): boolean;
  attachInput(element: HTMLElement, showMessage: (message: string) => void,
    isDead: () => boolean): void;
  update(player: THREE.Object3D): void;
  place(): boolean;
  dispose(): void;
}

export function createBuildMode(scene: THREE.Scene): BuildMode {
  const group = new THREE.Group();
  group.name = 'Player-built pieces';
  const geometry = new THREE.BoxGeometry(GAME_CONFIG.buildGridSize,
    GAME_CONFIG.floorThickness, GAME_CONFIG.buildGridSize * 0.85);
  const placedMaterial = new THREE.MeshStandardMaterial({
    color: 0x9b805b, roughness: 0.95, flatShading: true,
  });
  const pieces = new THREE.InstancedMesh(geometry, placedMaterial,
    GAME_CONFIG.floorPieceCapacity);
  pieces.name = 'Placed floor tiles';
  pieces.count = 0;
  pieces.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
  group.add(pieces);
  const ghostMaterial = new THREE.MeshStandardMaterial({
    color: 0x35d66b, transparent: true, opacity: 0.48,
    roughness: 0.8, depthWrite: false,
  });
  const ghost = new THREE.Mesh(geometry, ghostMaterial);
  ghost.visible = false;
  ghost.name = 'Floor placement preview';
  group.add(ghost);
  scene.add(group);

  const sampleHeight = createHeightSampler(GAME_CONFIG.worldSeed);
  const dummy = new THREE.Object3D();
  const occupied = new Set<string>();
  const halfWorld = GAME_CONFIG.worldSize / 2;
  let active = false;
  let valid = false;
  let rotation = 0;
  let cellX = 0;
  let cellZ = 0;
  let floorCount = 0;
  let inputElement: HTMLElement | null = null;
  let messageCallback: ((message: string) => void) | null = null;
  let deadCheck: (() => boolean) | null = null;

  const cellKey = (x: number, z: number): string => x + ':' + z;
  function exit(): void { active = false; ghost.visible = false; }
  function toggle(): boolean {
    active = !active;
    ghost.visible = active;
    return active;
  }
  function selectFloor(): void { /* Floor is the only available piece in this step. */ }
  function rotate(): void { rotation = (rotation + Math.PI / 2) % (Math.PI * 2); }
  function place(): boolean {
    if (!active || !valid || floorCount >= GAME_CONFIG.floorPieceCapacity) return false;
    const key = cellKey(cellX, cellZ);
    if (occupied.has(key)) return false;
    dummy.position.copy(ghost.position);
    dummy.rotation.set(0, rotation, 0);
    dummy.updateMatrix();
    pieces.setMatrixAt(floorCount, dummy.matrix);
    floorCount += 1;
    pieces.count = floorCount;
    pieces.instanceMatrix.needsUpdate = true;
    pieces.computeBoundingSphere();
    occupied.add(key);
    return true;
  }
  const handleClick = (event: MouseEvent): void => {
    if (!active || event.button !== 0 || deadCheck?.()) return;
    event.preventDefault();
    messageCallback?.(place() ? 'Floor placed.' : 'Cannot place floor here.');
  };
  const handleContextMenu = (event: MouseEvent): void => {
    if (!active) return;
    event.preventDefault();
    exit();
    messageCallback?.('Build mode closed.');
  };

  return {
    get active(): boolean { return active; },
    toggle,
    exit,
    selectFloor,
    rotate,
    handleKeyDown(event, showMessage): boolean {
      if (event.code === 'KeyB') {
        event.preventDefault();
        if (event.repeat) return true;
        showMessage(toggle()
          ? 'Build mode · 1 Floor · Left click place · R rotate · B/right-click exit'
          : 'Build mode closed.');
        return true;
      }
      if (!active) return false;
      if (event.code === 'Digit1' || event.code === 'Numpad1') {
        event.preventDefault();
        selectFloor();
        showMessage('Selected: Floor');
        return true;
      }
      if (['Digit2', 'Numpad2', 'Digit3', 'Numpad3'].includes(event.code)) {
        event.preventDefault();
        showMessage('Only Floor is available in this build step.');
        return true;
      }
      if (event.code === 'KeyR') {
        event.preventDefault();
        if (!event.repeat) rotate();
        return true;
      }
      if (event.code === 'KeyE' || event.code === 'KeyF') {
        event.preventDefault();
        return true;
      }
      return false;
    },
    attachInput(element, showMessage, isDead): void {
      inputElement = element;
      messageCallback = showMessage;
      deadCheck = isDead;
      element.addEventListener('click', handleClick);
      element.addEventListener('contextmenu', handleContextMenu);
    },
    update(player): void {
      if (!active) return;
      const distance = GAME_CONFIG.buildPreviewDistance;
      const x = player.position.x - Math.sin(player.rotation.y) * distance;
      const z = player.position.z - Math.cos(player.rotation.y) * distance;
      const grid = GAME_CONFIG.buildGridSize;
      cellX = Math.round(x / grid) * grid;
      cellZ = Math.round(z / grid) * grid;
      valid = Math.abs(cellX) <= halfWorld - grid / 2
        && Math.abs(cellZ) <= halfWorld - grid / 2
        && !occupied.has(cellKey(cellX, cellZ));
      ghost.position.set(cellX, sampleHeight(cellX, cellZ) + GAME_CONFIG.floorThickness / 2,
        cellZ);
      ghost.rotation.y = rotation;
      ghost.material.color.setHex(valid ? 0x35d66b : 0xe54848);
    },
    place,
    dispose(): void {
      if (inputElement) {
        inputElement.removeEventListener('click', handleClick);
        inputElement.removeEventListener('contextmenu', handleContextMenu);
      }
      scene.remove(group);
      geometry.dispose();
      placedMaterial.dispose();
      ghostMaterial.dispose();
    },
  };
}
