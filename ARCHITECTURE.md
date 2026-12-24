# Architecture — Forest Survival Prototype

## Project foundation
- Vite + TypeScript + Three.js (WebGL 2), deployed to GitHub Pages from `main`.
- `src/config.ts` contains shared world, survival, rest, build dimensions, costs, and capacity tuning.

## Runtime modules
- `src/noise.ts` — deterministic terrain and forest sampling.
- `src/terrain.ts` — terrain chunks and vertex colours.
- `src/worldObjects.ts` — seeded trees and rocks, instancing, harvesting, and build clearance.
- `src/bushes.ts` — berry bushes and harvesting.
- `src/player.ts` — player model and camera-relative movement.
- `src/camera.ts` — third-person camera and switchable pointer lock.
- `src/clock.ts`, `src/lighting.ts` — accelerated-capable day/night clock and lighting.
- `src/stats.ts` — health, hunger, starvation, exposed-night cold, and resting recovery.
- `src/inventory.ts` — session-only wood, stone, and berries.
- `src/hud.ts`, `src/death-screen.ts` — HUD and death/restart overlay.
- `src/buildPieces.ts` — instanced floors, walls, roofs, and scalable preview meshes.
- `src/buildMode.ts` — cursor-directed build placement, snapping, validation, costs, session-only building records, and shelter detection.
- `src/main.ts` — composition, input, render loop, survival, resting, and cleanup.

## Build mode
- Press **B** to toggle build mode. **1** selects Floor, **2** Wall, **3** Roof.
- Build mode releases pointer lock and displays the normal cursor. Aim by moving the cursor over terrain; the translucent preview follows the cursor and snaps to the build grid.
- **Left click** places; **R** rotates; **right click** or **B** exits. Normal mouse-look pointer capture is restored outside build mode.
- Floors are square, 4m × 4m. Walls are 6m tall and 4m wide, matching one floor tile along each edge. Roof preview and placed roof scale to the rectangular footprint of the current floor layout.
- Floors cost 2 wood, walls 3 wood, and roofs 2 wood plus 1 stone. Costs are deducted only after a valid placement.
- Floors require reasonably flat, clear ground. Walls snap to floor edges. Roof placement requires all four wall edges on every placed floor cell.
- Each piece type uses an InstancedMesh. Built pieces last for the current session only.
- Wall/player collision is not implemented.

## Shelter and resting
- A player is sheltered only while standing on a floor cell with all four surrounding walls and a roof above it.
- A free starter shelter spawns ahead of the player at the start of every new session. It is included in the world automatically and does not deduct inventory resources.
- A completed roof marks its covered floor cells as sheltered. Shelter protection stops configured night-cold damage; the shelter must be player-built and lasts for the current session.
- While inside a shelter with less than full health, press **Z** once to start resting; press **Z** again to stop. The game clock advances at **8×** speed and health restores at **0.35 points per real second**.
- Hunger continues to drain during rest. Movement and eating/harvesting inputs are ignored while resting. Rest automatically stops at full health or if the player leaves the shelter.
- The HUD shows **Press Z to start resting** inside a shelter and **Resting...** while resting. Health is displayed to one decimal place so gradual recovery is visible.
- While the player is sheltered, the built walls fade to 18% opacity and the roof to 12%, allowing the third-person camera to see the player inside. They return to fully opaque when the player leaves.

## Rendering and performance
- High-performance WebGL renderer; device pixel ratio capped at 1.75.
- Terrain and world objects are chunked/instanced; built pieces use one InstancedMesh per type.
- Camera and HUD reuse values to reduce per-frame allocations and updates.

## Survival rules
- Hunger drains over time; zero hunger causes starvation damage.
- Exposed players lose health at night. Shelter protection applies only to covered floor cells.
- Zero health triggers the death screen; restart reloads the same seeded world.

## Milestone status
- Milestones 1–3 complete and browser-verified.
- Milestone 4 build mode, building scale/cursor refinements, and shelter protection verified by the user.
- The starter shelter is intentionally enabled and will remain until requested otherwise.
- Milestone 4 resting and HUD integration implemented; awaiting browser verification.
