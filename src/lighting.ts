import * as THREE from 'three';

interface LightingFrame {
  at: number;
  sky: number;
  fog: number;
  hemiSky: number;
  hemiGround: number;
  sun: number;
  hemiPower: number;
  sunPower: number;
}

const FRAMES: LightingFrame[] = [
  { at: 0, sky: 0x4b526d, fog: 0x4b526d, hemiSky: 0x9b9bb7, hemiGround: 0x282d3a, sun: 0xffa66b, hemiPower: 0.45, sunPower: 0.25 },
  { at: 0.2, sky: 0x9bb8a5, fog: 0x9bb8a5, hemiSky: 0xe4f1e8, hemiGround: 0x52634f, sun: 0xffedcf, hemiPower: 1.5, sunPower: 1.35 },
  { at: 0.55, sky: 0xb87962, fog: 0xb87962, hemiSky: 0xe4a98c, hemiGround: 0x493b43, sun: 0xff9363, hemiPower: 0.65, sunPower: 0.45 },
  { at: 0.7, sky: 0x101a2b, fog: 0x101a2b, hemiSky: 0x526784, hemiGround: 0x111923, sun: 0x8aa8df, hemiPower: 0.18, sunPower: 0.08 },
  { at: 1, sky: 0x4b526d, fog: 0x4b526d, hemiSky: 0x9b9bb7, hemiGround: 0x282d3a, sun: 0xffa66b, hemiPower: 0.45, sunPower: 0.25 },
];

function smoothStep(value: number): number {
  return value * value * (3 - 2 * value);
}

export function createDayNightLighting(scene: THREE.Scene) {
  const sky = new THREE.Color();
  const fog = new THREE.Color();
  const hemiSky = new THREE.Color();
  const hemiGround = new THREE.Color();
  const sunColor = new THREE.Color();

  const hemisphere = new THREE.HemisphereLight(0xffffff, 0x444444, 1);
  const sun = new THREE.DirectionalLight(0xffffff, 1);
  sun.position.set(-300, 500, 250);
  scene.add(hemisphere, sun);

  const fogEffect = new THREE.Fog(0xffffff, 380, 1100);
  scene.fog = fogEffect;
  scene.background = new THREE.Color(0xffffff);

  function update(progress: number): void {
    const time = THREE.MathUtils.euclideanModulo(progress, 1);
    let index = 0;
    while (index < FRAMES.length - 2 && time > FRAMES[index + 1].at) index++;

    const from = FRAMES[index];
    const to = FRAMES[index + 1];
    const span = to.at - from.at;
    const amount = smoothStep(span > 0 ? (time - from.at) / span : 0);

    sky.setHex(from.sky).lerp(new THREE.Color(to.sky), amount);
    fog.setHex(from.fog).lerp(new THREE.Color(to.fog), amount);
    hemiSky.setHex(from.hemiSky).lerp(new THREE.Color(to.hemiSky), amount);
    hemiGround.setHex(from.hemiGround).lerp(new THREE.Color(to.hemiGround), amount);
    sunColor.setHex(from.sun).lerp(new THREE.Color(to.sun), amount);

    (scene.background as THREE.Color).copy(sky);
    fogEffect.color.copy(fog);
    hemisphere.color.copy(hemiSky);
    hemisphere.groundColor.copy(hemiGround);
    hemisphere.intensity = THREE.MathUtils.lerp(from.hemiPower, to.hemiPower, amount);
    sun.color.copy(sunColor);
    sun.intensity = THREE.MathUtils.lerp(from.sunPower, to.sunPower, amount);
  }

  update(0);
  return { update };
}
