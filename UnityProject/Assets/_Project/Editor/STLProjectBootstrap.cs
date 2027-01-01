using System.Collections.Generic;
using STL.Adapters.Unity.Building;
using STL.Adapters.Unity.Construction;
using STL.Adapters.Unity.Core;
using STL.Adapters.Unity.Harvesting;
using STL.Adapters.Unity.Inventory;
using STL.Adapters.Unity.Player;
using STL.Adapters.Unity.Survival;
using STL.Adapters.Unity.Time;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace STL.Editor
{
    /// <summary>
    /// Creates a deterministic, minimal integration scene for validating the migrated runtime adapters.
    /// This is editor-only tooling; it does not own gameplay rules or ship in player builds.
    /// </summary>
    public static class STLProjectBootstrap
    {
        private const string SceneDirectory = "Assets/_Project/Scenes";
        private const string ScenePath = SceneDirectory + "/SurvivalVerticalSlice.unity";

        [MenuItem("STL/Setup/Create Survival Vertical Slice Scene")]
        public static void CreateSurvivalVerticalSliceScene()
        {
            EnsureFolder("Assets/_Project", "Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject systems = new GameObject("STL Runtime Systems");
            systems.SetActive(false);
            systems.AddComponent<FixedSimulationRateAdapter>();
            WorldClockRuntimeAdapter clock = systems.AddComponent<WorldClockRuntimeAdapter>();
            InventoryRuntimeAdapter inventory = systems.AddComponent<InventoryRuntimeAdapter>();
            SurvivalRuntimeAdapter survival = systems.AddComponent<SurvivalRuntimeAdapter>();
            systems.AddComponent<HarvestingRuntimeAdapter>();
            ConstructionRuntimeAdapter construction = systems.AddComponent<ConstructionRuntimeAdapter>();

            SetObjectReference(survival, "worldClock", clock);
            SetObjectReference(construction, "inventory", inventory);
            systems.SetActive(true);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Prototype Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            ground.isStatic = true;

            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            GameObject avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            avatar.name = "Player Visual";
            avatar.transform.SetParent(player.transform, false);
            avatar.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            avatar.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            UnityEngine.Object.DestroyImmediate(avatar.GetComponent<Collider>());
            PlayerInputAdapter input = player.AddComponent<PlayerInputAdapter>();
            ShelterMembershipAdapter shelterMembership = player.AddComponent<ShelterMembershipAdapter>();
            PlayerMotorAdapter motor = player.AddComponent<PlayerMotorAdapter>();
            PlayerInteractionAdapter interaction = player.AddComponent<PlayerInteractionAdapter>();

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1200f;
            ThirdPersonCameraAdapter cameraRig = cameraObject.AddComponent<ThirdPersonCameraAdapter>();
            cameraRig.SetTarget(player.transform);

            SetObjectReference(cameraRig, "playerInput", input);
            SetObjectReference(shelterMembership, "survival", survival);
            SetObjectReference(motor, "cameraRig", cameraRig);
            SetObjectReference(motor, "playerInput", input);
            SetObjectReference(motor, "survival", survival);
            SetObjectReference(interaction, "viewCamera", camera);
            SetObjectReference(interaction, "playerInput", input);
            SetObjectReference(interaction, "inventory", inventory);
            SetObjectReference(interaction, "survival", survival);

            cameraObject.transform.position = new Vector3(0f, 4f, -8.5f);
            cameraObject.transform.LookAt(player.transform.position + Vector3.up * 1.35f);

            GameObject lightObject = new GameObject("Directional Light");
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.45f, 0.5f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.58f, 0.66f, 0.72f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 420f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            // Preserve scenes configured by the project or other tools. Replace only this
            // generated scene entry, enabling it exactly once.
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();
            bool generatedSceneIncluded = false;
            foreach (EditorBuildSettingsScene existingScene in EditorBuildSettings.scenes)
            {
                if (existingScene.path == ScenePath)
                {
                    if (!generatedSceneIncluded)
                    {
                        buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                        generatedSceneIncluded = true;
                    }
                    continue;
                }

                buildScenes.Add(existingScene);
            }

            if (!generatedSceneIncluded)
                buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));

            EditorBuildSettings.scenes = buildScenes.ToArray();

            // Apply platform settings only after the scene is safely saved: switching build targets
            // can trigger an Editor reload on machines currently targeting another platform.
            PlayerSettings.activeInputHandler = PlayerSettings.ActiveInputHandler.InputSystemPackage;
            PlayerSettings.productName = "Saint Louis Survival";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new System.InvalidOperationException("Unity could not switch to the Windows Standalone build target.");

            Selection.activeGameObject = player;
            Debug.Log("Created the STL survival integration scene. This is a foundation scene, not the complete playable vertical slice.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static void SetObjectReference(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new System.InvalidOperationException(
                    $"Expected serialized field '{propertyName}' on {target.GetType().Name}.");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
