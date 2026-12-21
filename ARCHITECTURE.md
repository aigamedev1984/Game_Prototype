# Architecture — Forest Survival Prototype

## Project foundation
- `package.json` — npm scripts and Three.js, Vite, and TypeScript dependencies; `npm run build` runs the production build check.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite production settings, including the `/Game_Prototype/` GitHub Pages base path.
- `tsconfig.json` — strict TypeScript compiler settings.
- `.github/workflows/deploy.yml` — builds and deploys `dist/` to GitHub Pages on pushes to `main`.

## Runtime modules
- `src/config.ts` — shared world, survival, build costs, piece dimensions, capacities, slope threshold, and obstacle clearances.
- `src/noise.ts` — deterministic value-noise samplers for terrain height and forest density.
- `src/terrain.ts` — terrain chunks with sampled heights, vertex colours, and computed normals.
- `src/worldObjects.ts` — seeded trees and rocks with instanced rendering and harvesting; exposes a build-clearance query for live trees and rocks.
- `src/bushes.ts` — seeded instanced berry bushes; each bush yields three berries once per session.
- `src/player.ts` — low-poly player, camera-relative movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and third-person follow camera.
- `src/clock.ts` — elapsed-time game clock and dawn/day/dusk/night phases.
- `src/lighting.ts` — smoothly blended daylight, sky, fog, and scene lighting.
- `src/stats.ts` — session health and hunger, starvation damage, exposed-night cold damage, and hunger restoration.
- `src/inventory.ts` — session-only wood, stone, and berry stacks, each capped at 20.
- `src/death-screen.ts` — death overlay and same-seed restart.
- `src/hud.ts` — FPS, seed, time, health/hunger bars, inventory, interaction prompt, and short messages.
- `src/buildPieces.ts` — three per-type InstancedMeshes, matching ghost meshes, and shared placeholder geometries/materials.
- `src/buildMode.ts` — build controls, piece snapping, placement validation, costs, and session-only floor/wall/roof records.
- `src/main.ts` — application composition, input, render loop, survival updates, build-mode integration, and cleanup.
- `src/style.css` — full-screen canvas, HUD, controls, interaction messages, and death overlay.

## Build mode — Reply 1 and 2
- Press **B** to enter or leave build mode. **1** selects Floor, **2** Wall, and **3** Roof.
- The translucent preview snaps to the one-metre grid. Green means valid; red means invalid.
- **R** rotates the selected piece by 90 degrees. Left-click places it; right-click exits.
- Floors require reasonably flat ground and clear space from trees/rocks. Floors cost 2 wood.
- Walls snap to an edge of the nearest placed floor and require 3 wood each.
- Roofs snap above a floor only after all four wall edges are filled; each costs 2 wood and 1 stone.
- Costs are deducted only after validation succeeds. Insufficient resources or invalid placements are refused with a short message.
- Each piece type has its own InstancedMesh. Pieces last for the current session only.
- Wall collision is not implemented; the player can walk through walls and other built pieces.

## Rendering and performance
- Renderer requests a high-performance WebGL context and caps device pixel ratio at 1.75.
- Terrain uses chunk meshes; trees, rocks, bushes, floors, walls, and roofs use instancing.
- World objects are hidden beyond their configured view distance.
- Camera vectors, terrain colour objects, and unchanged HUD values are reused to reduce per-frame work.

## Current controls
- **WASD / Arrow keys** — move; **Mouse** — look after pointer capture.
- **E** — harvest; **F** — eat one berry.
- **B** — build mode; **1/2/3** — Floor/Wall/Roof; **Left click** — place; **R** — rotate; **Right click** — exit.
- **Esc** — release pointer; **Restart** — reload the same seeded world after death.

## Survival rules
- Hunger drains over time; at zero hunger, health drains from starvation.
- During night, exposed players lose health. Shelter detection is added in Reply 3.
- Cold damage is 0.6944444 health per second during a 72-second night, stacking with starvation.
- Health and hunger are clamped to 0–100; zero health triggers the death screen.

## Milestone status
- Milestones 1–3 — complete and browser-verified.
- Milestone 4 Reply 1 — floor ghost, grid snapping, and free floor placement verified.
- Milestone 4 Reply 2 — walls, roofs, costs, slope checks, and tree/rock clearance implemented; awaiting browser verification.
