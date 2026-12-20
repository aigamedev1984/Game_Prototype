import * as THREE from 'three';
import './style.css';

function startGame(): void {
  const mount = document.querySelector<HTMLDivElement>('#app');
  if (!mount) throw new Error('Game startup failed: #app mount element was not found.');

  try {
    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x9bb8a5);
    const camera = new THREE.PerspectiveCamera(60, 1, 0.1, 1000);
    camera.position.set(0, 3, 8);

    const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.setSize(window.innerWidth, window.innerHeight);
    mount.appendChild(renderer.domElement);

    scene.add(new THREE.HemisphereLight(0xe4f1e8, 0x52634f, 1.4));
    const sun = new THREE.DirectionalLight(0xffedcf, 1.2);
    sun.position.set(-30, 60, 25);
    scene.add(sun);

    const resize = (): void => {
      camera.aspect = window.innerWidth / window.innerHeight;
      camera.updateProjectionMatrix();
      renderer.setSize(window.innerWidth, window.innerHeight);
    };
    window.addEventListener('resize', resize);

    const render = (): void => {
      renderer.render(scene, camera);
      requestAnimationFrame(render);
    };
    render();
  } catch (error) {
    console.error('Game startup failed. Check that this browser supports WebGL 2.', error);
    mount.innerHTML = '<p class="startup-error">Unable to start the 3D scene. Please enable hardware acceleration and reload.</p>';
  }
}

startGame();
