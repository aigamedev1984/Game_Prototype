import * as THREE from 'three';
import './style.css';
import { createThirdPersonCamera } from './camera';
import { createGameClock } from './clock';
import { GAME_CONFIG } from './config';
import { createHud } from './hud';
import { createInventory } from './inventory';
import { createDayNightLighting } from './lighting';
import { createPlayer } from './player';
import { createPlayerStats } from './stats';
import { createTerrain } from './terrain';
import { createWorldObjects } from './worldObjects';

function disposeScene(scene: THREE.Scene): void {
  const geometries = new Set<THREE.BufferGeometry>();
  const materials = new Set<THREE.Material>();

  scene.traverse((object) => {
    const mesh = object as THREE.Mesh;
    if (!mesh.isMesh) return;
    geometries.add(mesh.geometry);
    const meshMaterials = Array.isArray(mesh.material) ? mesh.material : [mesh.material];
    meshMaterials.forEach((material) => materials.add(material));
  });

  geometries.forEach((geometry) => geometry.dispose());
  materials.forEach((material) => material.dispose());
}

function startGame(): void {
  const mount = document.querySelector<HTMLDivElement>('#app');
  if (!mount) throw new Error('Game startup failed: #app mount element was not found.');

  try {
    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(60, 1, 0.1, 1800);
    const renderer = new THREE.WebGLRenderer({
      antialias: true,
      powerPreference: 'high-performance',
    });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.setSize(window.innerWidth, window.innerHeight);
    mount.appendChild(renderer.domElement);

    const lighting = createDayNightLighting(scene);
    const gameClock = createGameClock(GAME_CONFIG.dayLengthSeconds);

    scene.add(createTerrain());
    const worldObjects = createWorldObjects();
    scene.add(worldObjects.group);

    const player = createPlayer();
    scene.add(player.object);
    worldObjects.updateVisibility(player.object.position);

    const inventory = createInventory(20);
    const stats = createPlayerStats(
      GAME_CONFIG.hungerDrainPerSecond,
      GAME_CONFIG.starvationHealthDrainPerSecond,
    );
    const cameraController = createThirdPersonCamera(camera, renderer.domElement);
    const hud = createHud(mount, GAME_CONFIG.worldSeed, inventory.stackLimit);

    const hint = document.createElement('div');
    hint.className = 'game-controls';
    hint.textContent = 'WASD move · E harvest · Click to capture mouse · Esc release';
    mount.appendChild(hint);

    const keys = new Set<string>();
    const movementKeys = new Set([
      'KeyW', 'KeyA', 'KeyS', 'KeyD',
      'ArrowUp', 'ArrowLeft', 'ArrowDown', 'ArrowRight',
    ]);
    const handleKeyDown = (event: KeyboardEvent): void => {
      if (event.code === 'KeyE') {
        event.preventDefault();
        if (event.repeat) return;
        const result = worldObjects.harvestNearest(
          player.object.position,
          (resource) => inventory.add(resource),
        );
        if (!result) return;
        if (result.inventoryFull) {
          const name = result.resource === 'wood' ? 'Wood' : 'Stone';
          hud.showMessage(name + ' full (' + inventory.getCount(result.resource)
            + '/' + inventory.stackLimit + ').');
        } else if (result.removed) {
          hud.showMessage('+1 ' + (result.resource === 'wood' ? 'Wood' : 'Stone'));
        } else {
          const name = result.kind === 'tree' ? 'Tree' : 'Rock';
          hud.showMessage(name + ' hit · ' + (3 - result.hitsRemaining) + '/3');
        }
        return;
      }
      if (movementKeys.has(event.code)) {
        event.preventDefault();
        keys.add(event.code);
      }
    };
    const handleKeyUp = (event: KeyboardEvent): void => { keys.delete(event.code); };
    const clearKeys = (): void => keys.clear();
    const handleVisibilityChange = (): void => { if (document.hidden) clearKeys(); };
    const resize = (): void => {
      camera.aspect = window.innerWidth / window.innerHeight;
      camera.updateProjectionMatrix();
      renderer.setSize(window.innerWidth, window.innerHeight);
    };

    window.addEventListener('keydown', handleKeyDown);
    window.addEventListener('keyup', handleKeyUp);
    window.addEventListener('blur', clearKeys);
    document.addEventListener('visibilitychange', handleVisibilityChange);
    window.addEventListener('resize', resize);

    let animationFrame = 0;
    let previousTime = 0;
    const render = (time: number): void => {
      const elapsedSeconds = previousTime === 0 ? 0 : Math.max(0, (time - previousTime) / 1000);
      const delta = Math.min(elapsedSeconds, 0.05);
      previousTime = time;
      const clockState = gameClock.update(time);
      const statsState = stats.update(elapsedSeconds);
      lighting.update(clockState.progress);
      player.update(delta, keys, cameraController.yaw);
      worldObjects.updateVisibility(player.object.position);
      cameraController.update(player.object, delta);

      const target = worldObjects.getNearestHarvestable(player.object.position);
      hud.update(time, inventory.getCount('wood'), inventory.getCount('stone'), target, statsState, clockState);
      renderer.render(scene, camera);
      animationFrame = window.requestAnimationFrame(render);
    };
    animationFrame = window.requestAnimationFrame(render);

    let cleanedUp = false;
    const cleanup = (): void => {
      if (cleanedUp) return;
      cleanedUp = true;
      window.cancelAnimationFrame(animationFrame);
      window.removeEventListener('keydown', handleKeyDown);
      window.removeEventListener('keyup', handleKeyUp);
      window.removeEventListener('blur', clearKeys);
      document.removeEventListener('visibilitychange', handleVisibilityChange);
      window.removeEventListener('resize', resize);
      window.removeEventListener('pagehide', cleanup);
      cameraController.dispose();
      hud.dispose();
      hint.remove();
      disposeScene(scene);
      renderer.dispose();
      renderer.domElement.remove();
    };
    window.addEventListener('pagehide', cleanup, { once: true });
  } catch (error) {
    console.error('Game startup failed. Check that this browser supports WebGL 2.', error);
    mount.innerHTML = '<p class="startup-error">Unable to start the 3D scene. Please enable hardware acceleration and reload.</p>';
  }
}

startGame();
