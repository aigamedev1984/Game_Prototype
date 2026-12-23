import * as THREE from 'three';
import './style.css';
import { createBerryBushes } from './bushes';
import { createBuildMode } from './buildMode';
import { createThirdPersonCamera } from './camera';
import { createGameClock } from './clock';
import { GAME_CONFIG } from './config';
import { createDeathScreen } from './death-screen';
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
    const list = Array.isArray(mesh.material) ? mesh.material : [mesh.material];
    list.forEach((material) => materials.add(material));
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
    const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.setSize(window.innerWidth, window.innerHeight);
    mount.appendChild(renderer.domElement);

    const lighting = createDayNightLighting(scene);
    const gameClock = createGameClock(GAME_CONFIG.dayLengthSeconds);
    const worldObjects = createWorldObjects();
    scene.add(worldObjects.group);
    const bushes = createBerryBushes();
    scene.add(bushes.group);
    const player = createPlayer();
    scene.add(player.object);
    worldObjects.updateVisibility(player.object.position);
    bushes.updateVisibility(player.object.position);

    const inventory = createInventory(20);
    const stats = createPlayerStats(GAME_CONFIG.hungerDrainPerSecond,
      GAME_CONFIG.starvationHealthDrainPerSecond, GAME_CONFIG.nightColdHealthDrainPerSecond);
    const cameraController = createThirdPersonCamera(camera, renderer.domElement);
    const hud = createHud(mount, GAME_CONFIG.worldSeed, inventory.stackLimit);
    const deathScreen = createDeathScreen(mount, () => window.location.reload());
    const terrain = createTerrain();
    scene.add(terrain);
    const buildMode = createBuildMode(scene, inventory,
      (x, z, radius) => worldObjects.isBuildBlocked(x, z, radius));
    // Temporary QA structure: remove after shelter protection is verified.
    const testShelterCenter = player.object.position.clone().add(
      new THREE.Vector3(0, 0, -GAME_CONFIG.buildGridSize * 2.5));
    if (!buildMode.addTemporaryTestShelter(testShelterCenter)) {
      console.warn('Temporary shelter test setup could not be created.');
    }
    const hint = document.createElement('div');
    hint.className = 'game-controls';
    hint.textContent = 'WASD move · E harvest · F eat · B build · Click to capture mouse · Esc release';
    mount.appendChild(hint);

    let isDead = false;
    const keys = new Set<string>();
    const movementKeys = new Set(['KeyW', 'KeyA', 'KeyS', 'KeyD',
      'ArrowUp', 'ArrowLeft', 'ArrowDown', 'ArrowRight']);
    const handleKeyDown = (event: KeyboardEvent): void => {
      if (isDead) { event.preventDefault(); return; }
      if (buildMode.handleKeyDown(event, (message) => hud.showMessage(message))) return;
      if (event.code === 'KeyE') {
        event.preventDefault();
        if (event.repeat) return;
        const bushTarget = bushes.getNearest(player.object.position);
        const objectTarget = worldObjects.getNearestHarvestable(player.object.position);
        if (bushTarget && (!objectTarget || bushTarget.distance <= objectTarget.distance)) {
          const result = bushes.harvestNearest(player.object.position,
            (amount) => inventory.add('berries', amount));
          if (result?.inventoryFull) {
            hud.showMessage('Berry inventory full (' + inventory.getCount('berries')
              + '/' + inventory.stackLimit + ').');
          } else if (result) {
            hud.showMessage('+ ' + result.amount + ' berries');
          }
          return;
        }
        const result = worldObjects.harvestNearest(player.object.position,
          (resource) => inventory.add(resource));
        if (!result) return;
        if (result.inventoryFull) {
          const name = result.resource === 'wood' ? 'Wood' : 'Stone';
          hud.showMessage(name + ' full (' + inventory.getCount(result.resource)
            + '/' + inventory.stackLimit + ').');
        } else if (result.removed) {
          hud.showMessage('+1 ' + (result.resource === 'wood' ? 'Wood' : 'Stone'));
        } else {
          hud.showMessage((result.kind === 'tree' ? 'Tree' : 'Rock') + ' hit · '
            + (3 - result.hitsRemaining) + '/3');
        }
        return;
      }
      if (event.code === 'KeyF') {
        event.preventDefault();
        if (event.repeat) return;
        if (inventory.getCount('berries') < 1) {
          hud.showMessage('No berries to eat. Harvest a berry bush first.');
          return;
        }
        if (inventory.remove('berries')) {
          const restored = stats.restoreHunger(GAME_CONFIG.berryHungerRestore);
          hud.showMessage('Ate 1 berry · hunger +' + GAME_CONFIG.berryHungerRestore
            + ' (' + Math.round(restored.hunger) + '/100)');
        }
        return;
      }
      if (movementKeys.has(event.code)) { event.preventDefault(); keys.add(event.code); }
    };
    const handleKeyUp = (event: KeyboardEvent): void => { keys.delete(event.code); };
    const clearKeys = (): void => keys.clear();
    const handleVisibilityChange = (): void => { if (document.hidden) clearKeys(); };
    const resize = (): void => {
      camera.aspect = window.innerWidth / window.innerHeight;
      camera.updateProjectionMatrix();
      renderer.setSize(window.innerWidth, window.innerHeight);
    };
    buildMode.attachInput(renderer.domElement, camera, terrain, (message) => hud.showMessage(message), () => isDead,
      (active) => {
        cameraController.setPointerLockEnabled(!active);
        document.body.classList.toggle('build-mode', active);
      });
    window.addEventListener('keydown', handleKeyDown);
    window.addEventListener('keyup', handleKeyUp);
    window.addEventListener('blur', clearKeys);
    document.addEventListener('visibilitychange', handleVisibilityChange);
    window.addEventListener('resize', resize);

    let animationFrame = 0;
    let previousTime = 0;
    const render = (time: number): void => {
      const elapsed = previousTime === 0 ? 0 : Math.max(0, (time - previousTime) / 1000);
      const delta = Math.min(elapsed, 0.05);
      previousTime = time;
      const clockState = gameClock.update(time);
      const statsState = stats.update(elapsed,
        clockState.phase === 'night' && !buildMode.isInShelter(player.object.position));
      if (!isDead && statsState.health <= 0) {
        isDead = true;
        keys.clear();
        deathScreen.show();
      }
      lighting.update(clockState.progress);
      if (!isDead) player.update(delta, keys, cameraController.yaw);
      if (!isDead) buildMode.update(player.object);
      worldObjects.updateVisibility(player.object.position);
      bushes.updateVisibility(player.object.position);
      cameraController.update(player.object, delta);
      const objectTarget = worldObjects.getNearestHarvestable(player.object.position);
      const bushTarget = bushes.getNearest(player.object.position);
      const target = bushTarget && (!objectTarget || bushTarget.distance <= objectTarget.distance)
        ? bushTarget : objectTarget;
      hud.update(time, inventory.getCount('wood'), inventory.getCount('stone'),
        inventory.getCount('berries'), target, statsState, clockState);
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
      buildMode.dispose();
      window.removeEventListener('keyup', handleKeyUp);
      window.removeEventListener('blur', clearKeys);
      document.removeEventListener('visibilitychange', handleVisibilityChange);
      window.removeEventListener('resize', resize);
      window.removeEventListener('pagehide', cleanup);
      cameraController.dispose();
      hud.dispose();
      deathScreen.dispose();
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
