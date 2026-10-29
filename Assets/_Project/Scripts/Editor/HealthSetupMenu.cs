using System.IO;
using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Items;
using BreakOut08.Player;
using BreakOut08.UI;
using BreakOut08.Weapons;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 15 one-click setup (BreakOut08 > Phase 15 > Set Up Health), run with Main open after Phase 14's setup:
    /// - builds the pickup prefabs (medkit, pistol ammo box, primary ammo can) from boxes into Prefabs/Props/Pickups;
    /// - adds PlayerHealth to the player prefab;
    /// - adds Level/Systems/RespawnController with its "YOU WENT DOWN" overlay (Level/UI/RespawnCanvas);
    /// - builds Level/UI/HealthHudCanvas (health bar, number, medkits, red damage edges); both canvases rebuilt every run;
    /// - connects the Game Over screen's title and subtitle (for "YOU DIED");
    /// - generates the heartbeat and respawn sting and fills the new AudioConfig clips;
    /// - rebuilds the building, which places the supplies and the checkpoints.
    /// </summary>
    public static class HealthSetupMenu
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GameRulesPath = "Assets/_Project/Config/GameRules.asset";
        private const string PickupFolder = "Assets/_Project/Prefabs/Props/Pickups";
        private const string MaterialFolder = "Assets/_Project/Materials/Props/Pickups";
        private const string DamageEdgesPath = "Assets/_Project/Art/VFX/Damage_Edges.png";
        private const string HudName = "HealthHudCanvas";
        private const string RespawnCanvasName = "RespawnCanvas";

        internal static string PickupPrefabPath(Pickup.Kind kind)
        {
            switch (kind)
            {
                case Pickup.Kind.Medkit: return $"{PickupFolder}/Medkit.prefab";
                case Pickup.Kind.PistolAmmo: return $"{PickupFolder}/Ammo_Pistol.prefab";
                default: return $"{PickupFolder}/Ammo_Primary.prefab";
            }
        }

        [MenuItem("BreakOut08/Phase 15/Set Up Health")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path) || Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[HealthSetup] Open and save Main first (and import TMP Essential Resources).");
                return;
            }
            var rules = AssetDatabase.LoadAssetAtPath<GameRules>(GameRulesPath);
            var gameState = GameOverSetupMenu.FindInScene<GameStateController>(scene);
            if (rules == null || gameState == null)
            {
                Debug.LogError("[HealthSetup] Main needs GameRules and the GameStateController (Phase 6 and Phase 7 setups).");
                return;
            }

            SoundSetupMenu.GenerateSounds();
            AssetDatabase.Refresh();
            SoundSetupMenu.ApplyImportSettings();
            AudioConfig audio = SoundSetupMenu.GetOrCreateConfig();
            SoundSetupMenu.FillConfig(audio);

            BuildPickups();
            AddHealthToPlayerPrefab(rules);

            var health = GameOverSetupMenu.FindInScene<PlayerHealth>(scene);
            if (health == null)
            {
                Debug.LogError("[HealthSetup] No player with PlayerHealth in the scene.");
                return;
            }
            Transform level = BuildingBuilder.GetOrCreateRoot(scene, "Level");
            Transform systems = GameOverSetupMenu.GetOrCreateChild(level, "Systems");
            Transform ui = GameOverSetupMenu.GetOrCreateChild(level, "UI");
            CanvasGroup overlay = BuildRespawnCanvas(ui);
            SetUpRespawnController(systems, rules, gameState, health, overlay);
            BuildHud(ui, health);
            WireGameOverTexts(ui);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[HealthSetup] Pickups, player health, respawn, health HUD and sounds set up.");
            BuildingBuilder.BuildBuilding();
        }

        // ---------------------------------------------------------------- Pickups

        private static void BuildPickups()
        {
            BlockoutGeometry.EnsureFolder(PickupFolder);
            Material white = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Medkit_White", new Color(0.86f, 0.86f, 0.82f), 0f, 0.35f);
            Material red = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Medkit_Red", new Color(0.75f, 0.06f, 0.05f), 0f, 0.35f);
            Material olive = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Ammo_Olive", new Color(0.24f, 0.27f, 0.15f), 0.4f, 0.35f);
            Material dark = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Ammo_Dark", new Color(0.12f, 0.12f, 0.11f), 0.6f, 0.4f);
            Material yellow = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Ammo_Yellow", new Color(0.85f, 0.65f, 0.1f), 0f, 0.3f);
            Material brass = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Ammo_Brass", new Color(0.78f, 0.6f, 0.25f), 0.9f, 0.6f);

            // Each pickup's front (label, cross) faces local +Z, into the room.
            SavePickup(Pickup.Kind.Medkit, root =>
            {
                B(root, "Case", -0.18f, 0f, -0.12f, 0.18f, 0.13f, 0.12f, white);
                B(root, "Lid_Seam", -0.185f, 0.085f, -0.125f, 0.185f, 0.095f, 0.125f, dark);
                B(root, "Cross_Top_A", -0.07f, 0.13f, -0.025f, 0.07f, 0.135f, 0.025f, red);
                B(root, "Cross_Top_B", -0.025f, 0.13f, -0.07f, 0.025f, 0.135f, 0.07f, red);
                B(root, "Cross_Front_A", -0.05f, 0.03f, 0.12f, 0.05f, 0.065f, 0.125f, red);
                B(root, "Cross_Front_B", -0.0175f, 0.0125f, 0.12f, 0.0175f, 0.0825f, 0.125f, red);
                B(root, "Handle", -0.06f, 0.135f, -0.015f, 0.06f, 0.16f, 0.015f, dark);
                B(root, "Latch_L", -0.12f, 0.07f, 0.12f, -0.09f, 0.1f, 0.13f, dark);
                B(root, "Latch_R", 0.09f, 0.07f, 0.12f, 0.12f, 0.1f, 0.13f, dark);
            }, new Vector3(0.38f, 0.17f, 0.27f));

            SavePickup(Pickup.Kind.PistolAmmo, root =>
            {
                B(root, "Box", -0.11f, 0f, -0.07f, 0.11f, 0.09f, 0.07f, olive);
                B(root, "Label", -0.08f, 0.02f, 0.07f, 0.08f, 0.06f, 0.075f, yellow);
                B(root, "Lid", -0.115f, 0.09f, -0.075f, 0.115f, 0.1f, 0.075f, dark);
                for (int i = 0; i < 3; i++)
                    B(root, $"Round_{i}", 0.03f + i * 0.025f, 0.1f, -0.03f, 0.045f + i * 0.025f, 0.125f, -0.015f, brass);
            }, new Vector3(0.24f, 0.13f, 0.16f));

            SavePickup(Pickup.Kind.PrimaryAmmo, root =>
            {
                B(root, "Can", -0.16f, 0f, -0.08f, 0.16f, 0.19f, 0.08f, olive);
                B(root, "Lid", -0.165f, 0.19f, -0.085f, 0.165f, 0.215f, 0.085f, olive);
                B(root, "Stripe", -0.12f, 0.08f, 0.08f, 0.12f, 0.11f, 0.085f, yellow);
                B(root, "Handle", -0.07f, 0.215f, -0.012f, 0.07f, 0.235f, 0.012f, dark);
                B(root, "Clasp", 0.13f, 0.12f, -0.03f, 0.17f, 0.2f, 0.03f, dark);
            }, new Vector3(0.34f, 0.24f, 0.18f));
        }

        private static void B(Transform parent, string partName, float x0, float y0, float z0, float x1, float y1, float z1, Material material)
        {
            BlockoutGeometry.Box(parent, partName, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), material, false);
        }

        /// <summary>Builds and overwrites one pickup prefab: visual boxes plus one collider the interaction ray hits.</summary>
        private static void SavePickup(Pickup.Kind kind, System.Action<Transform> build, Vector3 size)
        {
            string path = PickupPrefabPath(kind);
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                build(root.transform);
                var box = root.AddComponent<BoxCollider>();
                box.size = size;
                box.center = new Vector3(0f, size.y * 0.5f, 0f);
                var pickup = root.AddComponent<Pickup>();
                var serialized = new SerializedObject(pickup);
                serialized.FindProperty("kind").enumValueIndex = (int)kind;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------- Player and systems

        private static void AddHealthToPlayerPrefab(GameRules rules)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                // Explicit checks: in the Editor a missing component is a "fake null" that ?? does not catch.
                if (!root.TryGetComponent(out PlayerHealth health))
                    health = root.AddComponent<PlayerHealth>();
                var serialized = new SerializedObject(health);
                serialized.FindProperty("rules").objectReferenceValue = rules;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetUpRespawnController(Transform systems, GameRules rules, GameStateController gameState, PlayerHealth health, CanvasGroup overlay)
        {
            Transform existing = systems.Find("RespawnController");
            GameObject controllerObject = existing != null ? existing.gameObject : new GameObject("RespawnController");
            controllerObject.transform.SetParent(systems, false);
            if (!controllerObject.TryGetComponent(out RespawnController controller))
                controller = controllerObject.AddComponent<RespawnController>();

            GameObject player = health.gameObject;
            // Movement, weapons, interaction, footsteps and the debug camera; PlayerHealth and the input reader stay on.
            var down = new System.Collections.Generic.List<Behaviour>();
            void Add<T>() where T : Behaviour
            {
                if (player.TryGetComponent(out T component))
                    down.Add(component);
            }
            Add<FirstPersonController>();
            Add<PlayerWeapons>();
            Add<PlayerInteractor>();
            Add<FootstepAudio>();
            Add<DebugFreeCamera>();

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("rules").objectReferenceValue = rules;
            serialized.FindProperty("gameState").objectReferenceValue = gameState;
            serialized.FindProperty("health").objectReferenceValue = health;
            serialized.FindProperty("overlay").objectReferenceValue = overlay;
            SerializedProperty list = serialized.FindProperty("disableWhileDown");
            list.arraySize = down.Count;
            for (int i = 0; i < down.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = down[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The dark red "YOU WENT DOWN / LAST CHANCE" screen shown during the respawn. Rebuilt every run.</summary>
        private static CanvasGroup BuildRespawnCanvas(Transform ui)
        {
            Transform old = ui.Find(RespawnCanvasName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            GameObject canvasObject = NewCanvas(ui, RespawnCanvasName, 90);
            CanvasGroup overlay = GameOverSetupMenu.FullScreenImage(canvasObject.transform, "Overlay", new Color(0.09f, 0f, 0f, 1f));
            GameOverSetupMenu.Label(overlay.transform, "Title", "YOU WENT DOWN", 88f, new Color(0.9f, 0.14f, 0.1f), FontStyles.Bold, new Vector2(0f, 50f), new Vector2(1600f, 120f));
            TextMeshProUGUI subtitle = GameOverSetupMenu.Label(overlay.transform, "Subtitle", "LAST CHANCE", 38f, new Color(0.85f, 0.8f, 0.78f), FontStyles.Normal, new Vector2(0f, -40f), new Vector2(1600f, 60f));
            subtitle.characterSpacing = 18f;
            overlay.alpha = 0f;
            overlay.interactable = false;
            overlay.blocksRaycasts = false;
            return overlay;
        }

        // ---------------------------------------------------------------- HUD

        /// <summary>Health bar, number and medkit count at the bottom left, and the red damage edges. Rebuilt every run.</summary>
        private static void BuildHud(Transform ui, PlayerHealth health)
        {
            Transform old = ui.Find(HudName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            Texture2D edgesTexture = DamageEdgesTexture();
            GameObject canvasObject = NewCanvas(ui, HudName, 35);

            var edgesObject = new GameObject("Damage_Edges", typeof(RectTransform));
            edgesObject.transform.SetParent(canvasObject.transform, false);
            GameOverSetupMenu.Stretch(edgesObject.GetComponent<RectTransform>());
            var edgesImage = edgesObject.AddComponent<RawImage>();
            edgesImage.texture = edgesTexture;
            edgesImage.color = new Color(0.75f, 0.03f, 0.02f, 1f);
            edgesImage.raycastTarget = false;
            var edges = edgesObject.AddComponent<CanvasGroup>();
            edges.alpha = 0f;

            var panelObject = new GameObject("Health_Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvasObject.transform, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = Vector2.zero;
            panelRect.anchoredPosition = new Vector2(70f, 60f);
            panelRect.sizeDelta = new Vector2(380f, 110f);
            var panel = panelObject.AddComponent<CanvasGroup>();
            // Hidden until Play (HealthHud shows it), so the overlay does not hang over the building in the Scene view.
            panel.alpha = 0f;

            RectTransform barBack = Plate(panelRect, "Bar_Back", new Vector2(0f, 0f), new Vector2(360f, 20f), new Color(0f, 0f, 0f, 0.55f));
            RectTransform barFill = Plate(barBack, "Bar_Fill", new Vector2(2f, 2f), new Vector2(356f, 16f), new Color(0.78f, 0.16f, 0.12f, 0.95f));

            TextMeshProUGUI healthText = HudText(panelRect, "Health", "100", 52f, FontStyles.Bold, new Vector2(0f, 26f), new Vector2(160f, 70f));
            TextMeshProUGUI healthLabel = HudText(panelRect, "Health_Label", "HEALTH", 18f, FontStyles.Normal, new Vector2(110f, 34f), new Vector2(120f, 30f));
            healthLabel.characterSpacing = 8f;
            healthLabel.color = new Color(0.75f, 0.75f, 0.72f);

            // A small white medkit with a red cross, then the count.
            RectTransform kit = Plate(panelRect, "Medkit_Icon", new Vector2(250f, 36f), new Vector2(34f, 26f), new Color(0.88f, 0.88f, 0.84f, 0.95f));
            Plate(kit, "Cross_A", new Vector2(10f, 10f), new Vector2(14f, 6f), new Color(0.8f, 0.08f, 0.06f, 1f));
            Plate(kit, "Cross_B", new Vector2(14f, 6f), new Vector2(6f, 14f), new Color(0.8f, 0.08f, 0.06f, 1f));
            TextMeshProUGUI medkits = HudText(panelRect, "Medkits", "x0", 30f, FontStyles.Bold, new Vector2(292f, 30f), new Vector2(80f, 40f));

            var hud = canvasObject.AddComponent<HealthHud>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("health").objectReferenceValue = health;
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.FindProperty("barFill").objectReferenceValue = barFill;
            serialized.FindProperty("healthText").objectReferenceValue = healthText;
            serialized.FindProperty("medkitText").objectReferenceValue = medkits;
            serialized.FindProperty("damageEdges").objectReferenceValue = edges;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject NewCanvas(Transform ui, string canvasName, int sortingOrder)
        {
            var canvasObject = new GameObject(canvasName, typeof(RectTransform));
            canvasObject.transform.SetParent(ui, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return canvasObject;
        }

        /// <summary>A plain coloured rectangle anchored at its parent's bottom left.</summary>
        internal static RectTransform Plate(RectTransform parent, string rectName, Vector2 position, Vector2 size, Color color)
        {
            var rectObject = new GameObject(rectName, typeof(RectTransform), typeof(Image));
            var rect = rectObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rectObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        internal static TextMeshProUGUI HudText(RectTransform parent, string objectName, string text, float size, FontStyles style, Vector2 position, Vector2 boxSize)
        {
            var labelObject = new GameObject(objectName, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = boxSize;
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.BottomLeft;
            label.color = new Color(0.92f, 0.92f, 0.88f);
            label.raycastTarget = false;
            return label;
        }

        /// <summary>White edges fading to clear in the middle (tinted red by the HUD image), saved as a PNG.</summary>
        private static Texture2D DamageEdgesTexture()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u * 0.8f + v * v * 0.8f + Mathf.Pow(Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)), 8f) * 0.4f);
                    float a = Mathf.Clamp01((r - 0.55f) / 0.6f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            }
            texture.Apply();
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(DamageEdgesPath).Replace('\\', '/'));
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), DamageEdgesPath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(DamageEdgesPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(DamageEdgesPath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(DamageEdgesPath);
        }

        /// <summary>Connects the Game Over screen's title and subtitle, so a death shows "YOU DIED".</summary>
        private static void WireGameOverTexts(Transform ui)
        {
            Transform canvas = ui.Find("GameOverCanvas");
            if (canvas == null || !canvas.TryGetComponent(out GameOverScreen screen))
            {
                Debug.LogWarning("[HealthSetup] No GameOverCanvas; run Phase 7 > Set Up Game Over and Debug, then this again.");
                return;
            }
            Transform title = canvas.Find("Content/Title");
            Transform subtitle = canvas.Find("Content/Subtitle");
            var serialized = new SerializedObject(screen);
            serialized.FindProperty("title").objectReferenceValue = title != null ? title.GetComponent<TMP_Text>() : null;
            serialized.FindProperty("subtitle").objectReferenceValue = subtitle != null ? subtitle.GetComponent<TMP_Text>() : null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
