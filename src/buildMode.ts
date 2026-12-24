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
  attachInput(element: HTMLElement, camera: THREE.Camera, terrain: THREE.Object3D,
    showMessage: (message: string) => void, isDead: () => boolean,
    onModeChange: (active: boolean) => void): void;
  update(player: THREE.Object3D): void;
  isInShelter(position: THREE.Vector3): boolean;
  addStarterShelter(center: THREE.Vector3): boolean;
  setShelterView(inside: boolean): void;
  dispose(): void;
}

export function createBuildMode(scene: THREE.Scene, inventory: Inventory,
  isBuildBlocked: (x: number, z: number, radius: number) => boolean): BuildMode {
  const renderer = createBuildPieces(scene), sampleHeight = createHeightSampler(GAME_CONFIG.worldSeed);
  const floors = new Map<string, FloorCell>(), walls = new Set<string>();
  const roofedCells = new Set<string>();
  const grid = GAME_CONFIG.buildGridSize, halfWorld = GAME_CONFIG.worldSize / 2;
  const preview = new THREE.Vector3(), roofScale = new THREE.Vector3(1, 1, 1);
  const floorScale = new THREE.Vector3(grid, 1, grid);
  const raycaster = new THREE.Raycaster(), mouse = new THREE.Vector2(0, 0);
  let active = false, valid = false, selected: PieceType = 'floor';
  let rotation = 0, pieceRotation = 0, floorKey = '', wallKey = '';
  let roofKey = '', roofCenter = new THREE.Vector3(), inputElement: HTMLElement | null = null;
  let camera: THREE.Camera | null = null, terrain: THREE.Object3D | null = null;
  let showMessage: ((message: string) => void) | null = null, deadCheck: (() => boolean) | null = null;
  let onModeChange: ((active: boolean) => void) | null = null, pointerReady = false;
  const key = (x: number, z: number): string => Math.round(x / grid) + ':' + Math.round(z / grid);
  const withinWorld = (x: number, z: number): boolean =>
    Math.abs(x) <= halfWorld - grid / 2 && Math.abs(z) <= halfWorld - grid / 2;
  const wallId = (cell: string, side: WallSide): string => cell + ':' + side;
  const getNearestFloor = (x: number, z: number): FloorCell | null => {
    let nearest: FloorCell | null = null, distance = grid * grid * 2.3;
    for (const floor of floors.values()) {
      const d = (floor.x - x) ** 2 + (floor.z - z) ** 2;
      if (d < distance) { nearest = floor; distance = d; }
    }
    return nearest;
  };
  const costs = (type: PieceType): { wood: number; stone: number } => ({
    wood: type === 'floor' ? GAME_CONFIG.floorCostWood : type === 'wall' ? GAME_CONFIG.wallCostWood : GAME_CONFIG.roofCostWood,
    stone: type === 'roof' ? GAME_CONFIG.roofCostStone : 0,
  });
  const affordable = (type: PieceType): boolean => {
    const cost = costs(type);
    return inventory.getCount('wood') >= cost.wood && inventory.getCount('stone') >= cost.stone;
  };
  const slopeIsValid = (x: number, z: number): boolean => {
    const h = grid / 2;
    const values = [sampleHeight(x-h,z-h),sampleHeight(x+h,z-h),sampleHeight(x-h,z+h),sampleHeight(x+h,z+h)];
    return (Math.max(...values) - Math.min(...values)) / (grid * Math.SQRT2) <= GAME_CONFIG.floorSlopeLimit;
  };
  const wallPosition = (floor: FloorCell, side: WallSide): THREE.Vector3 => {
    const h = grid / 2;
    return new THREE.Vector3(floor.x + (side === 'east' ? h : side === 'west' ? -h : 0),
      floor.y + GAME_CONFIG.floorThickness / 2 + GAME_CONFIG.wallHeight / 2,
      floor.z + (side === 'south' ? h : side === 'north' ? -h : 0));
  };
  const hasAllWalls = (cell: string): boolean =>
    (['north','south','east','west'] as WallSide[]).every(side => walls.has(wallId(cell, side)));
  const getRoofFootprint = (): boolean => {
    if (!floors.size || [...floors.keys()].some(cell => !hasAllWalls(cell))) return false;
    const cells = [...floors.values()];
    const minX = Math.min(...cells.map(f => f.x)) - grid/2, maxX = Math.max(...cells.map(f => f.x)) + grid/2;
    const minZ = Math.min(...cells.map(f => f.z)) - grid/2, maxZ = Math.max(...cells.map(f => f.z)) + grid/2;
    roofCenter.set((minX+maxX)/2, Math.max(...cells.map(f => f.y)) + GAME_CONFIG.floorThickness/2
      + GAME_CONFIG.wallHeight + GAME_CONFIG.roofThickness/2, (minZ+maxZ)/2);
    roofScale.set(maxX-minX, 1, maxZ-minZ);
    roofKey = [...floors.keys()].sort().join('|');
    return true;
  };
  const close = (): void => {
    active = false; renderer.hideGhost(); onModeChange?.(false);
    showMessage?.('Build mode closed.');
  };
  const place = (): string => {
    if (!valid) return 'That piece cannot be placed there.';
    if (!affordable(selected)) return 'Not enough resources for ' + selected + '.';
    if (selected === 'floor' && floors.has(floorKey)) return 'A floor already occupies that cell.';
    if (selected === 'wall' && walls.has(wallKey)) return 'A wall already occupies that edge.';
    if (!renderer.place(selected, preview, pieceRotation, selected === 'roof' ? roofScale : selected === 'floor' ? floorScale : undefined))
      return 'Build piece limit reached.';
    const cost = costs(selected); if (cost.stone) inventory.remove('stone', cost.stone);
    inventory.remove('wood', cost.wood);
    if (selected === 'floor') floors.set(floorKey, { x: preview.x, z: preview.z,
      y: sampleHeight(preview.x, preview.z) + GAME_CONFIG.floorThickness/2 });
    else if (selected === 'wall') walls.add(wallKey);
    else floors.forEach((_floor, cell) => roofedCells.add(cell));
    return selected[0].toUpperCase() + selected.slice(1) + ' placed.';
  };
  const handleClick = (event: MouseEvent): void => {
    if (!active || event.button !== 0 || deadCheck?.()) return;
    event.preventDefault(); showMessage?.(place());
  };
  const handleContextMenu = (event: MouseEvent): void => {
    if (active) { event.preventDefault(); close(); }
  };
  const handleMouseMove = (event: MouseEvent): void => {
    if (!inputElement || !active) return;
    const rect = inputElement.getBoundingClientRect();
    mouse.set(((event.clientX-rect.left)/rect.width)*2-1, -((event.clientY-rect.top)/rect.height)*2+1);
    pointerReady = true;
  };
  const terrainPoint = (): THREE.Vector3 | null => {
    if (!camera || !terrain || !pointerReady) return null;
    raycaster.setFromCamera(mouse, camera);
    const hit = raycaster.intersectObject(terrain, true)[0];
    return hit?.point ?? null;
  };
  return {
    get active(): boolean { return active; },
    handleKeyDown(event, notify): boolean {
      if (event.code === 'KeyB') {
        event.preventDefault(); if (event.repeat) return true;
        active = !active; if (!active) renderer.hideGhost();
        onModeChange?.(active);
        notify(active ? 'Build mode · move cursor to aim · 1 Floor · 2 Wall · 3 Roof · Click place · R rotate · Right-click exit' : 'Build mode closed.');
        return true;
      }
      if (!active) return false;
      if (event.code === 'Digit1' || event.code === 'Numpad1') selected = 'floor';
      else if (event.code === 'Digit2' || event.code === 'Numpad2') selected = 'wall';
      else if (event.code === 'Digit3' || event.code === 'Numpad3') selected = 'roof';
      else if (event.code === 'KeyR') { event.preventDefault(); if (!event.repeat) rotation = (rotation+Math.PI/2)%(Math.PI*2); return true; }
      else if (event.code === 'KeyE' || event.code === 'KeyF') { event.preventDefault(); return true; }
      else return false;
      event.preventDefault(); if (!event.repeat) notify('Selected: '+selected[0].toUpperCase()+selected.slice(1));
      return true;
    },
    attachInput(element, activeCamera, ground, notify, isDead, modeChange): void {
      inputElement = element; camera = activeCamera; terrain = ground;
      showMessage = notify; deadCheck = isDead; onModeChange = modeChange;
      element.addEventListener('click', handleClick);
      element.addEventListener('contextmenu', handleContextMenu);
      element.addEventListener('mousemove', handleMouseMove);
    },
    isInShelter(position): boolean {
      const cell = key(Math.round(position.x / grid) * grid, Math.round(position.z / grid) * grid);
      return roofedCells.has(cell) && floors.has(cell) && hasAllWalls(cell);
    },
    addStarterShelter(center): boolean {
      const x = Math.round(center.x / grid) * grid;
      const z = Math.round(center.z / grid) * grid;
      const cell = key(x, z);
      if (floors.has(cell)) return false;

      const floor: FloorCell = {
        x, z, y: sampleHeight(x, z) + GAME_CONFIG.floorThickness / 2,
      };
      const floorPosition = new THREE.Vector3(x, floor.y, z);
      if (!renderer.place('floor', floorPosition, 0, floorScale)) return false;
      floors.set(cell, floor);

      const sides: WallSide[] = ['north', 'south', 'east', 'west'];
      for (const side of sides) {
        const wall = wallPosition(floor, side);
        const wallRotation = side === 'east' || side === 'west' ? Math.PI / 2 : 0;
        if (!renderer.place('wall', wall, wallRotation)) return false;
        walls.add(wallId(cell, side));
      }

      const roofPosition = new THREE.Vector3(
        x,
        floor.y + GAME_CONFIG.floorThickness / 2
          + GAME_CONFIG.wallHeight + GAME_CONFIG.roofThickness / 2,
        z,
      );
      if (!renderer.place('roof', roofPosition, 0, roofScale.set(grid, 1, grid))) return false;
      roofedCells.add(cell);
      return true;
    },
    setShelterView(inside): void {
      renderer.setShelterView(inside);
    },
    update(): void {
      if (!active) return;
      const point = terrainPoint(); if (!point) { valid = false; renderer.hideGhost(); return; }
      const x = Math.round(point.x/grid)*grid, z = Math.round(point.z/grid)*grid;
      const cell = key(x,z); valid = false; pieceRotation = rotation;
      let ghostRotation = rotation;
      if (selected === 'floor') {
        floorKey = cell; preview.set(x, sampleHeight(x,z)+GAME_CONFIG.floorThickness/2,z);
        valid = withinWorld(x,z) && !floors.has(cell) && slopeIsValid(x,z)
          && !isBuildBlocked(x,z,GAME_CONFIG.buildObstacleRadius);
      } else {
        const floor = getNearestFloor(point.x,point.z);
        if (!floor) preview.set(x,sampleHeight(x,z)+1,z);
        else {
          floorKey = key(floor.x,floor.z);
          if (selected === 'wall') {
            const facing = Math.atan2(point.x-floor.x, point.z-floor.z);
            const side: WallSide = Math.abs(Math.sin(facing)) > Math.abs(Math.cos(facing))
              ? (Math.sin(facing)>0?'east':'west') : (Math.cos(facing)>0?'south':'north');
            wallKey = wallId(floorKey,side); preview.copy(wallPosition(floor,side));
            ghostRotation = side==='east'||side==='west'?Math.PI/2:0; pieceRotation = ghostRotation;
            valid = withinWorld(preview.x,preview.z) && !walls.has(wallKey)
              && !isBuildBlocked(preview.x,preview.z,GAME_CONFIG.buildObstacleRadius);
          } else {
            valid = getRoofFootprint() && !isBuildBlocked(roofCenter.x,roofCenter.z,GAME_CONFIG.buildObstacleRadius);
            preview.copy(roofCenter);
          }
        }
      }
      renderer.showGhost(selected,preview,ghostRotation,valid,selected==='roof'?roofScale:selected==='floor'?floorScale:undefined);
    },
    dispose(): void {
      if (inputElement) {
        inputElement.removeEventListener('click',handleClick);
        inputElement.removeEventListener('contextmenu',handleContextMenu);
        inputElement.removeEventListener('mousemove',handleMouseMove);
      }
      renderer.dispose();
    },
  };
}
