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
- `src/main.ts` — initializes the scene, terrain, player, camera, keyboard input, resize handling, render loop, and page cleanup.
- `src/style.css` — full-screen canvas, control hint, and startup error styling.

## Planned milestone modules

- `src/hud.ts` — FPS and world-seed display (Part 4).
