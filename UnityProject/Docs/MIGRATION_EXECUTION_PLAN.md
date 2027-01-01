# Unity migration execution plan

**Target:** Windows PC, single-player first.  
**Editor baseline:** Unity 6.3 LTS, 6000.3.24f1.  
**Legacy source:** the Three.js implementation in the repository root remains a feature reference until each capability is migrated and verified.  
**Architecture authority:** https://github.com/aigamedev1984/STL/blob/main/docs/UNITY_SURVIVAL_GAME_ARCHITECTURE.md

## Product priority

This is a survival RPG set in Saint Louis, not a GIS viewer. The migration is judged by playable survival features, city recognizability, traversal, interiors, and extensibility—not survey-grade measurement.

The game must not make runtime network calls for map, tile, geocoding, place, or gameplay data. All required city inputs and content ship locally with the game. Unity Editor tooling may import a reviewed local world package during development; the shipped player only reads local content. No address search or geocoding feature is planned.

## World-generation model

Keep three representations separate:

1. **Local city source content:** versioned offline city blueprint and terrain/feature data, packaged with the game. It is data, not live service access.
2. **Gameplay world:** stable feature identities, entrances, interior templates, resource/loot placements, NPC anchors, construction ownership, and persistent state. It is independently authored and saved.
3. **Unity presentation world:** generated locally by Unity from the installed content and gameplay state. Terrain meshes, road surfaces, building massing/facades, vegetation, colliders, and LOD are rebuildable output.

Unity performs procedural presentation generation from deterministic seeds and local definitions. It must not invent road topology or move canonical footprints to create visual variety. Building height and style retain evidence classes; unknown values use controlled game-scale massing. Curated landmarks receive authored overrides. No network client is included in the runtime assembly graph.

## Survival-first migration sequence

1. **Foundation (in progress):** pinned Unity project, assembly boundaries, stable IDs, coordinate values, deterministic RNG, survival rules, inventory, world clock, camera-relative movement rules, Unity coordinate adapter, offline city blueprint contract, and automated domain/architecture tests.
2. **Playable survival slice (in progress):** third-person CharacterController motor and camera adapters, 60 Hz fixed-step configuration with an eight-step catch-up cap, independent world-clock and survival adapters, inventory, persistent harvesting service, resource-node views, eating, toggle-based resting, and overlapping shelter membership/roof visibility. Remaining: Unity test scene, city terrain collision, HUD, authored resource definitions, build mode, death/restart presentation, and player verification.
3. **Shelter and construction (domain in progress):** 4m grid, square floors, 6m walls, resource costs, separate structure identities, dynamic roof fit, starter shelter, enter/exit/resting, collision and player visibility rules. Remaining: mouse-pointer build UI, ghost placement, construction mesh presentation, and save persistence.
4. **City gameplay slice:** local Saint Louis downtown/residential source content, deterministic Unity terrain/road/building generation, street traversal, district variation, and recognizable landmarks.
5. **Buildings and interiors:** separate entrances, enterability policy, interior templates, room generation, doors, containers, and persistent interior state.
6. **Threats and combat:** data-driven enemy definitions, spawn policy, AI/perception, damage pipeline, drops, and encounter lifecycle.
7. **World persistence and expansion:** module-owned save snapshots, migration, streaming, NPCs, quests, economy, weather, factions, and additional city districts.

The order intentionally brings survival gameplay forward. City data quality is sufficient when the city is recognizable and navigable at game scale; detailed survey-grade reconstruction is not a release gate.

## Engineering rules

- Domain/application code has no UnityEngine dependency. Unity adapters translate input, physics, rendering, and persistence ports.
- Unity adapters are split into per-capability assemblies (Player, Inventory, Harvesting, Survival, Time, Building, World, Core); do not recreate a single catch-all adapter assembly.
- Each capability owns its state and invariants. Cross-capability writes use explicit commands/use cases; facts are communicated through typed events.
- No monolithic GameManager. A composition root wires modules but does not own game rules.
- No GameObject, Transform, mesh index, tile coordinate, or scene path is used as persistent identity.
- Randomness uses named deterministic streams derived from world seed, stable feature identity, and content version; unrelated feature additions must not reshuffle existing placements.
- Runtime state is not stored in ScriptableObject assets. Those assets define immutable authored content; saves serialize module-owned DTOs.
- Unity presentation meshes/colliders/LODs are generated outputs. They never become geographic or gameplay truth.
- Streaming, cancellation, cache lifetime, allocation ceilings, and performance budgets are explicit before city-scale rollout.
- Do not add DOTS/ECS, multiplayer, paid services, or paid assets without a measured/product justification and explicit approval.
- Preserve the existing forest prototype's working rules and feature values during port; tune them only as a separately documented game-design change.

## Feature migration tracking

See [Three.js to Unity feature port matrix](THREEJS_TO_UNITY_FEATURE_PORT_MATRIX.md) for the complete capability-by-capability preservation and redesign checklist.

## Current implementation

The current migration branch adds Unity project metadata and engine-independent foundations for stable IDs, double-precision world points, deterministic PCG32 random streams, survival vitals/rules, bounded inventory, persistent resource harvesting, world clock, camera-relative player movement rules, and a local city blueprint contract. Unity adapters are split by capability and provide coordinate conversion, third-person camera/movement, fixed 60 Hz timing, survival/world-clock integration, inventory and harvesting bridges, eating/rest controls, and shelter protection/roof visibility. The source project is not yet a playable Unity build. Automated .NET regression verification is added so core rules can be checked without requiring a paid Unity CI license.

## Known validation boundary

The .NET regression harness verifies pure C# contracts only. A static CI guard checks assembly acyclicity, engine-independent domain boundaries, and absence of runtime networking APIs. Unity EditMode tests cover coordinate conversion and shelter membership, but have not yet been executed in a Unity Editor. These checks do not replace Unity Editor compilation, scene validation, physics tests, graphics profiling, or Windows player testing. Those remain required before calling the migration playable.
