# Unity Editor validation checklist

This checklist is the first real-Editor gate for the migration foundation. It is intentionally separate from the .NET/architecture CI: passing GitHub CI does not prove Unity scripts compile, scenes work, or a Windows Player launches.

## Open and import the project

1. Open Unity Hub.
2. Add the existing project folder: `Game_Prototype/UnityProject`.
3. Use Unity Editor **6000.3.24f1** (Unity 6.3 LTS).
4. Allow Unity to resolve the pinned packages and finish importing assets.
5. Open **Window → General → Console**. Resolve every red error before continuing; warnings should be reviewed and documented rather than silently ignored.

## Generate the integration scene

1. In the Unity menu bar, select **STL → Setup → Create Survival Vertical Slice Scene**.
2. The setup tool saves `Assets/_Project/Scenes/SurvivalVerticalSlice.unity`, adds it to Build Settings, configures the Input System and selects Windows Standalone.
3. If Unity reloads scripts or asks to restart after changing the input/backend or build target, let it finish. If the scene was not created, run the setup menu command once more.
4. Open `Assets/_Project/Scenes/SurvivalVerticalSlice.unity`.
5. Confirm the Hierarchy contains **STL Runtime Systems**, **Prototype Ground**, **Player**, **Main Camera**, and **Directional Light**.

## Run automated Unity tests

1. Open **Window → General → Test Runner**.
2. Select **EditMode**, then run all tests. The interaction and save-contract tests should pass alongside coordinate and shelter tests.
3. Select **PlayMode**, then run all tests. The fixed-step lifecycle, world-clock, keyboard movement and survival initialization tests should pass.
4. Record any failing test name and the first meaningful Console exception. Do not treat the .NET CI result as a substitute for these Unity tests.

## Manually inspect the integration scene

1. Press **Play**.
2. Click once inside the Game view to lock the cursor.
3. Use **W, A, S, D** to move the capsule avatar. Confirm the camera follows smoothly.
4. Move the mouse to orbit the camera while the cursor is locked.
5. Press **Escape** to unlock the cursor.
6. Confirm the Console has no repeating exceptions and the FPS/Editor view remains responsive.

This is a foundation scene, not the full survival loop. It does not yet contain a HUD, harvestable city resources, a starter shelter, crafting, thirst/stamina, death/restart presentation, or city geometry. Eating, harvesting and resting are therefore not acceptance checks for this scene.

## Build and record the baseline

1. Open **File → Build Profiles** (or the Build Settings window exposed by the installed Unity version).
2. Confirm **Windows** is the active platform and the generated scene is included.
3. Create a **Development Build** for Windows x86-64.
4. Launch the generated Player executable and confirm it starts without a missing-scene or missing-assembly error.
5. Record Editor version, GPU/CPU, build size, initial memory use, average frame rate and any startup errors. Use the Unity Profiler for the initial CPU/GPU/memory baseline.

## Exit criteria

Phase 1 is not complete until:
- Unity Editor imports and compiles the project without errors.
- EditMode and PlayMode tests pass in the actual Unity Editor.
- The Windows development Player launches and the integration scene works.
- Runtime assemblies resolve, the offline runtime policy remains intact, and an initial build/memory profile is recorded.

Do not merge the migration PR or describe the Unity project as playable until these gates are met.
