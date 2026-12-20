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
- `src/main.ts` — initializes the Three.js scene, atmospheric fog, lighting, terrain, resize handling, and render loop.

## Planned milestone modules

- `src/player.ts` — placeholder character and keyboard movement (Part 3).
- `src/camera.ts` — third-person mouse camera (Part 3).
- `src/hud.ts` — FPS and seed display (Part 4).
