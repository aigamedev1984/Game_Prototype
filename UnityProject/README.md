# Saint Louis Survival — Unity project

This is the production Unity migration of the Three.js survival prototype.

- Editor: Unity 6.3 LTS 6000.3.24f1
- Target: Windows PC, single-player first
- Runtime network policy: no external map, tile, geocoding, or gameplay-data requests
- Map: loaded from local, versioned game content and procedurally presented by Unity; procedural variation never changes stable geography
- Code boundaries: pure C# domain assemblies are independent of UnityEngine; Unity components are adapters/presentation only

Open this folder in Unity Hub. The existing Three.js implementation remains in the repository as a migration reference until feature parity is verified.

The first migration slice ports stable identity/coordinates, deterministic random streams, survival vitals/rules, inventory, and the authoritative world clock. Player control, local city generation, harvesting, building, enemies, save persistence, and UI are migrated in separate capabilities rather than combined in a central GameManager.

No Unity Editor build is claimed until the project is opened and validated with the pinned Editor version.
