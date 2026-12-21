# Architecture — Forest Survival Prototype

## Project foundation
- `package.json` — npm scripts and Three.js, Vite, and TypeScript dependencies; `npm run build` runs the production build check.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite production settings, including the `/Game_Prototype/` GitHub Pages base path.
- `tsconfig.json` — strict TypeScript compiler settings.
- `.github/workflows/deploy.yml` — GitHub Actions workflow that builds and deploys `dist/` to GitHub Pages on pushes to `main`.

## Runtime modules
- `src/config.ts` — shared world settings, survival tuning, berry values, and build grid/preview/capacity/floor dimensions.
- `src/noise.ts` — deterministic value-noise samplers for terrain height and forest density.
- `src/terrain.ts` — terrain chunks with sampled heights, vertex colours, and computed normals.
- `src/worldObjects.ts` — deterministic per-chunk tree and rock placement with instancing; trees and rocks take three E presses to harvest.
- `src/bushes.ts` — deterministic berry bushes; foliage and berries are instanced, and each bush yields three berries once per session.
- `src/player.ts` — low-poly player placeholder, camera-relative movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and third-person follow camera; listeners and pointer lock are released during cleanup.
- `src/clock.ts` — elapsed-time game clock and dawn/day/dusk/night phases.
- `src/lighting.ts` — smoothly blended daylight, sky, fog, and scene lighting.
- `src/stats.ts` — session health and hunger, starvation damage, exposed-night cold damage, and hunger restoration.
- `src/inventory.ts` — session-only wood, stone, and berry counts, each capped at 20.
- `src/death-screen.ts` — “You died” overlay and same-seed restart.
- `src/hud.ts` — FPS, seed, time, health/hunger bars, inventory, interaction prompt, and short messages.
- `src/buildMode.ts` — build-mode input, floor ghost preview, one-metre grid snapping, 90-degree rotation, and free session floor placement using one InstancedMesh.
- `src/main.ts` — application composition, input, render loop, survival updates, build-mode integration, and cleanup.
- `src/style.css` — full-screen canvas, HUD, controls, interaction messages, and death overlay.

## Build mode — Reply 1
- Press **B** to enter or leave build mode; **1** selects Floor (the only piece available in this step).
- The translucent floor preview appears in front of the player and snaps to one-metre grid cells.
- Green means the cell is inside the world and unoccupied; red means it is outside the world or already contains a floor.
- **Left click** places a floor for free; **R** rotates it by 90 degrees; **right click** exits.
- Floors are session-only and rendered through one InstancedMesh. Wall/roof pieces, terrain-slope checks, and tree/rock overlap checks are scheduled for Reply 2.
- Wall collision is not implemented; the player can walk through built pieces.

## Rendering and performance
- Renderer requests a high-performance WebGL context and caps device pixel ratio at 1.75.
- Terrain uses chunk meshes and shared material; trees, rocks, berry bushes, and placed floors use instancing.
- World-object and bush chunks are hidden beyond 260 m.
- Player/camera frame delta is capped at 50 ms; survival stats use uncapped elapsed time.
- Camera vectors, terrain colour objects, and unchanged HUD values are reused to reduce per-frame work.

## Current controls
- **WASD / Arrow keys** — move relative to camera; **Mouse** — look around after pointer capture.
- **E** — harvest; **F** — eat one berry.
- **B** — build mode; **1** — Floor; **Left click** — place; **R** — rotate; **Right click** — exit.
- **Esc** — release pointer; **Restart** — reload the same seeded world after death.

## Survival rules
- Hunger drains over time; at zero hunger, health drains from starvation.
- During night, exposed players lose health. The shelter hook still returns false until the shelter stage.
- Cold damage is 0.6944444 health per second during a 72-second night (50 health per full exposed night), stacking with starvation.
- Health and hunger are clamped to 0–100; zero health triggers the death screen.

## Milestone status
- Milestones 1–3 — complete and browser-verified.
- Milestone 4, Reply 1 — build mode, floor ghost, grid snapping, and free floor placement implemented; awaiting browser verification.
