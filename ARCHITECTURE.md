# Architecture — Forest Survival Prototype

## Project foundation

- \`package.json\` — npm scripts and the Three.js, Vite, and TypeScript dependencies.
- \`index.html\` — browser document and game mount element.
- \`vite.config.ts\` — Vite build settings and the GitHub Pages repository base path.
- \`tsconfig.json\` — strict TypeScript compiler settings.
- \`.github/workflows/deploy.yml\` — builds the project and deploys \`dist/\` to GitHub Pages when \`main\` is updated.

## Milestone 1: playable terrain prototype

- \`src/config.ts\` — shared world seed, 1,000 m world size, 100 m chunk size, 32 terrain segments, spawn-clear radius, object visibility distance, and harvesting range.
- \`src/noise.ts\` — deterministic value-noise height sampler and forest-density sampler, both derived from the world seed.
- \`src/terrain.ts\` — creates 100 heightmap terrain chunks with vertex colors and computed normals.
- \`src/player.ts\` — low-poly placeholder character, camera-relative WASD/arrow movement, world-edge bounds, and terrain height following.
- \`src/camera.ts\` — pointer-lock mouse look and a smoothly interpolated third-person follow camera.
- \`src/hud.ts\` — FPS and world-seed display, inventory counts, nearby harvesting prompt, and brief action messages.
- \`src/main.ts\` — creates and connects the scene, terrain, world objects, player, camera, inventory, HUD, input handlers, render loop, and page cleanup including GPU geometry/material disposal.
- \`src/style.css\` — full-screen canvas, responsive FPS/seed/inventory HUD, control hint, interaction prompt, and startup error styling.
- \`src/inventory.ts\` — session-only wood and stone counts, with independent stack caps of 20 items.

## Milestone 2: seeded world objects, harvesting, and inventory

- \`src/worldObjects.ts\` — deterministic per-chunk placement of three stylized tree variants and low-poly rocks. Uses a seeded PRNG, noise-based tree density, slope rejection, and a clear spawn radius. Repeated objects use per-chunk \`THREE.InstancedMesh\` batches. Chunks are hidden beyond the configured player-centered view distance. Each object has a three-hit state; the nearest object within harvesting range can be hit, and its associated instances are hidden after the third successful hit. The final hit checks whether the matching inventory stack can accept the resource before removing the object.
- \`src/inventory.ts\` — stores wood and stone counts for the current page session. Each item type has an independent maximum count of 20.
- \`src/hud.ts\` — keeps the FPS and seed panels, adds live wood/stone counts, shows “Press E to chop” near trees and “Press E to mine” near rocks, and displays brief harvest or full-stack messages.
- \`src/main.ts\` — connects harvesting to the inventory, updates the nearby-object prompt, and shows feedback when an item is collected or its stack is full.

## Not yet implemented

- Plants, food, crafting, building, health, hunger, day/night, enemies, sound, saving, gamepad, collision, and multiplayer remain out of scope.
