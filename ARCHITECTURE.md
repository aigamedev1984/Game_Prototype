# Architecture — Forest Survival Prototype

## Project foundation
- Vite + TypeScript + Three.js (WebGL 2), deployed to GitHub Pages from `main`.
- `src/config.ts` contains shared world, survival, build dimensions, costs, and capacity tuning.

## Runtime modules
- `src/noise.ts` — deterministic terrain and forest sampling.
- `src/terrain.ts` — terrain chunks and vertex colours.
- `src/worldObjects.ts` — seeded trees and rocks, instancing, harvesting, and build clearance.
- `src/bushes.ts` — berry bushes and harvesting.
- `src/player.ts` — player model and camera-relative movement.
- `src/camera.ts` — third-person camera and switchable pointer lock.
- `src/clock.ts`, `src/lighting.ts` — day/night clock and lighting.
- `src/stats.ts` — health, hunger, starvation, and exposed-night cold.
- `src/inventory.ts` — session-only wood, stone, and berries.
- `src/hud.ts`, `src/death-screen.ts` — HUD and death/restart overlay.
- `src/buildPieces.ts` — instanced floors, walls, roofs, and scalable preview meshes.
- `src/buildMode.ts` — cursor-directed build placement, snapping, validation, costs, session-only building records, and shelter detection.
- `src/main.ts` — composition, input, render loop, survival, and cleanup.

## Build mode — scale and cursor refinement
- Press **B** to toggle build mode. **1** selects Floor, **2** Wall, **3** Roof.
- Build mode releases pointer lock and displays the normal cursor. Aim by moving the cursor over the terrain; the translucent preview follows the cursor and snaps to the build grid.
- **Left click** places; **R** rotates; **right click** or **B** exits. Normal mouse-look pointer capture is restored outside build mode.
- Floors are square, 4m × 4m. Walls are 6m tall and 4m wide, matching one floor tile along each edge. Roof preview and placed roof scale to the rectangular footprint of the current floor layout.
- Floors cost 2 wood, walls 3 wood, and roofs 2 wood plus 1 stone. Costs are deducted only after a valid placement.
- Floors require reasonably flat, clear ground. Walls snap to floor edges. Roof placement requires all four wall edges on every placed floor cell.
- Each piece type uses an InstancedMesh. Built pieces last for the current session only.
- Wall/player collision is not implemented.

## Rendering and performance
- High-performance WebGL renderer; device pixel ratio capped at 1.75.
- Terrain and world objects are chunked/instanced; built pieces use one InstancedMesh per type.
- Camera and HUD reuse values to reduce per-frame allocations and updates.

## Survival rules
- Hunger drains over time; zero hunger causes starvation damage.
- Exposed players lose health at night. A floor cell is sheltered only after all four surrounding walls and a roof have been placed over it. Shelter protection is session-only and stops the configured night-cold damage while the player stands on that cell.
- Zero health triggers the death screen; restart reloads the same seeded world.

## Milestone status
- Milestones 1–3 complete and browser-verified.
- Milestone 4 Replies 1–2 verified by the user.
- Scale and cursor-directed build refinement verified by the user.
- Milestone 4 Reply 3 shelter detection implemented; temporary test shelter spawned ahead of the player for browser verification. Remove this QA shelter after verification.
