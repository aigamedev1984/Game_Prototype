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
- \`src/hud.ts\` — FPS display updated twice per second and the configured world-seed display.
- \`src/main.ts\` — creates and connects the scene, terrain, world objects, player, camera, HUD, input handlers, render loop, and page cleanup including GPU geometry/material disposal.
- \`src/style.css\` — full-screen canvas, responsive FPS/seed HUD and control hint, and startup error styling.

## Milestone 2: seeded world objects and harvesting

- \`src/worldObjects.ts\` — deterministic per-chunk placement of three stylized tree variants and low-poly rocks. Uses a seeded PRNG, noise-based tree density, slope rejection, and a clear spawn radius. Repeated objects are rendered with per-chunk \`THREE.InstancedMesh\` batches. Chunks are hidden beyond the configured player-centered view distance. Each tree or rock has its own three-hit state; the nearest object within harvesting range can be hit, and its associated trunk/canopy/rock instances are hidden after the third hit. Removed objects remain gone for the current session.
- \`src/main.ts\` — handles non-repeating E key presses and sends them to the nearest-object harvesting check. Harvest results are reported in the browser console until the inventory and HUD feedback are added in the next replies.
- \`src/config.ts\` — \`harvestRange\` sets the maximum player-to-object harvesting distance to 4 m.

Inventory, resource counts, and an on-screen harvesting prompt are not implemented yet. They are reserved for the next replies.
