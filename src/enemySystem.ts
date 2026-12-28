import * as THREE from 'three';
import { ENEMY_CONFIG } from './config/enemies';
import { GAME_CONFIG } from './config';
import { ENEMY_DEFINITIONS, type EnemyDefinition } from './enemyDefs';
import type { EventBus, GameEvents } from './events';
import { createHealth, type HealthComponent } from './health';
import { createRandomStreams } from './rng';
import { createHeightSampler } from './noise';
import type { GameClockState } from './clock';

interface PooledEnemy {
  mesh: THREE.Mesh;
  definition: EnemyDefinition;
  health: HealthComponent;
  spawnId: number;
  despawnPending: boolean;
}

export interface EnemySystem {
  readonly activeCount: number;
  update(clock: GameClockState, playerPosition: THREE.Vector3, camera: THREE.Camera): void;
  dispose(): void;
}

export function createEnemySystem(
  scene: THREE.Scene,
  events: EventBus<GameEvents>,
): EnemySystem {
  if (ENEMY_DEFINITIONS.length === 0) {
    throw new Error('[Enemies] At least one enemy definition is required.');
  }
  const heightAt = createHeightSampler(GAME_CONFIG.worldSeed);
  const randomStreams = createRandomStreams(GAME_CONFIG.worldSeed);
  const geometries = new Map<string, THREE.BufferGeometry>();
  const materials = new Map<string, THREE.MeshStandardMaterial>();
  const pool: PooledEnemy[] = [];
  let nextSpawnId = 1;
  let lastProcessedSlice = '';
  let activeCount = 0;

  for (const definition of ENEMY_DEFINITIONS) {
    const geometry = new THREE.CapsuleGeometry(0.55, 1.25, 4, 8);
    const material = new THREE.MeshStandardMaterial({
      color: definition.color, roughness: 0.95, metalness: 0,
    });
    geometries.set(definition.id, geometry);
    materials.set(definition.id, material);
    for (let index = 0; index < ENEMY_CONFIG.maxActiveEnemies; index += 1) {
      const mesh = new THREE.Mesh(geometry, material);
      mesh.castShadow = true;
      mesh.visible = false;
      scene.add(mesh);
      pool.push({
        mesh, definition, health: createHealth(definition.maximumHealth),
        spawnId: 0, despawnPending: false,
      });
    }
  }

  function deactivate(enemy: PooledEnemy): void {
    if (!enemy.mesh.visible) return;
    enemy.mesh.visible = false;
    enemy.despawnPending = false;
    activeCount = Math.max(0, activeCount - 1);
  }

  function spawn(clock: GameClockState, player: THREE.Vector3): void {
    if (activeCount >= ENEMY_CONFIG.maxActiveEnemies) return;
    const random = randomStreams.enemySpawn(
      clock.dayNumber, Math.floor(clock.secondsIntoDay / ENEMY_CONFIG.spawnIntervalSeconds),
    );
    if (random() > ENEMY_CONFIG.spawnChancePerInterval) return;
    const eligible = ENEMY_DEFINITIONS.filter(definition =>
      definition.spawnRules.allowedPhases.includes(clock.phase)
      && definition.spawnRules.allowedBiomes.includes('temperate-forest'));
    if (eligible.length === 0) return;
    const definition = eligible[Math.floor(random() * eligible.length)];
    const slot = pool.find(enemy => enemy.definition.id === definition.id && !enemy.mesh.visible);
    if (!slot) return;

    const angle = random() * Math.PI * 2;
    const distance = definition.spawnRules.minimumDistance
      + random() * (definition.spawnRules.maximumDistance - definition.spawnRules.minimumDistance);
    const edge = GAME_CONFIG.worldSize / 2 - 2;
    const x = THREE.MathUtils.clamp(player.x + Math.cos(angle) * distance, -edge, edge);
    const z = THREE.MathUtils.clamp(player.z + Math.sin(angle) * distance, -edge, edge);
    slot.mesh.position.set(x, heightAt(x, z) + 1.2, z);
    slot.mesh.rotation.y = random() * Math.PI * 2;
    slot.health = createHealth(definition.maximumHealth);
    slot.spawnId = nextSpawnId++;
    slot.despawnPending = false;
    slot.mesh.visible = true;
    activeCount += 1;
    events.emit('enemySpawned', { enemyId: definition.id, spawnId: slot.spawnId });
  }

  function despawnOutOfView(camera: THREE.Camera, player: THREE.Vector3): void {
    camera.updateMatrixWorld();
    const projection = new THREE.Matrix4().multiplyMatrices(
      camera.projectionMatrix, camera.matrixWorldInverse,
    );
    const frustum = new THREE.Frustum().setFromProjectionMatrix(projection);
    for (const enemy of pool) {
      if (!enemy.mesh.visible || !enemy.despawnPending) continue;
      const distance = enemy.mesh.position.distanceTo(player);
      if (distance > ENEMY_CONFIG.despawnOutsideViewDistance
        && !frustum.intersectsObject(enemy.mesh)) deactivate(enemy);
    }
  }

  return {
    get activeCount(): number { return activeCount; },
    update(clock, playerPosition, camera): void {
      const canSpawn = ENEMY_DEFINITIONS.some(definition =>
        definition.spawnRules.allowedPhases.includes(clock.phase));
      if (canSpawn) {
        for (const enemy of pool) enemy.despawnPending = false;
        const slice = Math.floor(clock.secondsIntoDay / ENEMY_CONFIG.spawnIntervalSeconds);
        const key = clock.dayNumber + ':' + slice;
        if (key !== lastProcessedSlice) {
          lastProcessedSlice = key;
          spawn(clock, playerPosition);
        }
      } else {
        for (const enemy of pool) {
          if (enemy.mesh.visible) enemy.despawnPending = true;
        }
        despawnOutOfView(camera, playerPosition);
      }
    },
    dispose(): void {
      for (const enemy of pool) scene.remove(enemy.mesh);
      geometries.forEach(geometry => geometry.dispose());
      materials.forEach(material => material.dispose());
      pool.length = 0;
      activeCount = 0;
    },
  };
}
