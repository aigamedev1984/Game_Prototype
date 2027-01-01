# Architecture — Legacy Three.js Forest Survival Prototype

> **Migration status:** This document describes the retained Three.js reference implementation only. The production target is the Unity project in `UnityProject/`. Do not extend the legacy runtime as the production game. Use `UnityProject/Docs/MIGRATION_EXECUTION_PLAN.md` and the architecture contract in the STL repository for new production systems.

## Project foundation
- Vite + TypeScript + Three.js (WebGL 2), deployed to GitHub Pages from `main`.
- `src/config.ts` contains world, survival, and building tuning.
- `src/config/performance.ts` contains simulation frequency, catch-up limits, and diagnostic refresh budgets.
- `src/config/enemies.ts` contains enemy pool capacity, deterministic spawn interval/chance, and off-screen dawn cleanup distance.

## Runtime modules
- `src/noise.ts` — deterministic coordinate-based terrain and forest-density sampling.
- `src/rng.ts` — named Mulberry32 random streams derived from the world seed: terrain, objects, bushes, enemy spawn, and drops.
- `src/terrain.ts` — terrain chunks and vertex colours.
- `src/worldObjects.ts` — seeded trees and rocks, instancing, harvesting, and build clearance. Uses the named `objects` stream.
- `src/bushes.ts` — seeded berry bushes and harvesting. Uses the named `bushes` stream.
- `src/player.ts` — player model and camera-relative movement.
- `src/camera.ts` — third-person camera and switchable pointer lock.
- `src/clock.ts`, `src/lighting.ts` — day/night clock and lighting.
- `src/stats.ts` — hunger, survival damage, resting recovery, and the player's generic Health component.
- `src/health.ts` — reusable health state and `applyDamage(target, amount, source)`. Damage sources include a damage type for future resistances.
- `src/events.ts` — typed event bus for combat, inventory, building, phases, messages, and scenario outcomes.
- `src/enemyDefs.ts` — data-only enemy definitions, including health, movement/combat tuning, drops, and phase/biome/distance spawn rules.
- `src/enemySystem.ts` — preallocated reusable enemy mesh pool, deterministic night spawn decisions, and dawn despawn after enemies leave the camera view.
- `src/fixedStepLoop.ts` — fixed 60 Hz simulation accumulator with a catch-up cap and per-step error isolation.
- `src/debugOverlay.ts`, `src/debugOverlay.css` — F3 performance panel for FPS, active enemies, draw calls, and update time.
- `src/inventory.ts` — session-only wood, stone, and berries.
- `src/hud.ts`, `src/death-screen.ts` — HUD and death/restart overlay. HUD messages are received through the event bus.
- `src/buildPieces.ts` — instanced floors, walls, roofs, and scalable preview meshes.
- `src/buildMode.ts` — cursor-directed build placement, snapping, validation, costs, session-only building records, starter shelter, and shelter detection.
- `src/gameInput.ts` — keyboard input and action routing, independent of rendering.
- `src/gameSimulation.ts` — fixed-step player, survival, shelter, and phase simulation.
- `src/main.ts` — composition root, renderer setup, presentation loop, and cleanup.

## Simulation and rendering
- The simulation advances at **60 updates per second**, independent of the monitor refresh rate.
- Rendering remains requestAnimationFrame-driven and can run at up to the display's refresh rate (including 144 Hz).
- Long frame stalls are clamped, and catch-up simulation work is capped to avoid a spiral of death. A failed simulation update is logged without stopping rendering.
- Rendering reads the latest simulation state; camera smoothing, visibility updates, HUD drawing, and Three.js rendering remain in the render loop.
- Enemy spawn decisions run inside fixed simulation updates. Enemy meshes are preallocated and reused; the active-enemy cap is enforced independently of pool capacity.
- Press **F3** to show or hide the performance panel. It reports FPS, active enemies, draw calls, and fixed-update time.

## Determinism
- Tree/rock and berry-bush placement use separate named streams based on the world seed and chunk coordinates.
- The stream utility retains the previous per-chunk seed calculations and Mulberry32 sequence, preserving the existing forest layout.
- Terrain height and density use stateless seeded coordinate noise, so they do not depend on update order.
- No `Math.random()` calls are used for game-world randomness.

