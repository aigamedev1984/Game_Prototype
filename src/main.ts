import * as THREE from 'three';
import './style.css';
import { createBerryBushes } from './bushes';
import { createBuildMode } from './buildMode';
import { createDebugOverlay } from './debugOverlay';
import { createEventBus, type GameEvents } from './events';
import { createEnemySystem } from './enemySystem';
import { createFixedStepLoop } from './fixedStepLoop';
import { createGameInput } from './gameInput';
import { createGameSimulation } from './gameSimulation';
import { createThirdPersonCamera } from './camera';
import { createGameClock } from './clock';
import { GAME_CONFIG } from './config';
import { PERFORMANCE_CONFIG } from './config/performance';
import { createDeathScreen } from './death-screen';
import { connectHudEvents, createHud } from './hud';
import { createInventory } from './inventory';
import { createDayNightLighting } from './lighting';
import { createPlayer } from './player';
import { createPlayerStats } from './stats';
import { createTerrain } from './terrain';
import { createWorldObjects } from './worldObjects';

function disposeScene(scene: THREE.Scene): void {
  const geometries = new Set<THREE.BufferGeometry>();
  const materials = new Set<THREE.Material>();
  scene.traverse(object => {
    const mesh = object as THREE.Mesh;
    if (!mesh.isMesh) return;
    geometries.add(mesh.geometry);
    const list = Array.isArray(mesh.material) ? mesh.material : [mesh.material];
    list.forEach(material => materials.add(material));
  });
  geometries.forEach(geometry => geometry.dispose());
  materials.forEach(material => material.dispose());
}

function startGame(): void {
  const mount = document.querySelector<HTMLDivElement>('#app');
  if (!mount) throw new Error('Game startup failed: #app mount element was not found.');
  try {
    const events = createEventBus<GameEvents>();
    const fixedLoop = createFixedStepLoop();
    const state = { isDead: false, isResting: false };
    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(60, 1, 0.1, 1800);
    const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.setSize(window.innerWidth, window.innerHeight);
    mount.appendChild(renderer.domElement);

    const lighting = createDayNightLighting(scene);
    const enemies = createEnemySystem(scene, events);
    const clock = createGameClock(GAME_CONFIG.dayLengthSeconds);
    const worldObjects = createWorldObjects();
    scene.add(worldObjects.group);
    const bushes = createBerryBushes();
    scene.add(bushes.group);
    const player = createPlayer();
    scene.add(player.object);
    const inventory = createInventory(20);
    const stats = createPlayerStats(GAME_CONFIG.hungerDrainPerSecond,
      GAME_CONFIG.starvationHealthDrainPerSecond, GAME_CONFIG.nightColdHealthDrainPerSecond,
      GAME_CONFIG.restHealthRestorePerSecond);
    const cameraController = createThirdPersonCamera(camera, renderer.domElement);
    const hud = createHud(mount, GAME_CONFIG.worldSeed, inventory.stackLimit);
    const disconnectHudEvents = connectHudEvents(hud, events);
    const deathScreen = createDeathScreen(mount, () => window.location.reload());
    const disconnectDeathEvents = events.on('playerDied', () => deathScreen.show());
    const debugOverlay = createDebugOverlay(mount);
    const notify = (message: string): void => events.emit('messageRequested', { message });

    const terrain = createTerrain();
    scene.add(terrain);
    const buildMode = createBuildMode(scene, inventory,
      (x, z, radius) => worldObjects.isBuildBlocked(x, z, radius));
    const shelterCenter = player.object.position.clone().add(
      new THREE.Vector3(0, 0, -GAME_CONFIG.buildGridSize * 2.5));
    if (!buildMode.addStarterShelter(shelterCenter)) {
      console.warn('[Build] Starter shelter could not be created.');
    }

    const hint = document.createElement('div');
    hint.className = 'game-controls';
    hint.textContent = 'WASD move · E harvest · F eat · B build · Press Z to start/stop resting in a shelter · Click to capture mouse · Esc release';
    mount.appendChild(hint);

    buildMode.attachInput(renderer.domElement, camera, terrain, notify, () => state.isDead,
      active => {
        cameraController.setPointerLockEnabled(!active);
        document.body.classList.toggle('build-mode', active);
      });
    const input = createGameInput({
      state, player, buildMode, inventory, stats, bushes, worldObjects, debugOverlay, notify,
    });
    const simulation = createGameSimulation({
      state, player, buildMode, stats, clock, keys: input.keys,
      cameraYaw: () => cameraController.yaw, events, notify,
    });
    input.attach();

    const resize = (): void => {
      camera.aspect = window.innerWidth / window.innerHeight;
      camera.updateProjectionMatrix();
      renderer.setSize(window.innerWidth, window.innerHeight);
    };
    window.addEventListener('resize', resize);

    let animationFrame = 0;
    let previousTime = 0;
    let simulationErrorLogged = false;
    const render = (time: number): void => {
      const elapsed = previousTime === 0 ? 0 : Math.max(0, (time - previousTime) / 1000);
      previousTime = time;
      const frameDelta = Math.min(elapsed, PERFORMANCE_CONFIG.maxFrameDeltaSeconds);
      const step = fixedLoop.advance(frameDelta, delta => {
        simulation.update(delta);
        if (!state.isDead) enemies.update(simulation.clockState, player.object.position, camera);
      }, error => {
        if (!simulationErrorLogged) {
          console.error('[Simulation] A fixed update failed. The render loop will continue.', error);
          simulationErrorLogged = true;
        }
      });

      lighting.update(simulation.clockState.progress);
      if (!state.isDead) buildMode.update(player.object);
      worldObjects.updateVisibility(player.object.position);
      bushes.updateVisibility(player.object.position);
      cameraController.update(player.object, Math.min(frameDelta, 0.05));
      const objectTarget = worldObjects.getNearestHarvestable(player.object.position);
      const bushTarget = bushes.getNearest(player.object.position);
      const target = bushTarget && (!objectTarget || bushTarget.distance <= objectTarget.distance)
        ? bushTarget : objectTarget;
      hud.update(time, inventory.getCount('wood'), inventory.getCount('stone'),
        inventory.getCount('berries'), target, simulation.statsState, simulation.clockState,
        state.isResting, simulation.sheltered);
      renderer.render(scene, camera);
      debugOverlay.update(time, enemies.activeCount, renderer.info.render.calls, step.updateMilliseconds);
      animationFrame = window.requestAnimationFrame(render);
    };
    animationFrame = window.requestAnimationFrame(render);

    let cleanedUp = false;
    const cleanup = (): void => {
      if (cleanedUp) return;
      cleanedUp = true;
      window.cancelAnimationFrame(animationFrame);
      window.removeEventListener('resize', resize);
      window.removeEventListener('pagehide', cleanup);
      input.dispose();
      buildMode.dispose();
      enemies.dispose();
      cameraController.dispose();
      disconnectHudEvents();
      disconnectDeathEvents();
      events.clear();
      debugOverlay.dispose();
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
