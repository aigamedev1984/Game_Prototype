import * as THREE from 'three';
import './style.css';
import { createThirdPersonCamera } from './camera';
import { GAME_CONFIG } from './config';
import { createHud } from './hud';
import { createInventory } from './inventory';
import { createPlayer } from './player';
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
    const skyColor = new THREE.Color(0x9bb8a5);
    scene.background = skyColor;
    scene.fog = new THREE.Fog(skyColor, 380, 1100);

    const camera = new THREE.PerspectiveCamera(60, 1, 0.1, 1800);
    const renderer = new THREE.WebGLRenderer({
      antialias: true,
      powerPreference: 'high-performance',
    });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.setSize(window.innerWidth, window.innerHeight);
    mount.appendChild(renderer.domElement);

    scene.add(new THREE.HemisphereLight(0xe4f1e8, 0x52634f, 1.5));
    const sun = new THREE.DirectionalLight(0xffedcf, 1.35);
    sun.position.set(-300, 500, 250);
    scene.add(sun);

    scene.add(createTerrain());
    const worldObjects = createWorldObjects();
    scene.add(worldObjects.group);

    const player = createPlayer();
    scene.add(player.object);
    worldObjects.updateVisibility(player.object.position);

    const inventory = createInventory(20);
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
          const resourceName = result.resource === 'wood' ? 'Wood' : 'Stone';
          hud.showMessage(resourceName + ' full (' + inventory.getCount(result.resource)
            + '/' + inventory.stackLimit + ').');
        } else if (result.removed) {
          const resourceName = result.resource === 'wood' ? 'Wood' : 'Stone';
          hud.showMessage('+1 ' + resourceName);
        } else {
          const objectName = result.kind === 'tree' ? 'Tree' : 'Rock';
          hud.showMessage(objectName + ' hit · ' + (3 - result.hitsRemaining) + '/3');
        }
        return;
      }

      if (movementKeys.has(event.code)) {
        event.preventDefault();
        keys.add(event.code);
      }
    };
    const handleKeyUp = (event: KeyboardEvent): void => {
      keys.delete(event.code);
    };
    const clearKeys = (): void => keys.clear();
    const handleVisibilityChange = (): void => {
      if (document.hidden) clearKeys();
    };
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
      const delta = previousTime === 0 ? 0 : Math.min((time - previousTime) / 1000, 0.05);
      previousTime = time;
      player.update(delta, keys, cameraController.yaw);
      worldObjects.updateVisibility(player.object.position);
      cameraController.update(player.object, delta);

      const target = worldObjects.getNearestHarvestable(player.object.position);
      hud.update(
        time,
        inventory.getCount('wood'),
        inventory.getCount('stone'),
        target,
      );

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
