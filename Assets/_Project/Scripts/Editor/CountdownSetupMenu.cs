using BreakOut08.Core;
using BreakOut08.Timer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 6 one-click setup (BreakOut08 > Phase 6 > Set Up Countdown):
    /// creates GameRules, the WallClock prefab and its materials, tags the player prefab "Player",
    /// and adds Level/Systems/CountdownTimer to the open scene. Then run Build Building to place and connect the clocks.
    /// The WallClock prefab is generated output and is rebuilt on every run; GameRules and the materials are kept.
    /// </summary>
    public static class CountdownSetupMenu
    {
        public const string WallClockPrefabPath = "Assets/_Project/Prefabs/Props/WallClock.prefab";
        private const string GameRulesPath = "Assets/_Project/Config/GameRules.asset";
        private const string MaterialFolder = "Assets/_Project/Materials/Props";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string PlayerTag = "Player";
        private const string LevelRootName = "Level";
        private const string SystemsName = "Systems";

        // Clock layout (m): the housing sits on the wall surface (z = 0) and the display faces local +Z.
        // Digit positions are given as the viewer sees them (left to right); FaceBox mirrors them into local space.
        private const float ClockHeight = 2.6f;
        private const float HousingWidth = 1.2f;
        private const float HousingHeight = 0.46f;
        private const float HousingDepth = 0.08f;
        private const float DigitWidth = 0.17f;
        private const float DigitHeight = 0.3f;
        private const float SegmentThickness = 0.028f;
        private const float SegmentDepth = 0.006f;
        private const float ColonOffset = 0.065f;
        private static readonly float[] DigitCentres = { -0.42f, -0.21f, 0.21f, 0.42f };

        [MenuItem("BreakOut08/Phase 6/Set Up Countdown")]
        private static void SetUpCountdown()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[CountdownSetup] Save the open scene first.");
                return;
            }

            GameRules rules = GetOrCreateRules();
            BuildWallClockPrefab();
            TagPlayerPrefab();
            EnsureTimer(scene, rules);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CountdownSetup] Done. Now run BreakOut08 > Build Building to place the wall clocks and the start trigger.");
        }

        private static GameRules GetOrCreateRules()
        {
            var rules = AssetDatabase.LoadAssetAtPath<GameRules>(GameRulesPath);
            if (rules != null)
                return rules;

            rules = ScriptableObject.CreateInstance<GameRules>();
            AssetDatabase.CreateAsset(rules, GameRulesPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CountdownSetup] Created {GameRulesPath}");
            return rules;
        }

        private static void TagPlayerPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[CountdownSetup] {PlayerPrefabPath} is missing; the start trigger needs a player tagged '{PlayerTag}'.");
                return;
            }
            if (prefab.CompareTag(PlayerTag))
                return;

            prefab.tag = PlayerTag;
            PrefabUtility.SavePrefabAsset(prefab);
            Debug.Log($"[CountdownSetup] Tagged {PlayerPrefabPath} as '{PlayerTag}'.");
        }

        private static void EnsureTimer(Scene scene, GameRules rules)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<CountdownTimer>(true) != null)
                    return;
            }

            Transform level = BuildingBuilder.GetOrCreateRoot(scene, LevelRootName);
            Transform systems = level.Find(SystemsName);
            if (systems == null)
                systems = BlockoutGeometry.Group(level, SystemsName);

            var timerObject = new GameObject(nameof(CountdownTimer));
            timerObject.transform.SetParent(systems, false);
            var timer = timerObject.AddComponent<CountdownTimer>();
            var serialized = new SerializedObject(timer);
            serialized.FindProperty("rules").objectReferenceValue = rules;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[CountdownSetup] Added {LevelRootName}/{SystemsName}/{nameof(CountdownTimer)} to {scene.path}.");
        }

        private static void BuildWallClockPrefab()
        {
            Material housing = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Clock_Housing", new Color(0.05f, 0.05f, 0.055f), 0.6f, 0.4f);
            // A bright, almost pure HDR red: green and blue stay near zero so ACES tonemapping keeps it red, not orange.
            Material lit = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Clock_SegmentLit", new Color(0.4f, 0f, 0f), new Color(5f, 0.025f, 0.012f));
            Material unlit = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Clock_SegmentUnlit", new Color(0.025f, 0.006f, 0.006f), 0f, 0.3f);

            var root = new GameObject("WallClock");
            try
            {
                float halfWidth = HousingWidth * 0.5f;
                float halfHeight = HousingHeight * 0.5f;
                BlockoutGeometry.Box(root.transform, "Housing", new Vector3(-halfWidth, ClockHeight - halfHeight, 0f),
                    new Vector3(halfWidth, ClockHeight + halfHeight, HousingDepth), housing, false);

                Transform face = BlockoutGeometry.Group(root.transform, "Face");
                var segments = new Renderer[WallClockDisplay.DigitCount * WallClockDisplay.SegmentsPerDigit];
                for (int digit = 0; digit < WallClockDisplay.DigitCount; digit++)
                {
                    for (int segment = 0; segment < WallClockDisplay.SegmentsPerDigit; segment++)
                        segments[digit * WallClockDisplay.SegmentsPerDigit + segment] = Segment(face, digit, segment, unlit);
                }

                const float dotSize = 0.024f;
                var colonDots = new Renderer[2];
                for (int i = 0; i < 2; i++)
                {
                    float y = ClockHeight + (i == 0 ? ColonOffset : -ColonOffset);
                    colonDots[i] = FaceBox(face, $"Colon_{i}", new Vector2(-dotSize * 0.5f, y - dotSize * 0.5f), new Vector2(dotSize * 0.5f, y + dotSize * 0.5f), lit);
                }

                var display = root.AddComponent<WallClockDisplay>();
                var serialized = new SerializedObject(display);
                SerializedProperty segmentProperty = serialized.FindProperty("segments");
                segmentProperty.arraySize = segments.Length;
                for (int i = 0; i < segments.Length; i++)
                    segmentProperty.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
                SerializedProperty colonProperty = serialized.FindProperty("colonDots");
                colonProperty.arraySize = colonDots.Length;
                for (int i = 0; i < colonDots.Length; i++)
                    colonProperty.GetArrayElementAtIndex(i).objectReferenceValue = colonDots[i];
                serialized.FindProperty("litMaterial").objectReferenceValue = lit;
                serialized.FindProperty("unlitMaterial").objectReferenceValue = unlit;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                BlockoutGeometry.EnsureFolder("Assets/_Project/Prefabs/Props");
                PrefabUtility.SaveAsPrefabAsset(root, WallClockPrefabPath);
                Debug.Log($"[CountdownSetup] Built {WallClockPrefabPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>One segment (0-6 = a-g) of a digit, as a thin box on the clock face.</summary>
        private static Renderer Segment(Transform face, int digit, int segment, Material material)
        {
            float cx = DigitCentres[digit];
            float cy = ClockHeight;
            float halfW = DigitWidth * 0.5f;
            float halfH = DigitHeight * 0.5f;
            float t = SegmentThickness;
            float halfT = t * 0.5f;

            // Horizontal segments span the digit width; vertical ones span half its height.
            Vector2 min;
            Vector2 max;
            switch (segment)
            {
                case 0: min = new Vector2(cx - halfW + t, cy + halfH - t); max = new Vector2(cx + halfW - t, cy + halfH); break;
                case 1: min = new Vector2(cx + halfW - t, cy + halfT); max = new Vector2(cx + halfW, cy + halfH - t); break;
                case 2: min = new Vector2(cx + halfW - t, cy - halfH + t); max = new Vector2(cx + halfW, cy - halfT); break;
                case 3: min = new Vector2(cx - halfW + t, cy - halfH); max = new Vector2(cx + halfW - t, cy - halfH + t); break;
                case 4: min = new Vector2(cx - halfW, cy - halfH + t); max = new Vector2(cx - halfW + t, cy - halfT); break;
                case 5: min = new Vector2(cx - halfW, cy + halfT); max = new Vector2(cx - halfW + t, cy + halfH - t); break;
                default: min = new Vector2(cx - halfW + t, cy - halfT); max = new Vector2(cx + halfW - t, cy + halfT); break;
            }
            return FaceBox(face, $"Digit{digit}_{(char)('A' + segment)}", min, max, material);
        }

        /// <summary>
        /// A thin box on the clock face. x is given as the viewer sees it; the viewer looks along local -Z, so their
        /// right is local -X and x is mirrored here (otherwise the digits read backwards and flipped).
        /// </summary>
        private static Renderer FaceBox(Transform face, string boxName, Vector2 min, Vector2 max, Material material)
        {
            GameObject box = BlockoutGeometry.Box(face, boxName, new Vector3(-min.x, min.y, HousingDepth),
                new Vector3(-max.x, max.y, HousingDepth + SegmentDepth), material, false);
            var boxRenderer = box.GetComponent<MeshRenderer>();
            boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            box.isStatic = false;
            return boxRenderer;
        }
    }
}
