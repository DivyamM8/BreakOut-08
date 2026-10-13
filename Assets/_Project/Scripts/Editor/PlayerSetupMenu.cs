using BreakOut08.Core;
using BreakOut08.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 1 one-click setup: creates the player movement config, the Player prefab and the
    /// Sandbox_Player test scene. Existing assets are never overwritten; delete one to have it recreated.
    /// </summary>
    public static class PlayerSetupMenu
    {
        private const string ConfigPath = "Assets/_Project/Config/PlayerMovementConfig.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox_Player.unity";
        private const string MaterialsFolder = "Assets/_Project/Materials/Sandbox";

        [MenuItem("BreakOut08/Phase 1/Build Player and Sandbox")]
        private static void BuildPlayerAndSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            PlayerMovementConfig config = GetOrCreateConfig();
            GameObject playerPrefab = GetOrCreatePlayerPrefab(config);
            CreateSandboxScene(playerPrefab);
        }

        private static PlayerMovementConfig GetOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(ConfigPath);
            if (config != null)
            {
                Debug.Log($"[PlayerSetup] Using existing {ConfigPath}");
                return config;
            }

            config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlayerSetup] Created {ConfigPath}");
            return config;
        }

        private static GameObject GetOrCreatePlayerPrefab(PlayerMovementConfig config)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null)
            {
                Debug.Log($"[PlayerSetup] Using existing {PrefabPath}");
                return existing;
            }

            var root = new GameObject("Player");
            root.tag = "Player";
            var controller = root.AddComponent<CharacterController>();
            controller.height = config.StandingHeight;
            controller.radius = config.Radius;
            controller.center = new Vector3(0f, config.StandingHeight * 0.5f, 0f);
            controller.slopeLimit = config.SlopeLimit;
            controller.stepOffset = config.StepOffset;
            controller.skinWidth = config.SkinWidth;
            root.AddComponent<PlayerInputReader>();
            var firstPerson = root.AddComponent<FirstPersonController>();
            root.AddComponent<CursorLock>();

            var cameraObject = new GameObject("PlayerCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, config.StandingHeight - config.EyeOffsetFromTop, 0f);
            var playerCamera = cameraObject.AddComponent<Camera>();
            playerCamera.fieldOfView = config.FieldOfView;
            playerCamera.nearClipPlane = 0.05f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var serialized = new SerializedObject(firstPerson);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("playerCamera").objectReferenceValue = playerCamera;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var interactor = root.AddComponent<PlayerInteractor>();
            var interactorSerialized = new SerializedObject(interactor);
            interactorSerialized.FindProperty("view").objectReferenceValue = playerCamera;
            interactorSerialized.ApplyModifiedPropertiesWithoutUndo();

            var freeCamera = root.AddComponent<DebugFreeCamera>();
            var freeCameraSerialized = new SerializedObject(freeCamera);
            freeCameraSerialized.FindProperty("input").objectReferenceValue = root.GetComponent<PlayerInputReader>();
            freeCameraSerialized.FindProperty("player").objectReferenceValue = firstPerson;
            freeCameraSerialized.FindProperty("playerCamera").objectReferenceValue = playerCamera;
            freeCameraSerialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[PlayerSetup] Created {PrefabPath}");
            return prefab;
        }

        private static void CreateSandboxScene(GameObject playerPrefab)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.Log($"[PlayerSetup] {ScenePath} already exists; skipped. Delete it to rebuild.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightObject = new GameObject("Directional Light");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Material floorMaterial = BlockoutGeometry.GetOrCreateLitMaterial(MaterialsFolder, "Sandbox_Floor", new Color(0.25f, 0.25f, 0.27f));
            Material wallMaterial = BlockoutGeometry.GetOrCreateLitMaterial(MaterialsFolder, "Sandbox_Wall", new Color(0.45f, 0.45f, 0.48f));
            Material obstacleMaterial = BlockoutGeometry.GetOrCreateLitMaterial(MaterialsFolder, "Sandbox_Obstacle", new Color(0.55f, 0.62f, 0.7f));

            Transform course = new GameObject("Sandbox").transform;
            BuildCourse(course, floorMaterial, wallMaterial, obstacleMaterial);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -16f), Quaternion.identity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[PlayerSetup] Created {ScenePath}");
        }

        private static void BuildCourse(Transform parent, Material floor, Material wall, Material obstacle)
        {
            const float wallHeight = 3f;
            const float wallThickness = 0.3f;

            // 40 x 40 m floor (top surface at y = 0) surrounded by walls.
            BlockoutGeometry.Box(parent, "Floor", new Vector3(-20f, -1f, -20f), new Vector3(20f, 0f, 20f), floor);
            BlockoutGeometry.Box(parent, "Wall_North", new Vector3(-20.3f, 0f, 20f), new Vector3(20.3f, wallHeight, 20.3f), wall);
            BlockoutGeometry.Box(parent, "Wall_South", new Vector3(-20.3f, 0f, -20.3f), new Vector3(20.3f, wallHeight, -20f), wall);
            BlockoutGeometry.Box(parent, "Wall_East", new Vector3(20f, 0f, -20f), new Vector3(20.3f, wallHeight, 20f), wall);
            BlockoutGeometry.Box(parent, "Wall_West", new Vector3(-20.3f, 0f, -20f), new Vector3(-20f, wallHeight, 20f), wall);

            // Single steps: 0.1-0.3 m are walked up automatically, 0.4 m needs a jump.
            float[] stepHeights = { 0.1f, 0.2f, 0.3f, 0.4f };
            for (int i = 0; i < stepHeights.Length; i++)
            {
                float x = -17f + 3f * i;
                BlockoutGeometry.Box(parent, $"Step_{stepHeights[i]:0.0}m", new Vector3(x, 0f, -10f), new Vector3(x + 2f, stepHeights[i], -8f), obstacle);
            }

            // Jump boxes: 0.5 and 0.9 m can be jumped onto, 1.2 m cannot.
            float[] boxHeights = { 0.5f, 0.9f, 1.2f };
            for (int i = 0; i < boxHeights.Length; i++)
            {
                float x = -4f + 3f * i;
                BlockoutGeometry.Box(parent, $"JumpBox_{boxHeights[i]:0.0}m", new Vector3(x, 0f, -10f), new Vector3(x + 2f, boxHeights[i], -8f), obstacle);
            }

            // Ramps: 20° and 40° are walkable, 50° is steeper than the slope limit.
            float[] rampAngles = { 20f, 40f, 50f };
            for (int i = 0; i < rampAngles.Length; i++)
                Ramp(parent, $"Ramp_{rampAngles[i]:0}deg", -15.5f + 4f * i, -4f, rampAngles[i], 6f, obstacle);

            // Full flight of stairs rising one floor (4 m): 20 steps of 0.2 m rise, 0.3 m run.
            Transform stairs = new GameObject("Stairs_4m").transform;
            stairs.SetParent(parent, false);
            for (int i = 0; i < 20; i++)
            {
                float z = -4f + 0.3f * i;
                BlockoutGeometry.Box(stairs, $"Stair_{i + 1:00}", new Vector3(4f, 0f, z), new Vector3(6f, 0.2f * (i + 1), z + 0.3f), obstacle);
            }
            BlockoutGeometry.Box(stairs, "Landing", new Vector3(4f, 0f, 2f), new Vector3(8f, 4f, 6f), wall);

            // Crouch tunnel: 1.3 m clearance, too low to stand in.
            Transform tunnel = new GameObject("CrouchTunnel").transform;
            tunnel.SetParent(parent, false);
            BlockoutGeometry.Box(tunnel, "Side_Left", new Vector3(11f, 0f, -4f), new Vector3(11.3f, 1.5f, 4f), wall);
            BlockoutGeometry.Box(tunnel, "Side_Right", new Vector3(13f, 0f, -4f), new Vector3(13.3f, 1.5f, 4f), wall);
            BlockoutGeometry.Box(tunnel, "Ceiling", new Vector3(11f, 1.3f, -4f), new Vector3(13.3f, 1.5f, 4f), wall);

            // Wall with a 1.2 m and a 0.9 m wide doorway.
            Transform doorways = new GameObject("DoorwayWall").transform;
            doorways.SetParent(parent, false);
            BlockoutGeometry.Box(doorways, "Segment_West", new Vector3(-20f, 0f, 12f), new Vector3(-6.6f, wallHeight, 12f + wallThickness), wall);
            BlockoutGeometry.Box(doorways, "Lintel_1.2m", new Vector3(-6.6f, 2.2f, 12f), new Vector3(-5.4f, wallHeight, 12f + wallThickness), wall);
            BlockoutGeometry.Box(doorways, "Segment_Middle", new Vector3(-5.4f, 0f, 12f), new Vector3(5.55f, wallHeight, 12f + wallThickness), wall);
            BlockoutGeometry.Box(doorways, "Lintel_0.9m", new Vector3(5.55f, 2.1f, 12f), new Vector3(6.45f, wallHeight, 12f + wallThickness), wall);
            BlockoutGeometry.Box(doorways, "Segment_East", new Vector3(6.45f, 0f, 12f), new Vector3(20f, wallHeight, 12f + wallThickness), wall);
        }

        private static void Ramp(Transform parent, string name, float centerX, float startZ, float angle, float length, Material material)
        {
            const float thickness = 0.2f;
            float radians = angle * Mathf.Deg2Rad;

            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            ramp.transform.SetParent(parent, false);
            ramp.transform.localPosition = new Vector3(centerX, 0.5f * length * Mathf.Sin(radians), startZ + 0.5f * length * Mathf.Cos(radians));
            ramp.transform.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            ramp.transform.localScale = new Vector3(3f, thickness, length);
            ramp.GetComponent<MeshRenderer>().sharedMaterial = material;
            ramp.isStatic = true;
        }
    }
}
