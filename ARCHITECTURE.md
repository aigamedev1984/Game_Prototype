# Architecture — Forest Survival Prototype

## Project foundation

- `package.json` — npm scripts and the Three.js, Vite, and TypeScript dependencies. The production check is `npm run build`.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite production settings, including the `/Game_Prototype/` GitHub Pages base path.
- `tsconfig.json` — TypeScript compiler settings.
- `.github/workflows/deploy.yml` — GitHub Actions workflow. A push to `main` installs dependencies, runs the production build, and deploys `dist/` to GitHub Pages.

## Runtime modules

- `src/config.ts` — shared world seed and world settings: 1,000 m world size, 100 m chunks, 32 terrain segments per side, 38 m spawn-clear radius, 260 m object visibility distance, and 4 m harvesting range.
- `src/noise.ts` — deterministic value-noise samplers for terrain height and forest density. The same seed and coordinates produce the same results.
- `src/terrain.ts` — builds the 100 terrain chunks from sampled heights, vertex colors, and computed normals. Terrain shares one material.
- `src/worldObjects.ts` — creates deterministic, per-chunk tree and rock placement using seeded random values, density sampling, slope rejection, and the clear spawn radius. Repeated tree and rock geometry is batched with `THREE.InstancedMesh`. Object chunks outside the player-centered visibility distance are hidden. Harvestables track three hits; the final hit adds one wood or stone to inventory before the instance is hidden. A full inventory stack prevents the final hit from removing the object.
- `src/player.ts` — low-poly player placeholder, camera-relative WASD/arrow movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and a smoothly interpolated third-person follow camera. Its input listeners and pointer lock are released during cleanup.
- `src/inventory.ts` — session-only wood and stone counts, with a separate maximum of 20 for each resource.
- `src/hud.ts` — FPS and world-seed panels, live inventory counts, nearby harvest prompts, and short action messages.
- `src/main.ts` — application composition and input/render loop. It handles resize, keyboard state, tab visibility, harvest input, HUD updates, and page-unload cleanup.
- `src/style.css` — full-screen canvas, responsive HUD, control hint, interaction prompt, and startup error styling.

## Rendering and performance decisions

- The renderer requests a high-performance WebGL context and caps device pixel ratio at 1.75 to limit fill-rate cost on high-density displays.
- Terrain uses chunk meshes with shared material; trees and rocks use instancing to reduce per-object draw calls.
- World-object chunks are hidden when outside the configured 260 m visibility distance.
- The render delta is capped at 50 ms to avoid a large simulation step after a stalled or backgrounded frame.
- FPS is sampled and displayed in the HUD. The project is designed with a 60 FPS target on a GTX 1660, but the GitHub Actions build is a compile/deploy check, not a hardware frame-rate benchmark. Actual FPS must be checked in the target desktop browser and hardware.

## Resource and event cleanup

The page-unload cleanup is guarded so it runs at most once. It cancels the animation frame, removes keyboard/resize/visibility/blur/page-hide listeners, disposes the camera controller and HUD, removes the controls hint, disposes scene geometries and materials (including shared resources only once), disposes the WebGL renderer, and removes its canvas.

## Milestone status

1. **Playable terrain prototype** — seeded rolling terrain, third-person player movement, camera look, FPS display, and GitHub Pages deployment.
2. **Seeded world objects and harvesting** — instanced trees and rocks, chunk visibility, three-hit harvesting, and resource feedback.
3. **Inventory and HUD** — session-only wood/stone stacks, 20-item caps, live counts, nearby prompts, and full-stack feedback.
4. **Cleanup and performance review** — reviewed render-loop work, instancing and visibility behavior, renderer sizing, event teardown, GPU resource disposal, and updated this architecture record. No speculative gameplay changes were made.

## Current controls

- **WASD / Arrow keys** — move relative to the camera.
- **Mouse** — look around after clicking the game to capture the pointer.
- **E** — hit the nearest tree or rock within 4 m. Three separate presses remove it.
- **Esc** — release the pointer.

## Out of scope

Plants, food, crafting, building, health, hunger, day/night, enemies, sound, saving, gamepad support, collision, and multiplayer are not implemented in these milestones.
