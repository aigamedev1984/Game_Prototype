import * as THREE from 'three';

export interface ThirdPersonCamera {
  readonly yaw: number;
  setPointerLockEnabled(enabled: boolean): void;
  update(target: THREE.Object3D, delta: number): void;
  dispose(): void;
}

export function createThirdPersonCamera(
  camera: THREE.PerspectiveCamera, inputElement: HTMLElement,
): ThirdPersonCamera {
  let yaw = 0, pitch = 0.32, pointerLockEnabled = true, initialized = false;
  const distance = 8.5;
  const focus = new THREE.Vector3(), desired = new THREE.Vector3();
  const requestMouseLock = (): void => {
    if (pointerLockEnabled && document.pointerLockElement !== inputElement) inputElement.requestPointerLock();
  };
  const handleMouseMove = (event: MouseEvent): void => {
    if (document.pointerLockElement !== inputElement || !pointerLockEnabled) return;
    yaw += event.movementX * 0.0025;
    pitch = THREE.MathUtils.clamp(pitch + event.movementY * 0.002, 0.12, 1.05);
  };
  inputElement.addEventListener('click', requestMouseLock);
  document.addEventListener('mousemove', handleMouseMove);
  return {
    get yaw(): number { return yaw; },
    setPointerLockEnabled(enabled): void {
      pointerLockEnabled = enabled;
      if (!enabled && document.pointerLockElement === inputElement) document.exitPointerLock();
    },
    update(target, delta): void {
      focus.copy(target.position); focus.y += 1.35;
      const horizontal = Math.cos(pitch) * distance;
      desired.set(focus.x + Math.sin(yaw) * horizontal,
        focus.y + Math.sin(pitch) * distance, focus.z + Math.cos(yaw) * horizontal);
      if (!initialized) { camera.position.copy(desired); initialized = true; }
      else camera.position.lerp(desired, 1 - Math.exp(-10 * delta));
      camera.lookAt(focus);
    },
    dispose(): void {
      inputElement.removeEventListener('click', requestMouseLock);
      document.removeEventListener('mousemove', handleMouseMove);
      if (document.pointerLockElement === inputElement) document.exitPointerLock();
    },
  };
}
