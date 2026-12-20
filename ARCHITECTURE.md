# Architecture — Forest Survival Prototype

## Project foundation

- `package.json` — npm scripts and the Three.js, Vite, and TypeScript dependencies.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite build settings and the GitHub Pages repository base path.
- `tsconfig.json` — strict TypeScript compiler settings.
- `.github/workflows/deploy.yml` — builds the project and deploys `dist/` to GitHub Pages when `main` is updated.

## Milestone 1: playable terrain prototype

- `src/config.ts` — shared world seed, 1,000 m world size, 100 m chunk size, 32 terrain segments, spawn-clear radius, and object visibility distance.
- `src/noise.ts` — deterministic value-noise height sampler and forest-density sampler, both derived from the world seed.
- `src/terrain.ts` — creates 100 heightmap terrain chunks with vertex colors and computed normals.
- `src/player.ts` — low-poly placeholder character, camera-relative WASD/arrow movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and a smoothly interpolated third-person follow camera.
- `src/hud.ts` — FPS display updated twice per second and the configured world-seed display.
- `src/main.ts` — creates and connects the scene, terrain, world objects, player, camera, HUD, input handlers, render loop, and page cleanup including GPU geometry/material disposal.
- `src/style.css` — full-screen canvas, responsive FPS/seed HUD and control hint, and startup error styling.

## Milestone 2: seeded world objects

- `src/worldObjects.ts` — deterministic per-chunk placement of three stylized tree variants and low-poly rocks. Uses a seeded PRNG, noise-based tree density, slope rejection, and a clear spawn radius. Repeated trees and rocks use per-chunk `THREE.InstancedMesh` batches. Object chunks are hidden beyond the configured player-centered view distance.
- Harvesting, inventory, and harvest prompts are not implemented yet. They are reserved for the next Milestone 2 replies.
