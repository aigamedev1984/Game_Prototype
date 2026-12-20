import * as THREE from 'three';

export interface ThirdPersonCamera {
  readonly yaw: number;
  update(target: THREE.Object3D, delta: number): void;
  dispose(): void;
}

export function createThirdPersonCamera(
  camera: THREE.PerspectiveCamera,
  inputElement: HTMLElement,
): ThirdPersonCamera {
  let yaw = 0;
  let pitch = 0.32;
  const distance = 8.5;
  let initialized = false;

  const requestMouseLock = (): void => {
    if (document.pointerLockElement !== inputElement) {
      inputElement.requestPointerLock();
    }
  };

  const handleMouseMove = (event: MouseEvent): void => {
    if (document.pointerLockElement !== inputElement) return;
    yaw += event.movementX * 0.0025;
    pitch = THREE.MathUtils.clamp(pitch + event.movementY * 0.002, 0.12, 1.05);
  };

  inputElement.addEventListener('click', requestMouseLock);
  document.addEventListener('mousemove', handleMouseMove);

  return {
    get yaw(): number { return yaw; },

    update(target, delta): void {
      const focus = target.position.clone();
      focus.y += 1.35;
      const horizontal = Math.cos(pitch) * distance;
      const desired = new THREE.Vector3(
        focus.x + Math.sin(yaw) * horizontal,
        focus.y + Math.sin(pitch) * distance,
        focus.z + Math.cos(yaw) * horizontal,
      );

      if (!initialized) {
        camera.position.copy(desired);
        initialized = true;
      } else {
        camera.position.lerp(desired, 1 - Math.exp(-10 * delta));
      }
      camera.lookAt(focus);
    },

    dispose(): void {
      inputElement.removeEventListener('click', requestMouseLock);
      document.removeEventListener('mousemove', handleMouseMove);
      if (document.pointerLockElement === inputElement) document.exitPointerLock();
    },
  };
}
