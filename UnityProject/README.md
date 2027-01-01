# Saint Louis Survival — Unity production project

- Editor: Unity 6.3 LTS 6000.3.24f1
- Target: Windows PC, single-player first
- Initial performance target: 60 FPS on a GTX 1660-class PC
- Runtime network policy: no external map, tile, geocoding, place or gameplay-data requests
- World: local, versioned Saint Louis content presented and streamed procedurally by Unity
- Architecture: independent pure-C# gameplay/domain assemblies with thin Unity adapters

Open this folder in Unity Hub using the pinned Editor version. The Three.js prototype remains a behavioral reference during the staged migration.

## Current state

The repository contains the first migration foundation: stable identities, double-precision ENU world coordinates, deterministic random streams, survival/inventory/harvesting/construction/time/interaction/persistence domain contracts, separate Unity adapters, explicit text-serialization/visible-meta settings, committed .meta files for all current Unity assets/folders, an Editor-only integration-scene generator with Windows Standalone/Input System setup, EditMode coverage for interaction and save contracts, and initial PlayMode smoke tests for the clock, keyboard-driven movement, survival initialization, and fixed-step timing cleanup.

This is not yet a playable Unity build. The integration-scene generator has not yet been run in a Unity Editor, and there is not yet a committed playable scene, HUD, complete survival loop, city importer/generator, save/load implementation, or verified Unity Editor/PlayMode/Windows Player build.

## Build and verification policy

The pure C# regression harness runs without Unity. It does not prove that Unity scripts compile or that scenes/physics/input work. Unity Editor compilation, EditMode and PlayMode tests, and a Windows development build are mandatory gates before calling the project playable.

See the migration execution plan and feature port matrix in Docs for stage-by-stage scope and acceptance criteria. The first actual Unity Editor verification steps are in [the Unity Editor validation checklist](Docs/UNITY_EDITOR_VALIDATION_CHECKLIST.md).
