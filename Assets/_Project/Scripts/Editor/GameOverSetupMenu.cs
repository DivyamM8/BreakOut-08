using BreakOut08.Core;
using BreakOut08.Player;
using BreakOut08.Timer;
using BreakOut08.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 7 one-click setup (BreakOut08 > Phase 7 > Set Up Game Over and Debug), run with Main open:
    /// - Player prefab: post-processing on its camera (it was off, so the night look never showed in Play), DebugFreeCamera.
    /// - Level/Systems: GameStateController (wired to the timer and the player) and GameOverVolume.
    /// - Level/UI: an EventSystem, and the GameOverCanvas (rebuilt on every run).
    /// The Game Over volume profile is only created when missing, so edits to it are kept.
    /// </summary>
    public static class GameOverSetupMenu
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GameOverProfilePath = "Assets/_Project/Config/Rendering/GameOverVolumeProfile.asset";
        private const string LevelRootName = "Level";
        private const string SystemsName = "Systems";
        private const string UiName = "UI";
        private const string CanvasName = "GameOverCanvas";
        private const string TitleText = "THE BOMBS WENT OFF";
        private const string SubtitleText = "You didn't make it out in time.";

        [MenuItem("BreakOut08/Phase 7/Set Up Game Over and Debug")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[GameOverSetup] Open and save Main first.");
                return;
            }
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Set Up Game Over",
                    "TextMeshPro's essential resources are missing.\n\nRun Window > TextMeshPro > Import TMP Essential Resources, then run this menu again.", "OK");
                return;
            }

            UpdatePlayerPrefab();

            var timer = FindInScene<CountdownTimer>(scene);
            var player = FindInScene<FirstPersonController>(scene);
            if (timer == null || player == null)
            {
                Debug.LogError("[GameOverSetup] Main needs Level/Systems/CountdownTimer (Phase 6 > Set Up Countdown) and the player (Build Building).");
                return;
            }

            Transform level = BuildingBuilder.GetOrCreateRoot(scene, LevelRootName);
            Transform systems = GetOrCreateChild(level, SystemsName);
            Transform ui = GetOrCreateChild(level, UiName);

            GameStateController gameState = SetUpGameState(systems, timer, player);
            Volume volume = SetUpVolume(systems);
            SetUpEventSystem(scene, ui);
            BuildCanvas(ui, gameState, volume, player.GetComponentInChildren<Camera>(true).transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GameOverSetup] Done: Game Over screen, game state, Game Over volume, event system and debug free camera set up.");
        }

        private static void UpdatePlayerPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Camera playerCamera = root.GetComponentInChildren<Camera>(true);
                var cameraData = playerCamera.GetComponent<UniversalAdditionalCameraData>();
                if (cameraData == null)
                    cameraData = playerCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing = true;

                var freeCamera = root.GetComponent<DebugFreeCamera>();
                if (freeCamera == null)
                    freeCamera = root.AddComponent<DebugFreeCamera>();
                var serialized = new SerializedObject(freeCamera);
                serialized.FindProperty("input").objectReferenceValue = root.GetComponent<PlayerInputReader>();
                serialized.FindProperty("player").objectReferenceValue = root.GetComponent<FirstPersonController>();
                serialized.FindProperty("playerCamera").objectReferenceValue = playerCamera;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                Debug.Log($"[GameOverSetup] {PlayerPrefabPath}: camera post-processing on, DebugFreeCamera added.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameStateController SetUpGameState(Transform systems, CountdownTimer timer, FirstPersonController player)
        {
            var gameState = systems.GetComponentInChildren<GameStateController>(true);
            if (gameState == null)
                gameState = new GameObject(nameof(GameStateController)).AddComponent<GameStateController>();
            gameState.transform.SetParent(systems, false);

            Behaviour[] toDisable =
            {
                player.GetComponent<DebugFreeCamera>(),
                player,
                player.GetComponent<CursorLock>(),
                player.GetComponent<PlayerInputReader>(),
                player.GetComponent<PlayerInteractor>(),
            };
            var serialized = new SerializedObject(gameState);
            serialized.FindProperty("timer").objectReferenceValue = timer;
            SerializedProperty list = serialized.FindProperty("disableOnFailure");
            list.arraySize = toDisable.Length;
            for (int i = 0; i < toDisable.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = toDisable[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return gameState;
        }

        private static Volume SetUpVolume(Transform systems)
        {
            Transform existing = systems.Find("GameOverVolume");
            Volume volume = existing != null ? existing.GetComponent<Volume>() : null;
            if (volume == null)
            {
                var volumeObject = new GameObject("GameOverVolume");
                volumeObject.transform.SetParent(systems, false);
                volume = volumeObject.AddComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;
            volume.sharedProfile = GetOrCreateGameOverProfile();
            return volume;
        }

        private static VolumeProfile GetOrCreateGameOverProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GameOverProfilePath);
            if (profile != null)
                return profile;

            BlockoutGeometry.EnsureFolder("Assets/_Project/Config/Rendering");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, GameOverProfilePath);

            var colour = IslandBuilder.AddOverride<ColorAdjustments>(profile);
            colour.saturation.Override(-85f);
            colour.colorFilter.Override(new Color(1f, 0.45f, 0.4f));
            colour.postExposure.Override(-0.4f);
            var vignette = IslandBuilder.AddOverride<Vignette>(profile);
            vignette.color.Override(new Color(0.3f, 0f, 0f));
            vignette.intensity.Override(0.5f);
            vignette.smoothness.Override(0.5f);
            IslandBuilder.AddOverride<ChromaticAberration>(profile).intensity.Override(0.35f);

            AssetDatabase.SaveAssets();
            Debug.Log($"[GameOverSetup] Created {GameOverProfilePath}");
            return profile;
        }

        private static void SetUpEventSystem(Scene scene, Transform ui)
        {
            if (FindInScene<EventSystem>(scene) != null)
                return;
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(ui, false);
        }

        private static void BuildCanvas(Transform ui, GameStateController gameState, Volume volume, Transform playerCamera)
        {
            Transform old = ui.Find(CanvasName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var canvasObject = new GameObject(CanvasName, typeof(RectTransform));
            canvasObject.transform.SetParent(ui, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            CanvasGroup tint = FullScreenImage(canvasObject.transform, "Tint", new Color(0.12f, 0f, 0f, 0.6f));

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(canvasObject.transform, false);
            Stretch(contentObject.GetComponent<RectTransform>());
            var content = contentObject.AddComponent<CanvasGroup>();
            TextMeshProUGUI title = Label(contentObject.transform, "Title", TitleText, 96f, new Color(0.95f, 0.15f, 0.1f), FontStyles.Bold, new Vector2(0f, 140f), new Vector2(1600f, 140f));
            TextMeshProUGUI subtitle = Label(contentObject.transform, "Subtitle", SubtitleText, 40f, new Color(0.85f, 0.8f, 0.78f), FontStyles.Normal, new Vector2(0f, 40f), new Vector2(1600f, 60f));
            Button restart = MenuButton(contentObject.transform, "RestartButton", "RESTART", new Vector2(0f, -110f));
            Button quit = MenuButton(contentObject.transform, "QuitButton", "QUIT", new Vector2(0f, -220f));

            CanvasGroup flash = FullScreenImage(canvasObject.transform, "Flash", Color.white);

            var screen = canvasObject.AddComponent<GameOverScreen>();
            var serialized = new SerializedObject(screen);
            serialized.FindProperty("gameState").objectReferenceValue = gameState;
            serialized.FindProperty("flash").objectReferenceValue = flash;
            serialized.FindProperty("tint").objectReferenceValue = tint;
            serialized.FindProperty("content").objectReferenceValue = content;
            serialized.FindProperty("gameOverVolume").objectReferenceValue = volume;
            serialized.FindProperty("restartButton").objectReferenceValue = restart;
            serialized.FindProperty("quitButton").objectReferenceValue = quit;
            serialized.FindProperty("shakeTarget").objectReferenceValue = playerCamera;
            serialized.FindProperty("title").objectReferenceValue = title;
            serialized.FindProperty("subtitle").objectReferenceValue = subtitle;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Hidden in the editor too, so the canvas never covers the Game view before a Game Over.
            foreach (CanvasGroup group in new[] { tint, content, flash })
            {
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
        }

        internal static CanvasGroup FullScreenImage(Transform parent, string objectName, Color color)
        {
            var imageObject = new GameObject(objectName, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            Stretch(imageObject.GetComponent<RectTransform>());
            var image = imageObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return imageObject.AddComponent<CanvasGroup>();
        }

        internal static TextMeshProUGUI Label(Transform parent, string objectName, string text, float size, Color color, FontStyles style, Vector2 position, Vector2 boxSize)
        {
            var labelObject = new GameObject(objectName, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = boxSize;
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        internal static Button MenuButton(Transform parent, string objectName, string text, Vector2 position)
        {
            return MenuButton(parent, objectName, text, position, new Color(0.35f, 0.05f, 0.05f, 0.9f));
        }

        internal static Button MenuButton(Transform parent, string objectName, string text, Vector2 position, Color background)
        {
            var buttonObject = new GameObject(objectName, typeof(RectTransform));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(360f, 80f);
            var image = buttonObject.AddComponent<Image>();
            image.color = background;
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            button.colors = colors;

            TextMeshProUGUI label = Label(buttonObject.transform, "Label", text, 36f, new Color(0.95f, 0.9f, 0.88f), FontStyles.Bold, Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);
            return button;
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static Transform GetOrCreateChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            return child != null ? child : BlockoutGeometry.Group(parent, childName);
        }

        internal static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
