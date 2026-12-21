# Architecture — Forest Survival Prototype

## Project foundation

- `package.json` — npm scripts and Three.js, Vite, and TypeScript dependencies; `npm run build` runs the production build check.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite production settings, including the `/Game_Prototype/` GitHub Pages base path.
- `tsconfig.json` — TypeScript compiler settings.
- `.github/workflows/deploy.yml` — GitHub Actions workflow that builds and deploys `dist/` to GitHub Pages on pushes to `main`.

## Runtime modules

- `src/config.ts` — shared world and gameplay tuning: seed, 1,000 m world, 100 m chunks, 32 terrain segments per side, 38 m spawn-clear radius, 260 m object visibility, 4 m harvest range, 240-second day, hunger drain of 0.08 points/second, and starvation health drain of 0.25 points/second.
- `src/clock.ts` — elapsed-time game clock. Reports day number, cycle progress, seconds into the day, and dawn/day/dusk/night phase.
- `src/lighting.ts` — hemisphere and directional lights plus scene fog. Smoothly blends sky, fog, colour, and brightness through the four phases.
- `src/stats.ts` — session-only player health and hunger, both starting at 100 and clamped to 0–100. Hunger drains over elapsed real time; health drains only while hunger is empty. Returns a snapshot for the HUD.
- `src/noise.ts` — deterministic value-noise samplers for terrain height and forest density.
- `src/terrain.ts` — builds terrain chunks with sampled heights, vertex colours, and computed normals; terrain shares one material.
- `src/worldObjects.ts` — deterministic per-chunk tree and rock placement using seeded random values, density sampling, slope rejection, and spawn clearance. Uses `THREE.InstancedMesh`; distant chunks are hidden. Three-hit harvesting adds wood or stone before hiding the instance; a full inventory stack prevents removal.
- `src/player.ts` — low-poly player placeholder, camera-relative movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and third-person follow camera; listeners and pointer lock are released during cleanup.
- `src/inventory.ts` — session-only wood and stone counts, each capped at 20.
- `src/hud.ts` — FPS, seed, day/phase, health and hunger bars, inventory counts, nearby harvest prompt, and short action messages.
- `src/main.ts` — application composition, keyboard input, render loop, clock/lighting/stats updates, resize and visibility handling, HUD updates, and page-unload cleanup.
- `src/style.css` — full-screen canvas, responsive HUD panels and stat bars, controls hint, interaction prompt, and startup error styling.

## Rendering and performance

- Renderer requests a high-performance WebGL context and caps device pixel ratio at 1.75.
- Terrain uses chunk meshes and shared material; repeated trees and rocks use instancing.
- World-object chunks are hidden beyond 260 m.
- Player/camera frame delta is capped at 50 ms. Stats use uncapped elapsed frame time so hunger continues to drain according to real elapsed play time, including time spent in a background tab.
- Lighting updates reuse existing colour objects. HUD bar widths update from the current stat snapshot.
- The target is 60 FPS on a GTX 1660; verify actual frame rate in the target browser and hardware.

## Resource and event cleanup

The page-unload cleanup cancels the animation frame, removes keyboard/resize/visibility/blur/page-hide listeners, disposes the camera controller and HUD, removes the controls hint, disposes scene geometries and materials once, disposes the WebGL renderer, and removes its canvas.

## Milestone status

1. **Playable terrain prototype** — complete.
2. **Seeded world objects, harvesting, inventory, and resource HUD** — complete and tested by the user.
3. **Game clock and lighting** — Reply 1 complete and verified by the user. **Stats, hunger drain, starvation health drain, health/hunger HUD bars, and day/phase HUD indicator** — Reply 2 implemented; user browser test pending. Berry bushes, eating, death/restart, and night-cold damage remain for Replies 3–4.
4. **Cleanup and performance review** — initial cleanup completed; cleanup path remains integrated with new modules.

## Current controls

- **WASD / Arrow keys** — move relative to the camera.
- **Mouse** — look around after clicking the game to capture the pointer.
- **E** — hit the nearest tree or rock within 4 m; three separate presses remove it.
- **Esc** — release the pointer.

## Not yet implemented

Berry bushes, berry harvesting, eating, death/restart, night-cold health drain, shelter, building, resting, enemies, combat, sound, saving, gamepad support, collision, weather, and multiplayer.
