# Architecture — Forest Survival Prototype

## Project foundation

- `package.json` — npm scripts and the Three.js, Vite, and TypeScript dependencies. Run `npm run build` for the production build check.
- `index.html` — browser document and game mount element.
- `vite.config.ts` — Vite production settings, including the `/Game_Prototype/` GitHub Pages base path.
- `tsconfig.json` — TypeScript compiler settings.
- `.github/workflows/deploy.yml` — GitHub Actions workflow. A push to `main` installs dependencies, builds the project, and deploys `dist/` to GitHub Pages.

## Runtime modules

- `src/config.ts` — shared world settings: seed, 1,000 m world size, 100 m chunks, 32 terrain segments per side, 38 m spawn-clear radius, 260 m object visibility distance, 4 m harvest range, and the adjustable 240-second in-game day length.
- `src/clock.ts` — elapsed-time game clock. It calculates the current day number, position within the four-minute cycle, and one of four phases: dawn, day, dusk, or night. It uses the animation-frame timestamp and does not alter real-world time.
- `src/lighting.ts` — creates hemisphere and directional lights plus scene fog. It smoothly blends sky, fog, light colours, and light brightness across dawn, day, dusk, and night. The optional moving sun/moon is not included.
- `src/noise.ts` — deterministic value-noise samplers for terrain height and forest density. The same seed and coordinates produce the same results.
- `src/terrain.ts` — builds 100 terrain chunks from sampled heights, vertex colours, and computed normals. Terrain shares one material.
- `src/worldObjects.ts` — deterministic per-chunk tree and rock placement using seeded random values, density sampling, slope rejection, and the clear spawn radius. Repeated objects use `THREE.InstancedMesh`. Distant chunks are hidden. Harvestables take three hits; the final hit adds wood or stone before hiding the instance. A full inventory stack prevents removal.
- `src/player.ts` — low-poly player placeholder, camera-relative WASD/arrow movement, world-edge bounds, and terrain height following.
- `src/camera.ts` — pointer-lock mouse look and a smoothly interpolated third-person follow camera. Input listeners and pointer lock are released during cleanup.
- `src/inventory.ts` — session-only wood and stone counts, each capped at 20.
- `src/hud.ts` — FPS and seed display, live inventory counts, nearby harvest prompts, and short action messages. Health, hunger, and clock display are reserved for later Milestone 3 replies.
- `src/main.ts` — application composition, input/render loop, game clock and lighting updates, resize handling, visibility handling, HUD updates, and page-unload cleanup.
- `src/style.css` — full-screen canvas, responsive HUD, controls hint, interaction prompt, and startup error styling.

## Rendering and performance

- The renderer requests a high-performance WebGL context and caps device pixel ratio at 1.75.
- Terrain uses chunk meshes with shared material; trees and rocks use instancing to reduce draw calls.
- World-object chunks are hidden beyond the configured 260 m visibility distance.
- The render delta is capped at 50 ms for player and camera updates. The game clock uses the animation-frame timestamp so its cycle follows real elapsed time rather than the capped simulation delta.
- Lighting updates reuse existing light and colour objects; they do not create new scene objects per frame.
- The FPS HUD remains active. The project targets 60 FPS on a GTX 1660, but a GitHub Actions build cannot verify hardware frame rate. Check FPS in the target browser and hardware.

## Resource and event cleanup

The page-unload cleanup is guarded so it runs at most once. It cancels the animation frame, removes keyboard/resize/visibility/blur/page-hide listeners, disposes the camera controller and HUD, removes the controls hint, disposes scene geometries and materials (including shared resources only once), disposes the WebGL renderer, and removes its canvas.

## Milestone status

1. **Playable terrain prototype** — complete.
2. **Seeded world objects, harvesting, inventory, and resource HUD** — complete and tested by the user.
3. **Game clock and lighting** — Reply 1 implemented; user browser test pending. Stats, hunger, food, and death features remain for the later replies.
4. **Cleanup and performance review** — completed as the previous milestone's final cleanup pass; new lighting is integrated with the existing cleanup path.

## Current controls

- **WASD / Arrow keys** — move relative to the camera.
- **Mouse** — look around after clicking the game to capture the pointer.
- **E** — hit the nearest tree or rock within 4 m. Three separate presses remove it.
- **Esc** — release the pointer.

## Not yet implemented

Health, hunger, berry bushes, eating, death/restart, shelter, building, resting, enemies, combat, sound, saving, gamepad support, collision, weather, and multiplayer remain unimplemented.
