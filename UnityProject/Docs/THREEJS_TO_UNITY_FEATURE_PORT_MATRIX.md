# Three.js → Unity feature port matrix

This matrix records what must be preserved from the browser prototype and what is intentionally redesigned for the Saint Louis survival game. The Three.js implementation is a behavior reference, not the production runtime.

| Existing capability | Unity target | Status |
|---|---|---|
| Seeded forest terrain | Local Saint Louis world content; Unity-generated terrain and city presentation | Planned; forest terrain is not carried forward |
| Third-person WASD movement | CharacterController + camera-relative movement rules + orbit camera | Domain and adapters implemented; scene validation pending |
| Deterministic world generation | Versioned PCG32 streams derived from world seed and stable feature identity | Core implementation and tests added |
| Trees and rocks | Generic resource-node definitions/views that can represent trees, rubble, scrap, containers, or other city resources | Harvesting domain and Unity adapters added; world placement pending |
| Three-hit harvesting | Definition-driven hits, stable node identity, inventory-full protection | Implemented and domain-tested |
| Inventory | Capability-owned slot inventory with item definitions and module-owned persistence | Domain and Unity adapter added; HUD and save migration pending |
| Day/night cycle | Single authoritative 240-second world clock with typed phase-change event | Domain and Unity adapter added; lighting/weather presentation pending |
| Health and hunger | Isolated survival vitals/rules; 0.08 hunger drain, 0.25 starvation damage, 0.6944444 night-exposure damage | Domain and Unity adapter added |
| Berry eating | Interaction command consumes one configured food item and restores 18 hunger | Unity adapter added; content/UI validation pending |
| Interaction targeting and dispatch | Stable actor/target/action IDs, availability, range, line-of-sight and capability-owned handlers | Engine-independent interaction service and contract tests added; Unity raycast adapter integration pending |
| Thirst and drinking | Independent thirst vital, water sources, drink items and dehydration rules | Not yet ported |
| Stamina | Independent stamina pool, movement/action costs and recovery | Not yet ported |
| Crafting and equipment | Recipe definitions, stations, equipment, durability and repair | Not yet ported |
| Weather and exposure | Data-driven weather states, temperature/wetness exposure and shelter protection | Not yet ported |
| UI and feedback | HUD, inventory, interaction prompts, build-mode pointer, menus and accessibility settings | Not yet ported |
| City content and streaming | Local Saint Louis terrain, roads, blocks, buildings, landmarks, vegetation, LOD and bounded chunk streaming | Blueprint contract only; importer/generator pending |
| Buildings and interiors | Enterable archetypes, entrances, room templates, containers and persistent interior state | Not yet ported |
| NPCs, quests and factions | Stable NPC identities, schedules, dialogue, quest state, reputation and economy | Not yet ported |
| Wildlife, threats and combat | Spawn policy, perception, AI, damage pipeline, drops and encounter lifecycle | Not yet ported |
| Resting | Toggle on Z, shelter required, 8x world-time multiplier, 0.35 health/sec, movement/eating disabled | Unity adapter added; play-mode validation pending |
| Shelter protection | Stable shelter membership, overlap-safe exposure state, hide roof renderers while occupied | Unity adapters added; prefab/physics validation pending |
| Construction and starter shelter | Independent multi-structure domain service: 4m square floors, 6m walls, resource costs, dynamic roof fit, free starter shelter, stable structure/piece IDs | Domain rules and Unity service adapter implemented/tested; build-mode pointer UI, ghost visuals, and prefab/physics validation pending |
| Death screen/restart | Death state event, presentation flow, controlled restart/save policy | Not yet ported |
| Enemy definitions and AI | Separate content definitions, spawn policy, perception, behavior, damage, drops, and lifecycle modules | Not yet ported |
| Save/load | Versioned module-owned snapshots keyed by stable IDs; never GameObject or mesh IDs | Snapshot and atomic-store contracts plus contract tests added; serialization, storage, migrations and gameplay module implementations pending |
| Chunk visibility/performance | Local city chunk streaming, batched meshes, LOD, pooling, collision proxies, bounded memory | Architecture planned; implementation pending |

## Migration constraints

- Preserve existing survival tuning unless a separate game-design decision changes it.
- Replace the forest map with Saint Louis. Do not recreate a forest and then overlay city props.
- The shipped Unity runtime makes no external map/data requests. A reviewed local world package is imported during development and shipped as local content.
- Unity generates terrain/road/building/vegetation presentation from local content. Canonical road topology and persistent feature identities are data; meshes and GameObjects are disposable output.
- Accuracy is judged at playable scale: recognizable street layout, district character, building density, navigable roads, and landmarks. Survey-grade reconstruction is explicitly not a goal.
- Initial performance target: 60 fps on a GTX 1660-class Windows PC, with profiling and measured budgets before citywide rollout.
- Keep every capability independently testable and replaceable. No central GameManager or catch-all adapter assembly.
