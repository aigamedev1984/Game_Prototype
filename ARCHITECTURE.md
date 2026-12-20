# Architecture — Forest Survival Prototype

## Part 1: project foundation

- `package.json` — npm scripts and the Three.js, Vite, and TypeScript dependencies.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite build settings and the GitHub Pages repository base path.
- `tsconfig.json` — strict TypeScript compiler settings.
- `src/config.ts` — shared game configuration; the world seed is `24681357`.
- `src/main.ts` — creates the Three.js scene, camera, renderer, basic lights, resize handling, and render loop.
- `src/style.css` — full-window canvas layout and startup error styling.
- `.github/workflows/deploy.yml` — builds the project and deploys `dist/` to GitHub Pages when `main` is updated.

## Planned milestone modules

- `src/noise.ts` — deterministic seeded noise helpers (Part 2).
- `src/terrain.ts` — chunked heightmap terrain generation (Part 2).
- `src/player.ts` — placeholder character and keyboard movement (Part 3).
- `src/camera.ts` — third-person mouse camera (Part 3).
- `src/hud.ts` — FPS and seed display (Part 4).
