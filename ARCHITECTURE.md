# Architecture — Forest Survival Prototype

## Part 1: project foundation

- `package.json` — npm scripts and the Three.js, Vite, and TypeScript dependencies.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite build settings and the GitHub Pages repository base path.
- `tsconfig.json` — strict TypeScript compiler settings.
- `.github/workflows/deploy.yml` — builds the project and deploys `dist/` to GitHub Pages when `main` is updated.

## Part 2: procedural terrain

- `src/config.ts` — world seed, 1,000 m world size, 100 m chunk size, and terrain mesh resolution.
- `src/noise.ts` — deterministic seeded value-noise sampler combining broad hills and surface detail.
- `src/terrain.ts` — creates 100 terrain chunks with shared height sampling, vertex colors, and computed normals.

## Part 3: player and camera

- `src/player.ts` — simple low-poly placeholder character, camera-relative WASD/arrow movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and a smoothly interpolated third-person follow camera.

## Part 4: HUD and cleanup

- `src/hud.ts` — FPS display updated twice per second and the configured world-seed display.
- `src/main.ts` — creates and connects the scene, terrain, player, camera, HUD, input handlers, render loop, and idempotent page cleanup including GPU geometry/material disposal.
- `src/style.css` — full-screen canvas, responsive HUD and control hint, and startup error styling.