## Enemies (Milestone 5 Reply 2)
- One data-defined Forest Stalker type is shipped. Its definition includes placeholder values for future AI/combat, drops, and spawn rules; later enemy types should be added as definitions rather than special-case code.
- A named `enemySpawn` RNG stream uses world seed, day number, and time slice. Spawn rolls occur only during phases allowed by the selected definition (currently night), at the configured distance from the player, and below the global active-enemy cap.
- Enemy meshes are created up front and reused. Enemies remain stationary in this reply; movement, target selection, attacks, damage, and drops are added in later replies.
- At dawn, active enemies are marked for removal and are returned to the pool once they are both outside the camera frustum and beyond the configured near-view distance. This avoids visibly popping enemies out while the player is looking at them.

## Building and shelter
- Press **B** to toggle build mode. **1** selects Floor, **2** Wall, **3** Roof.
- Build mode releases pointer lock and displays the normal cursor. Aim by moving the cursor over terrain; the translucent preview follows the cursor and snaps to the build grid.
- **Left click** places; **R** rotates; **right click** or **B** exits. Normal mouse-look pointer capture is restored outside build mode.
- Floors are square, 4m × 4m. Walls are 6m tall and 4m wide. Roofs scale to the rectangular footprint of the current floor layout.
- Floors cost 2 wood, walls 3 wood, and roofs 2 wood plus 1 stone. Built pieces last for the current session only.
- A free starter shelter spawns ahead of the player at the start of every session. While sheltered, walls fade to 18% opacity and the roof to 12% so the player remains visible.
- A player is sheltered only while standing on a floor cell with four surrounding walls and a roof. Wall collision is not implemented.

## Survival rules
- One in-game day lasts 240 real seconds at normal speed.
- Hunger drains over time; zero hunger causes starvation damage.
- Exposed players lose health at night. Shelter protection prevents configured night-cold damage.
- Inside a shelter, press **Z** to toggle resting. The clock advances at 8× speed and health restores at 0.35 points per real second. Hunger continues to drain. Movement, eating, and harvesting are disabled while resting. Rest stops at full health or when shelter protection is lost.
- Zero health triggers the death screen; restart reloads the same seeded world.

## Milestone status
- Milestones 1–4 complete and browser-verified.
- Milestone 5 Reply 1 foundations implemented and browser-verified.
- Milestone 5 Reply 2 data-driven enemy definitions, pooling, deterministic night spawning, and dawn cleanup implemented; awaiting browser verification.
- Later Milestone 5 replies add AI, combat, drops, and the timed scenario.

## Extension points
- **New enemy:** add one definition to the upcoming `enemyDefs.ts`; enemy systems will consume definitions rather than branch on enemy names.
- **New weapon:** add one entry to the upcoming `weaponDefs.ts`; attacks will use the generic damage pipeline.
- **New scenario:** add a data entry to the upcoming `scenarioDef.ts`; scenario rules will be consumed by the scenario system.
- **New event:** add its payload to `GameEvents` in `src/events.ts`, then emit it from the simulation system and subscribe from the HUD or scenario system.

## Unity production migration

The production game is migrating to Unity 6.3 LTS in `UnityProject/`. The browser implementation remains available as a feature and behavior reference until each capability is migrated and verified. The new game direction is a single-player survival RPG set in Saint Louis.

The Unity implementation separates pure C# domain rules, application orchestration, Unity adapters, and rebuildable presentation. It consumes versioned local city content; the shipped runtime does not request map, tile, geocoding, or gameplay data from external services. Unity generates terrain, roads, buildings, vegetation, and visual detail from the installed local content. Geographic detail is proportionate to recognizable, navigable gameplay rather than survey-grade reconstruction.

Migration order and current validation boundaries are tracked in [Unity migration execution plan](UnityProject/Docs/MIGRATION_EXECUTION_PLAN.md). The Unity foundation is not yet a playable build; Unity Editor compilation and Windows player verification remain explicit gates.
