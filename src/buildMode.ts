import * as THREE from 'three';
import { GAME_CONFIG } from './config';
import { createHeightSampler } from './noise';
import { createBuildPieces, PieceType } from './buildPieces';
import { Inventory } from './inventory';

type WallSide = 'north' | 'south' | 'east' | 'west';
interface FloorCell { x: number; z: number; y: number; }

export interface BuildMode {
  readonly active: boolean;
  handleKeyDown(event: KeyboardEvent, showMessage: (message: string) => void): boolean;
  attachInput(element: HTMLElement, showMessage: (message: string) => void, isDead: () => boolean): void;
  update(player: THREE.Object3D): void;
  dispose(): void;
}

export function createBuildMode(scene: THREE.Scene, inventory: Inventory,
  isBuildBlocked: (x: number, z: number, radius: number) => boolean): BuildMode {
  const renderer = createBuildPieces(scene);
  const sampleHeight = createHeightSampler(GAME_CONFIG.worldSeed);
  const floors = new Map<string, FloorCell>();
  const walls = new Set<string>();
  const roofs = new Set<string>();
  const halfWorld = GAME_CONFIG.worldSize / 2;
  const grid = GAME_CONFIG.buildGridSize;
  const preview = new THREE.Vector3();
  let active = false;
  let valid = false;
  let selected: PieceType = 'floor';
  let rotation = 0;
  let pieceRotation = 0;
  let floorKey = '';
  let wallKey = '';
  let inputElement: HTMLElement | null = null;
  let showMessage: ((message: string) => void) | null = null;
  let deadCheck: (() => boolean) | null = null;

  const key = (x: number, z: number): string => Math.round(x / grid) + ':' + Math.round(z / grid);
  const withinWorld = (x: number, z: number): boolean =>
    Math.abs(x) <= halfWorld - grid / 2 && Math.abs(z) <= halfWorld - grid / 2;
  const wallId = (cell: string, side: WallSide): string => cell + ':' + side;
  const getNearestFloor = (x: number, z: number): FloorCell | null => {
    let nearest: FloorCell | null = null;
    let distance = grid * grid * 2.3;
    for (const floor of floors.values()) {
      const dx = floor.x - x;
      const dz = floor.z - z;
      const next = dx * dx + dz * dz;
      if (next < distance) { nearest = floor; distance = next; }
    }
    return nearest;
  };
  const costs = (type: PieceType): { wood: number; stone: number } => ({
    wood: type === 'floor' ? GAME_CONFIG.floorCostWood
      : type === 'wall' ? GAME_CONFIG.wallCostWood : GAME_CONFIG.roofCostWood,
    stone: type === 'roof' ? GAME_CONFIG.roofCostStone : 0,
  });
  const affordable = (type: PieceType): boolean => {
    const cost = costs(type);
    return inventory.getCount('wood') >= cost.wood && inventory.getCount('stone') >= cost.stone;
  };
  const slopeIsValid = (x: number, z: number): boolean => {
    const half = grid / 2;
    const heights = [sampleHeight(x - half, z - half), sampleHeight(x + half, z - half),
      sampleHeight(x - half, z + half), sampleHeight(x + half, z + half)];
    return (Math.max(...heights) - Math.min(...heights)) / (grid * Math.SQRT2)
      <= GAME_CONFIG.floorSlopeLimit;
  };
  const wallPosition = (floor: FloorCell, side: WallSide): THREE.Vector3 => {
    const offset = grid / 2;
    const x = floor.x + (side === 'east' ? offset : side === 'west' ? -offset : 0);
    const z = floor.z + (side === 'south' ? offset : side === 'north' ? -offset : 0);
    return new THREE.Vector3(x, floor.y + GAME_CONFIG.floorThickness / 2
      + GAME_CONFIG.wallHeight / 2, z);
  };
  const allWallsExist = (cell: string): boolean =>
    (['north', 'south', 'east', 'west'] as WallSide[]).every((side) => walls.has(wallId(cell, side)));

  function place(): string {
    if (!valid) return 'That piece cannot be placed there.';
    if (!affordable(selected)) return 'Not enough resources for ' + selected + '.';
    if (selected === 'floor' && floors.has(floorKey)) return 'A floor already occupies that cell.';
    if (selected === 'wall' && walls.has(wallKey)) return 'A wall already occupies that edge.';
    if (selected === 'roof' && roofs.has(floorKey)) return 'A roof already covers that cell.';
    if (!renderer.place(selected, preview, pieceRotation)) return 'Build piece limit reached.';
    const cost = costs(selected);
    if (cost.stone) inventory.remove('stone', cost.stone);
    inventory.remove('wood', cost.wood);
    if (selected === 'floor') {
      floors.set(floorKey, { x: preview.x, z: preview.z,
        y: sampleHeight(preview.x, preview.z) + GAME_CONFIG.floorThickness / 2 });
    } else if (selected === 'wall') walls.add(wallKey);
    else roofs.add(floorKey);
    return selected[0].toUpperCase() + selected.slice(1) + ' placed.';
  }
  const handleClick = (event: MouseEvent): void => {
    if (!active || event.button !== 0 || deadCheck?.()) return;
    event.preventDefault();
    showMessage?.(place());
  };
  const handleContextMenu = (event: MouseEvent): void => {
    if (!active) return;
    event.preventDefault();
    active = false;
    renderer.hideGhost();
    showMessage?.('Build mode closed.');
  };

  return {
    get active(): boolean { return active; },
    handleKeyDown(event, notify): boolean {
      if (event.code === 'KeyB') {
        event.preventDefault();
        if (event.repeat) return true;
        active = !active;
        if (!active) renderer.hideGhost();
        notify(active ? 'Build mode · 1 Floor · 2 Wall · 3 Roof · Click place · R rotate'
          : 'Build mode closed.');
        return true;
      }
      if (!active) return false;
      if (event.code === 'Digit1' || event.code === 'Numpad1') selected = 'floor';
      else if (event.code === 'Digit2' || event.code === 'Numpad2') selected = 'wall';
      else if (event.code === 'Digit3' || event.code === 'Numpad3') selected = 'roof';
      else if (event.code === 'KeyR') {
        event.preventDefault();
        if (!event.repeat) rotation = (rotation + Math.PI / 2) % (Math.PI * 2);
        return true;
      } else if (event.code === 'KeyE' || event.code === 'KeyF') {
        event.preventDefault();
        return true;
      } else return false;
      event.preventDefault();
      if (!event.repeat) notify('Selected: ' + selected[0].toUpperCase() + selected.slice(1));
      return true;
    },
    attachInput(element, notify, isDead): void {
      inputElement = element;
      showMessage = notify;
      deadCheck = isDead;
      element.addEventListener('click', handleClick);
      element.addEventListener('contextmenu', handleContextMenu);
    },
    update(player): void {
      if (!active) return;
      const distance = GAME_CONFIG.buildPreviewDistance;
      const targetX = player.position.x - Math.sin(player.rotation.y) * distance;
      const targetZ = player.position.z - Math.cos(player.rotation.y) * distance;
      const snappedX = Math.round(targetX / grid) * grid;
      const snappedZ = Math.round(targetZ / grid) * grid;
      const cell = key(snappedX, snappedZ);
      valid = false;
      pieceRotation = rotation;
      let ghostRotation = rotation;
      if (selected === 'floor') {
        floorKey = cell;
        const groundY = sampleHeight(snappedX, snappedZ);
        preview.set(snappedX, groundY + GAME_CONFIG.floorThickness / 2, snappedZ);
        valid = withinWorld(snappedX, snappedZ) && !floors.has(cell) && slopeIsValid(snappedX, snappedZ)
          && !isBuildBlocked(snappedX, snappedZ, GAME_CONFIG.buildObstacleRadius);
      } else {
        const floor = getNearestFloor(targetX, targetZ);
        if (!floor) preview.set(snappedX, sampleHeight(snappedX, snappedZ) + 1, snappedZ);
        else {
          floorKey = key(floor.x, floor.z);
          if (selected === 'wall') {
            const facing = player.rotation.y + rotation;
            const side: WallSide = Math.abs(Math.sin(facing)) > Math.abs(Math.cos(facing))
              ? (Math.sin(facing) < 0 ? 'east' : 'west')
              : (Math.cos(facing) < 0 ? 'south' : 'north');
            wallKey = wallId(floorKey, side);
            preview.copy(wallPosition(floor, side));
            ghostRotation = side === 'east' || side === 'west' ? Math.PI / 2 : 0;
            pieceRotation = ghostRotation;
            valid = withinWorld(preview.x, preview.z) && !walls.has(wallKey)
              && !isBuildBlocked(preview.x, preview.z, GAME_CONFIG.buildObstacleRadius);
          } else {
            preview.set(floor.x, floor.y + GAME_CONFIG.floorThickness / 2
              + GAME_CONFIG.wallHeight + GAME_CONFIG.roofThickness / 2, floor.z);
            valid = allWallsExist(floorKey) && !roofs.has(floorKey)
              && !isBuildBlocked(floor.x, floor.z, GAME_CONFIG.buildObstacleRadius);
          }
        }
      }
      renderer.showGhost(selected, preview, ghostRotation, valid);
    },
    dispose(): void {
      if (inputElement) {
        inputElement.removeEventListener('click', handleClick);
        inputElement.removeEventListener('contextmenu', handleContextMenu);
      }
      renderer.dispose();
    },
  };
}
