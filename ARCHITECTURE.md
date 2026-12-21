# Architecture — Forest Survival Prototype

## Project foundation

- `package.json` — npm scripts and Three.js, Vite, and TypeScript dependencies; `npm run build` runs the production build check.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite production settings, including the `/Game_Prototype/` GitHub Pages base path.
- `tsconfig.json` — TypeScript compiler settings.
- `.github/workflows/deploy.yml` — GitHub Actions workflow that builds and deploys `dist/` to GitHub Pages on pushes to `main`.

## Runtime modules

- `src/config.ts` — shared seed/world settings, harvest range, day length, hunger/starvation drain, exposed-night cold damage, berries per bush, and hunger restored per berry.
- `src/clock.ts` — elapsed-time game clock; reports day number, cycle progress, seconds into the day, and dawn/day/dusk/night phase.
- `src/lighting.ts` — hemisphere and directional lights plus scene fog; smoothly blends sky, fog, colour, and brightness through the four phases.
- `src/stats.ts` — session-only health and hunger, both clamped to 0–100; hunger drains over real elapsed time, starvation and exposed-night cold drain health, and eating restores hunger.
- `src/death-screen.ts` — accessible “You died” overlay with a Restart button; restarting reloads the page and recreates the same configured world seed.
- `src/noise.ts` — deterministic value-noise samplers for terrain height and forest density.
- `src/terrain.ts` — terrain chunks with sampled heights, vertex colours, and computed normals; terrain shares one material.
- `src/worldObjects.ts` — deterministic per-chunk tree and rock placement using seeded random values, density sampling, slope rejection, and spawn clearance. Uses instancing; trees and rocks take three E presses to harvest.
- `src/bushes.ts` — deterministic berry-bush placement per terrain chunk, using the shared world seed, terrain height/density, slope rejection, and spawn clearance. Foliage and berries are instanced; one E press harvests three berries and empties that bush for the session.
- `src/player.ts` — low-poly player placeholder, camera-relative movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and third-person follow camera; listeners and pointer lock are released during cleanup.
- `src/inventory.ts` — session-only wood, stone, and berry counts, each capped at 20; additions are all-or-nothing.
- `src/hud.ts` — FPS, seed, day/phase, health/hunger bars, all inventory counts, nearby interaction prompt, and short action messages.
- `src/main.ts` — application composition, keyboard input, render loop, clock/lighting/stats updates, exposed-night check, death-state handling, HUD updates, and page-unload cleanup. The shelter hook currently returns false.
- `src/style.css` — full-screen canvas, responsive HUD panels and stat bars, controls hint, interaction prompt, death overlay, restart button, and startup error styling.

## Rendering and performance

- Renderer requests a high-performance WebGL context and caps device pixel ratio at 1.75.
- Terrain uses chunk meshes and shared material; trees, rocks, berry-bush foliage, and berry clusters use instancing.
- World-object and bush chunks are hidden beyond 260 m.
- Player/camera frame delta is capped at 50 ms. Stats use uncapped elapsed frame time, so hunger and applicable health damage continue to use real elapsed play time, including time spent in a background tab.
- Lighting updates reuse existing colour objects; HUD bar widths update from the current stat snapshot.
- The target is 60 FPS on a GTX 1660; verify actual frame rate in the target browser and hardware.

## Resource and event cleanup

Page-unload cleanup cancels the animation frame, removes keyboard/resize/visibility/blur/page-hide listeners, disposes the camera controller and HUD/death overlay, removes the controls hint, disposes scene geometries and materials once, disposes the WebGL renderer, and removes its canvas. The camera reuses its working vectors each frame, terrain generation reuses five shared colour objects instead of allocating one per vertex, and HUD bar/time elements update only when their displayed values change.

## Milestone status

1. **Playable terrain prototype** — complete.
2. **Seeded trees/rocks, harvesting, inventory, and resource HUD** — complete and verified.
3. **Game clock and lighting** — complete and verified. **Stats, hunger/starvation drain, and status HUD** — complete and verified. **Berry bushes, harvesting, inventory, and eating** — complete and verified. **Death/restart and exposed-night cold damage** — complete and browser-verified.
4. **Cleanup and performance review** — complete. Camera vectors are reused, terrain colour objects are shared during mesh generation, and unchanged HUD values no longer trigger DOM writes.

## Current controls

- **WASD / Arrow keys** — move relative to the camera.
- **Mouse** — look around after clicking the game to capture the pointer.
- **E** — harvest berries from a bush in one press; hit a tree or rock three times.
- **F** — eat one berry to restore hunger.
- **Esc** — release the pointer.
- **Restart button** — reload the same seeded world after death.

## Survival rules

- Hunger drains at the configured rate. At zero hunger, health drains from starvation.
- During the night phase, health also drains while outside shelter. The current `isInSheltered()` hook returns false because shelter gameplay is not in scope yet.
- Cold damage is configured at 0.6944444 health per second during night (50 health over a 72-second night); it stacks with starvation damage.
- Health and hunger are clamped to 0–100. At zero health, movement and gameplay input stop and the death screen appears.
- Restart reloads the page; the configured seed remains unchanged, while session inventory and harvested resources reset.

## Not yet implemented

Shelter/building, resting, enemies, combat, sound, saving, gamepad support, collision, weather, and multiplayer.
