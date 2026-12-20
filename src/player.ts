import * as THREE from 'three';
import { GAME_CONFIG } from './config';
import { createHeightSampler } from './noise';

export interface PlayerController {
  object: THREE.Group;
  update(delta: number, keys: ReadonlySet<string>, cameraYaw: number): void;
}

export function createPlayer(): PlayerController {
  const object = new THREE.Group();
  const sampleHeight = createHeightSampler(GAME_CONFIG.worldSeed);
  const bodyMaterial = new THREE.MeshStandardMaterial({ color: 0x435b43, roughness: 0.9 });
  const trimMaterial = new THREE.MeshStandardMaterial({ color: 0xb18a59, roughness: 0.85 });
  const skinMaterial = new THREE.MeshStandardMaterial({ color: 0xc99d78, roughness: 0.9 });

  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.43, 0.9, 4, 8), bodyMaterial);
  torso.position.y = 1.05;
  object.add(torso);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.32, 12, 10), skinMaterial);
  head.position.set(0, 1.9, 0);
  object.add(head);

  const face = new THREE.MeshStandardMaterial({ color: 0x302a24, roughness: 1 });
  for (const eyeX of [-0.12, 0.12]) {
    const eye = new THREE.Mesh(new THREE.SphereGeometry(0.035, 8, 6), face);
    eye.position.set(eyeX, 1.94, -0.29);
    object.add(eye);
  }

  for (const side of [-1, 1]) {
    const arm = new THREE.Mesh(new THREE.CapsuleGeometry(0.13, 0.62, 3, 6), bodyMaterial);
    arm.position.set(side * 0.52, 1.08, 0);
    arm.rotation.z = side * -0.12;
    object.add(arm);

    const leg = new THREE.Mesh(new THREE.CapsuleGeometry(0.16, 0.46, 3, 6), trimMaterial);
    leg.position.set(side * 0.2, 0.34, 0);
    object.add(leg);
  }

  object.position.set(0, sampleHeight(0, 0), 0);

  return {
    object,
    update(delta, keys, cameraYaw): void {
      const forward = Number(keys.has('KeyW') || keys.has('ArrowUp'))
        - Number(keys.has('KeyS') || keys.has('ArrowDown'));
      const right = Number(keys.has('KeyD') || keys.has('ArrowRight'))
        - Number(keys.has('KeyA') || keys.has('ArrowLeft'));
      const length = Math.hypot(forward, right);

      if (length > 0) {
        const forwardX = -Math.sin(cameraYaw);
        const forwardZ = -Math.cos(cameraYaw);
        const rightX = Math.cos(cameraYaw);
        const rightZ = -Math.sin(cameraYaw);
        const directionX = (forwardX * forward + rightX * right) / length;
        const directionZ = (forwardZ * forward + rightZ * right) / length;
        const speed = 8.5;
        const edge = GAME_CONFIG.worldSize / 2 - 1.5;

        object.position.x = THREE.MathUtils.clamp(
          object.position.x + directionX * speed * delta, -edge, edge,
        );
        object.position.z = THREE.MathUtils.clamp(
          object.position.z + directionZ * speed * delta, -edge, edge,
        );
        const desiredRotation = Math.atan2(-directionX, -directionZ);
        object.rotation.y = THREE.MathUtils.damp(object.rotation.y, desiredRotation, 12, delta);
      }

      object.position.y = sampleHeight(object.position.x, object.position.z);
    },
  };
}
