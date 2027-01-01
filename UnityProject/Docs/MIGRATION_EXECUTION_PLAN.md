# Unity migration execution plan

**Product:** third-person, single-player-first open-world survival RPG set in the City of Saint Louis, Missouri.  
**Target:** downloadable Windows PC; initial performance target 60 FPS on a GTX 1660-class PC.  
**Editor baseline:** Unity 6.3 LTS, 6000.3.24f1.  
**Production runtime:** Unity. The Three.js prototype remains a behavioral reference until each capability has been migrated and verified.  
**Architecture authority:** [Unity survival-game architecture](https://github.com/aigamedev1984/STL/blob/main/docs/UNITY_SURVIVAL_GAME_ARCHITECTURE.md).

## Product priorities and hard constraints

1. Deliver a fun, complete survival game before pursuing exhaustive city reconstruction.
2. Saint Louis must be recognizable and navigable at playable scale: street topology, district character, building density, landmarks, parks, waterways and useful city locations matter. Survey-grade accuracy is not a goal.
3. The shipped game makes no runtime network requests for maps, tiles, geocoding, places, or gameplay data. City content is packaged locally; Unity generates and streams its presentation locally.
4. Preserve and reuse the existing local geographic/content pipeline where useful, but do not make Unity depend on a live external source or require every GIS refinement before survival gameplay can proceed.
5. No address search/geocoding feature, paid runtime service, paid asset, multiplayer stack, or DOTS/ECS without an explicit product need and approval.
6. Keep modules independently testable, replaceable and data-driven. Do not create a monolithic GameManager or catch-all gameplay assembly.
7. Preserve existing Three.js gameplay values and behaviors unless a deliberate balance change is separately recorded.

## Three distinct world representations

- **Local city source content:** versioned, validated, offline content shipped with the game. It records stable feature identities, coordinate-frame metadata, source/provenance classes and compact city features. It is not a live service.
- **Gameplay world:** independent stable identities and authored state for entrances, interiors, resources, containers, NPC anchors, quests, construction, ownership, loot and progression.
- **Unity presentation world:** rebuildable terrain meshes, road surfaces, building massing/facades, vegetation, colliders, LOD and effects generated locally from content and gameplay state.

Unity presentation must never become geographic or persistent gameplay truth. Procedural variation is seeded by world seed + stable feature identity + content version; adding one feature must not reshuffle unrelated content. Canonical road topology and feature placement are preserved. Unknown building heights use controlled game-scale archetypes; curated landmarks receive authored overrides.

## Architecture and implementation standards

- Pure C# domain/application assemblies contain rules and state invariants and have no UnityEngine dependency.
- Unity adapters own input, physics, rendering, audio, UI, asset loading and scene integration. Presentation objects are disposable projections.
- Each capability owns its state and persistence DTOs. Cross-module mutations use explicit commands/use cases; facts use typed events. A composition root wires dependencies but does not own game rules.
- Use stable typed IDs. Never persist GameObject, Transform, scene path, mesh index, array position, tile ID or transient runtime instance IDs.
- ScriptableObjects define immutable authored content/configuration; they do not hold mutable save-game state.
- Use a single documented simulation clock and fixed-step policy for gameplay/physics. Input is sampled in the Input System's configured update phase and buffered for fixed-step consumption.
- Use deterministic, named random streams. Version seed derivation and content inputs so future changes can migrate without silently reshuffling the world.
- Bound allocations, pools, caches, streaming concurrency and memory. Profile builds on target hardware; do not optimize from assumptions.
- Use EditMode tests for pure/editor contracts, PlayMode tests for scene/physics/input integration, and manual gameplay acceptance for feel and balance.
- Keep Unity package versions pinned. Prefer Unity built-in capabilities and free packages; every added package must have a documented reason and compatibility check.
- Commit Unity-generated .meta files with their assets; use text serialization and visible meta files so asset GUID references remain stable across machines and branches.
- Keep editor-only importers, validators and authoring tools in Editor-only assemblies; never ship development-only tooling in runtime assemblies.

## Phase 0 — Migration audit and baseline

Steps:
1. Inventory every Three.js feature, input, interaction, balance value, save behavior and known defect.
2. Record what is preserved, redesigned or intentionally excluded.
3. Establish Unity version, packages, target hardware, no-network runtime policy and architecture boundaries.
4. Establish automated checks and a feature-port matrix.

**Exit gate:** every existing feature has an owner module, intended Unity behavior, test/acceptance criterion and status. No unknown critical gameplay dependency remains.

## Phase 1 — Unity production foundation (current)

Steps:
1. Pin Unity Editor and package versions; configure Windows target, Input System, quality defaults, folder conventions, text serialization, visible meta files and committed .meta files.
2. Validate all assembly definitions, references, acyclic dependency graph and pure-domain boundary.
3. Establish stable IDs, ENU metre coordinates, local-origin conversion, deterministic random streams and content-version contracts.
4. Establish simulation timing, pause/time-scale ownership, centralized player input action ownership, Dynamic Update sampling, fixed-step buffering and lifecycle/shutdown behavior. The fixed-step owner must restore prior global timing settings when disabled or destroyed.
5. Add module contracts for player, inventory, harvesting, survival, time/weather, construction, world, interaction and persistence.
6. Establish test layers: .NET domain regression, Unity EditMode, Unity PlayMode, and later built-player smoke/performance tests.
7. Add a minimal bootstrap/composition root and a deterministic test scene after the Editor compilation gate is available.
8. Keep scene creation and wiring in an Editor-only setup tool; keep editor tooling out of runtime assemblies.
9. Add PlayMode smoke tests for fixed-step world-clock advancement, keyboard-driven player movement through buffered input, survival-adapter initialization against the authoritative clock, and fixed-step settings restoration during shutdown.

**Exit gate:** Unity Editor imports and compiles without errors; a minimal Windows development build launches; all runtime assemblies resolve; EditMode tests pass; one PlayMode test proves player movement and simulation clock; no runtime networking APIs; baseline build and memory profile recorded.

The exact first-Editor validation procedure is documented in [Unity Editor validation checklist](UNITY_EDITOR_VALIDATION_CHECKLIST.md).

## Phase 2 — Playable survival vertical slice (highest gameplay priority)

Steps:
1. Third-person character controller, camera orbit/zoom, cursor behavior, input rebinding seam, collision and fall handling.
2. Interaction targeting with range, line-of-sight, feedback and common interaction contract.
3. Inventory, item definitions, stack rules, capacity, pickup/drop and HUD.
4. Harvestable city-resource nodes (wood, stone, scrap, food, water and other authored resources), deterministic placement and persistence.
5. Survival vitals: health, hunger, thirst and stamina; damage/healing/death; data-driven rates.
6. Day/night clock, rest acceleration, weather exposure and shelter protection.
7. Eating, drinking, resting, resource collection and a clear death/restart loop.
8. UI for vitals, inventory, interaction prompts, build mode and pause/settings.

**Exit gate:** player can spawn, move, interact, collect resources, manage needs, shelter/rest, survive a full day/night cycle, die and restart. The loop is playable with keyboard/mouse; critical rules have domain tests; Unity PlayMode tests cover interaction, resting, shelter, death and restart. No critical feature exists only as a stub or log message.

Preserve current prototype tuning initially: 8.5 m/s movement; 240-second day; hunger drain 0.08/s; starvation damage 0.25/s; night exposure damage 0.6944444/s; rest multiplier 8x; rest healing 0.35/s; berry hunger restoration 18. These are migration baselines, not permanent balance limits.

## Phase 3 — Construction, crafting and survival depth

Steps:
1. Mouse-driven build mode, screen-space pointer, snap preview, valid/invalid ghost, rotation and placement feedback.
2. Render/collider presentation for floors, walls, roofs, doors and starter shelter; player visibility and shelter volumes.
3. Resource recipes, crafting stations, equipment, durability and repair.
4. Storage containers, item transfer, drop/pickup and resource respawn policy.
5. Saveable player-built structures, ownership and construction piece identity.
6. Progression hooks for unlocks and additional recipes without changing existing modules.

**Exit gate:** construction and crafting are usable in PlayMode; previews match committed placement; collision and shelter protection are correct; resources are charged exactly once; save/load reconstructs structures and inventories.

## Phase 4 — Local Saint Louis world generation

Steps:
1. Define a versioned, checksummed local city content release and validate schema, coordinate frame, units, bounds, counts, duplicate IDs, malformed geometry and resource limits before import.
2. Include terrain/elevation, road centrelines and classes, block/district hints, building footprints and evidence-based height classes, water, parks/green space, bridges, landmark overrides and gameplay-relevant places. No address search.
3. Create an Editor-only importer/validator. The shipped runtime reads local content only.
4. Generate terrain chunks, road meshes, sidewalks, building massing/facades, vegetation, landmark presentation, colliders and LOD locally and deterministically.
5. Separate visual meshes, collision proxies, navigation surfaces and gameplay feature identities.
6. Add district-specific art rules and reusable building archetypes; avoid one GameObject per source vertex/feature where batching or instancing is appropriate.
7. Build a representative downtown/residential slice first, then expand to the City of Saint Louis.

**Exit gate:** local Windows build runs without network access; downtown and residential districts are recognizable and navigable; landmark placement and road topology are credible; generation is deterministic; streaming and memory budgets are measured; no city content requires an address service.

## Phase 5 — Buildings and interiors

Steps:
1. Building archetype catalog and enterability policy by gameplay value.
2. Stable entrances, doors, interaction and transition handling.
3. Reusable interior templates and procedural room layouts where suitable.
4. Interior collision, lighting, navigation, containers, loot and resource anchors.
5. Persistent interior state, doors, containers, loot and damage/repair state.
6. Stream interior content independently from exterior presentation.

**Exit gate:** representative residential, commercial and landmark interiors can be entered/exited; state persists across save/load; exterior and interior streaming do not duplicate or lose identity.

## Phase 6 — Living world, threats and combat

Steps:
1. NPC definitions, stable identities, spawn/despawn policy and local population anchors.
2. AI perception, navigation, behavior state machines and schedules.
3. Wildlife and hostile encounter definitions; difficulty and spawn budgets.
4. Combat input, weapons/tools, damage pipeline, hit validation, status effects and death/drop lifecycle.
5. Dialogue, factions, reputation and relationship state.
6. Quest objectives, triggers, rewards and failure/recovery paths.
7. Economy, vendors, barter and progression hooks.

**Exit gate:** NPCs and threats behave predictably under streaming; combat and quests complete end-to-end; NPC/quest state persists; performance and population budgets are respected.

## Phase 7 — Persistence and progression hardening

Steps:
1. Versioned save envelope and per-module snapshots keyed by stable IDs.
2. Atomic writes, corruption detection, backup/rollback and explicit failure reporting.
3. Save migration tests across schema versions.
4. World-state persistence for harvested nodes, containers, construction, interiors, NPCs, quests and progression.
5. Respawn, death, recovery and new-game policies.
6. Deterministic restoration and compatibility tests.

**Exit gate:** save/load round-trips all required gameplay state; interrupted writes do not silently corrupt saves; old saves migrate or fail with a clear recoverable message.

## Phase 8 — City expansion, streaming and optimization

Steps:
1. Asynchronous local chunk streaming with cancellation, priorities, bounded concurrency and deterministic activation.
2. LOD groups, instancing/batching, occlusion strategy, pooled transient objects and simplified collision proxies.
3. Memory budgets for loaded/unloaded chunks, textures, meshes, audio and save caches.
4. Background generation/import work separated from main-thread Unity object creation.
5. Stress test dense downtown, residential blocks, parks and interior transitions.
6. Profile CPU, GPU, physics, draw calls, GC allocations, memory and load times on target hardware.
7. Add adaptive quality settings only where profiling shows value.

**Exit gate:** sustained target performance is demonstrated in representative worst-case scenes on target hardware; memory remains bounded during extended traversal; no recurring GC spikes or streaming stalls exceed agreed budgets.

## Phase 9 — Release and ongoing content pipeline

Steps:
1. Windows build automation, versioning, crash/error logging and release artifacts.
2. Input, graphics, accessibility and save settings.
3. Regression suite and full manual acceptance checklist.
4. Offline-install and no-network verification.
5. Licensing/provenance audit for all included source data, packages, assets, fonts and audio.
6. Release candidate validation and rollback procedure.
7. Document content authoring/import process so new neighborhoods, archetypes, NPCs, quests and systems can be added independently.

**Exit gate:** clean-machine Windows installation works offline; no critical/high defects; all release acceptance tests pass; package/license/provenance inventory is complete.

## Current implementation status (2027-01-01)

- **Phase 0:** substantially complete; legacy feature inventory and preservation matrix exist.
- **Phase 1:** partial. Project metadata and package pins exist; Force Text/Visible Meta settings are committed; every current Unity asset and folder under Assets has a committed .meta file with a unique deterministic GUID; the architecture verifier checks full metadata coverage and GUID uniqueness. The runtime now has 19 assemblies: ten engine-independent domain/world/contracts assemblies and nine Unity adapters. Contracts cover player movement, inventory, harvesting, survival, time, construction, local world blueprints, interaction validation/dispatch, and versioned module-owned save snapshots/storage boundaries. The .NET regression harness and new Unity EditMode tests cover interaction range/line-of-sight/dispatch and save snapshot immutability/identity validation. Centralized player input ownership, fixed-step settings restoration on disable/destroy, an Editor-only integration-scene generator, Windows Standalone target/Input System configuration in the generator, and initial PlayMode smoke tests for clock advancement, keyboard-driven player movement, survival initialization and timing-settings restoration exist. Architecture and engine-independent domain CI passed on commit 92a66d5294156914572323ee235ba86e949ea3cf, and the latest Editor-tooling/CI-path updates also passed static architecture verification. The plain-language Unity Editor validation checklist is now committed. The generator has not yet been run in Unity; Unity Editor compilation, EditMode/PlayMode execution, scene/physics validation and Windows build have not been verified.
- **Phase 2:** partial domain and adapter foundations exist for movement, camera, inventory, harvesting, health/hunger, clock, resting and shelter. No runnable scene, HUD, PlayMode verification, thirst, stamina, complete interaction UX, death/restart presentation or full playable loop yet.
- **Phase 3:** construction domain and service adapter exist. Build-mode UI/ghost, construction presentation/colliders, crafting and save persistence remain.
- **Phases 4–9:** planned, not complete.

## Current branch and review policy

Work is developed on unity/migration-foundation and reviewed through PR #1. Do not merge or claim playable completion until Unity Editor compilation, PlayMode acceptance and a Windows build are verified. The Three.js prototype remains available as a reference during the staged migration.


## Subject-matter references used

- [Unity 6.3 assembly definitions and test assemblies](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/script-compilation/assembly-definition-files/assembly-definitions-creating)
- [Input System update-mode selection](https://docs.unity.com/en-us/com.unity.inputsystem/manual/timing-select-mode)
- [Unity runtime asset-management choices](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/assets-managing-runtime/introduction)
- [Unity Test Framework and QA practices](https://unity.com/how-to/testing-and-quality-assurance-tips-unity-projects)
- [Unity profiling best practices](https://unity.com/how-to/best-practices-for-profiling-game-performance)

These references inform the engineering approach; the project still requires version-specific Editor verification and measured profiling on the actual target hardware.
