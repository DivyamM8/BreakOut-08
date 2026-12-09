using System.Collections.Generic;
using System.Linq;
using BreakOut08.Core;
using BreakOut08.Timer;
using BreakOut08.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Release menus (BreakOut08 > Release > Set Up Menus), run with Main open:
    /// - in Main: Level/UI/PauseCanvas (Esc: Resume, Restart, Settings, Main Menu, Quit) and Level/UI/IntroCanvas (the
    ///   story message at the start of a run); both rebuilt every run;
    /// - a new Scenes/MainMenu.unity (title, Play, How to Play, Settings, Credits, Quit; credits from Config/Credits.txt);
    /// - the build scene list becomes MainMenu, then Main.
    /// </summary>
    public static class ReleaseSetupMenu
    {
        internal const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        internal const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        internal const string CreditsPath = "Assets/_Project/Config/Credits.txt";

        private static readonly Color PanelColor = new Color(0.04f, 0.04f, 0.05f, 0.92f);
        private static readonly Color TextColor = new Color(0.92f, 0.9f, 0.86f);
        private static readonly Color AccentColor = new Color(0.85f, 0.12f, 0.08f);
        private static readonly Color ButtonColor = new Color(0.32f, 0.06f, 0.05f, 0.95f);

        private const string IntroText =
            "<size=46><b>THE PRISON IS BEING DESTROYED</b></size>\n\n" +
            "An experiment went wrong and the government has sealed the island. Bombs are set to level the prison.\n" +
            "The moment you leave this room you have <b>24 minutes</b> to climb 8 floors and reach the helicopter on the roof.\n\n" +
            "<size=28>Take a weapon from the rack (E).  Find the right key for each stair gate.  Close doors behind you to hold the guards back.</size>";

        private const string HowToText =
            "<size=40><b>GOAL</b></size>\n" +
            "Escape the island prison before the bombs go off. Leaving the first room starts a 24-minute countdown, shown on the red wall clocks. " +
            "Climb from the underground cells to the roof and reach the helicopter. Every stair gate is locked: try the keys on the board next to it. " +
            "Guards, riot officers, SWAT and soldiers stand in your way. They cannot open doors, so close a door to reload or heal. " +
            "You have one second chance: the first time you go down you come back where you entered the floor.\n\n" +
            "<size=40><b>CONTROLS</b></size>\n" +
            "W A S D  move        Mouse  look        Shift  sprint        Space  jump        C  crouch\n" +
            "Left mouse  shoot        Right mouse  aim        R  reload        Q / wheel  switch weapon\n" +
            "E  interact (doors, keys, weapons, supplies)        H  use medkit        Tab  inventory        Esc  pause";

        [MenuItem("BreakOut08/Release/Set Up Menus")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
            {
                EditorUtility.DisplayDialog("Set Up Menus", $"Open {MainScenePath} first.", "OK");
                return;
            }
            var credits = AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsPath);
            if (credits == null)
            {
                Debug.LogError($"[ReleaseSetup] {CreditsPath} is missing.");
                return;
            }

            var gameState = GameOverSetupMenu.FindInScene<GameStateController>(scene);
            var timer = GameOverSetupMenu.FindInScene<CountdownTimer>(scene);
            GameObject level = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Level");
            if (gameState == null || timer == null || level == null)
            {
                Debug.LogError("[ReleaseSetup] Main needs Level, its GameStateController and its CountdownTimer.");
                return;
            }
            Transform ui = GameOverSetupMenu.GetOrCreateChild(level.transform, "UI");
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(ui, false);

            BuildPauseMenu(ui, gameState);
            BuildIntro(ui, timer);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            BuildMenuScene(credits.text);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(MainScenePath, true),
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MainScenePath);
            Debug.Log($"[ReleaseSetup] Pause menu and intro added to Main; {MenuScenePath} built; build scenes: MainMenu, Main.");
        }

        // ------------------------------------------------------------------ Game scene

        private static void BuildPauseMenu(Transform ui, GameStateController gameState)
        {
            RemoveChild(ui, "PauseCanvas");
            GameObject canvas = NewCanvas(ui, "PauseCanvas", 40);
            RectTransform panel = DimmedPanel(canvas.transform, "PausePanel", new Vector2(620f, 720f), out RectTransform box);
            GameOverSetupMenu.Label(box, "Title", "PAUSED", 64f, TextColor, FontStyles.Bold, new Vector2(0f, 270f), new Vector2(560f, 90f));
            Button resume = Button(box, "Resume", "RESUME", new Vector2(0f, 150f));
            Button restart = Button(box, "Restart", "RESTART", new Vector2(0f, 50f));
            Button settingsButton = Button(box, "Settings", "SETTINGS", new Vector2(0f, -50f));
            Button menu = Button(box, "MainMenu", "MAIN MENU", new Vector2(0f, -150f));
            Button quit = Button(box, "Quit", "QUIT GAME", new Vector2(0f, -250f));
            SettingsPanel settings = BuildSettingsPanel(canvas.transform);

            var menuComponent = canvas.AddComponent<PauseMenu>();
            var serialized = new SerializedObject(menuComponent);
            serialized.FindProperty("gameState").objectReferenceValue = gameState;
            serialized.FindProperty("panel").objectReferenceValue = panel.gameObject;
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.FindProperty("resume").objectReferenceValue = resume;
            serialized.FindProperty("restart").objectReferenceValue = restart;
            serialized.FindProperty("settingsButton").objectReferenceValue = settingsButton;
            serialized.FindProperty("mainMenu").objectReferenceValue = menu;
            serialized.FindProperty("quit").objectReferenceValue = quit;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
        }

        private static void BuildIntro(Transform ui, CountdownTimer timer)
        {
            RemoveChild(ui, "IntroCanvas");
            GameObject canvas = NewCanvas(ui, "IntroCanvas", 20);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            RectTransform box = Panel(canvas.transform, "Box", new Vector2(1300f, 330f));
            box.anchoredPosition = new Vector2(0f, 300f);
            box.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            box.GetComponent<Image>().raycastTarget = false;
            TextMeshProUGUI text = GameOverSetupMenu.Label(box, "Text", IntroText, 32f, TextColor, FontStyles.Normal, Vector2.zero, new Vector2(1220f, 300f));
            text.textWrappingMode = TextWrappingModes.Normal;
            var group = box.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var intro = canvas.AddComponent<IntroMessage>();
            var serialized = new SerializedObject(intro);
            serialized.FindProperty("group").objectReferenceValue = group;
            serialized.FindProperty("timer").objectReferenceValue = timer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Menu scene

        private static void BuildMenuScene(string creditsText)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
            cameraObject.AddComponent<AudioListener>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            GameObject canvas = NewCanvas(null, "MenuCanvas", 0);
            Image background = GameOverSetupMenu.FullScreenImage(canvas.transform, "Background", new Color(0.03f, 0.03f, 0.04f)).GetComponent<Image>();
            background.raycastTarget = false;
            GameOverSetupMenu.FullScreenImage(canvas.transform, "Glow", new Color(0.35f, 0.02f, 0.02f, 0.18f));

            // Main panel: title and buttons.
            var main = new GameObject("Main", typeof(RectTransform)).GetComponent<RectTransform>();
            main.SetParent(canvas.transform, false);
            GameOverSetupMenu.Stretch(main);
            GameOverSetupMenu.Label(main, "Title", "BREAKOUT: 08", 130f, AccentColor, FontStyles.Bold, new Vector2(0f, 330f), new Vector2(1400f, 170f));
            GameOverSetupMenu.Label(main, "Tagline", "Escape the island prison before the bombs go off.", 34f, TextColor, FontStyles.Italic, new Vector2(0f, 220f), new Vector2(1400f, 60f));
            Button play = Button(main, "Play", "PLAY", new Vector2(0f, 90f));
            Button howTo = Button(main, "HowToPlay", "HOW TO PLAY", new Vector2(0f, -10f));
            Button settingsButton = Button(main, "Settings", "SETTINGS", new Vector2(0f, -110f));
            Button credits = Button(main, "Credits", "CREDITS", new Vector2(0f, -210f));
            Button quit = Button(main, "Quit", "QUIT", new Vector2(0f, -310f));
            TextMeshProUGUI version = GameOverSetupMenu.Label(canvas.transform, "Version", "v1.0", 24f, new Color(0.6f, 0.6f, 0.6f), FontStyles.Normal, Vector2.zero, new Vector2(300f, 40f));
            version.rectTransform.anchorMin = version.rectTransform.anchorMax = version.rectTransform.pivot = new Vector2(1f, 0f);
            version.rectTransform.anchoredPosition = new Vector2(-30f, 20f);
            version.alignment = TextAlignmentOptions.BottomRight;
            TextMeshProUGUI loading = GameOverSetupMenu.Label(canvas.transform, "Loading", "LOADING...", 48f, TextColor, FontStyles.Bold, new Vector2(0f, -100f), new Vector2(800f, 80f));

            // How to play.
            RectTransform howToPanel = Panel(canvas.transform, "HowToPlay", new Vector2(1400f, 820f));
            GameOverSetupMenu.Label(howToPanel, "Title", "HOW TO PLAY", 60f, TextColor, FontStyles.Bold, new Vector2(0f, 340f), new Vector2(1200f, 90f));
            TextMeshProUGUI howText = GameOverSetupMenu.Label(howToPanel, "Text", HowToText, 30f, TextColor, FontStyles.Normal, new Vector2(0f, 10f), new Vector2(1300f, 560f));
            howText.alignment = TextAlignmentOptions.TopLeft;
            howText.textWrappingMode = TextWrappingModes.Normal;
            Button howToBack = Button(howToPanel, "Back", "BACK", new Vector2(0f, -340f));

            // Credits: scrollable text.
            RectTransform creditsPanel = Panel(canvas.transform, "Credits", new Vector2(1300f, 900f));
            GameOverSetupMenu.Label(creditsPanel, "Title", "CREDITS", 60f, TextColor, FontStyles.Bold, new Vector2(0f, 380f), new Vector2(1200f, 90f));
            ScrollText(creditsPanel, creditsText, new Vector2(0f, 10f), new Vector2(1180f, 600f));
            Button creditsBack = Button(creditsPanel, "Back", "BACK", new Vector2(0f, -380f));

            SettingsPanel settings = BuildSettingsPanel(canvas.transform);

            var menu = canvas.AddComponent<MainMenu>();
            var serialized = new SerializedObject(menu);
            serialized.FindProperty("mainPanel").objectReferenceValue = main.gameObject;
            serialized.FindProperty("howToPanel").objectReferenceValue = howToPanel.gameObject;
            serialized.FindProperty("creditsPanel").objectReferenceValue = creditsPanel.gameObject;
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.FindProperty("play").objectReferenceValue = play;
            serialized.FindProperty("howTo").objectReferenceValue = howTo;
            serialized.FindProperty("settingsButton").objectReferenceValue = settingsButton;
            serialized.FindProperty("credits").objectReferenceValue = credits;
            serialized.FindProperty("quit").objectReferenceValue = quit;
            serialized.FindProperty("howToBack").objectReferenceValue = howToBack;
            serialized.FindProperty("creditsBack").objectReferenceValue = creditsBack;
            serialized.FindProperty("loading").objectReferenceValue = loading;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            howToPanel.gameObject.SetActive(false);
            creditsPanel.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            loading.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        // ------------------------------------------------------------------ Shared pieces

        private static SettingsPanel BuildSettingsPanel(Transform parent)
        {
            RectTransform root = DimmedPanel(parent, "SettingsPanel", new Vector2(980f, 680f), out RectTransform panel);
            GameOverSetupMenu.Label(panel, "Title", "SETTINGS", 60f, TextColor, FontStyles.Bold, new Vector2(0f, 260f), new Vector2(900f, 90f));

            RowLabel(panel, "SensitivityLabel", "MOUSE SENSITIVITY", 140f);
            Slider sensitivity = NewSlider(panel, "Sensitivity", new Vector2(150f, 140f));
            TextMeshProUGUI sensitivityValue = GameOverSetupMenu.Label(panel, "SensitivityValue", "1.0x", 30f, TextColor, FontStyles.Bold, new Vector2(400f, 140f), new Vector2(140f, 50f));

            RowLabel(panel, "VolumeLabel", "VOLUME", 50f);
            Slider volume = NewSlider(panel, "Volume", new Vector2(150f, 50f));
            TextMeshProUGUI volumeValue = GameOverSetupMenu.Label(panel, "VolumeValue", "100%", 30f, TextColor, FontStyles.Bold, new Vector2(400f, 50f), new Vector2(140f, 50f));

            Button quality = Button(panel, "Quality", "GRAPHICS", new Vector2(0f, -50f));
            quality.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 80f);
            Button fullscreen = Button(panel, "Fullscreen", "FULLSCREEN", new Vector2(0f, -150f));
            fullscreen.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 80f);
            Button back = Button(panel, "Back", "BACK", new Vector2(0f, -260f));

            var settings = root.gameObject.AddComponent<SettingsPanel>();
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("sensitivity").objectReferenceValue = sensitivity;
            serialized.FindProperty("sensitivityValue").objectReferenceValue = sensitivityValue;
            serialized.FindProperty("volume").objectReferenceValue = volume;
            serialized.FindProperty("volumeValue").objectReferenceValue = volumeValue;
            serialized.FindProperty("quality").objectReferenceValue = quality;
            serialized.FindProperty("qualityLabel").objectReferenceValue = quality.GetComponentInChildren<TextMeshProUGUI>();
            serialized.FindProperty("fullscreen").objectReferenceValue = fullscreen;
            serialized.FindProperty("fullscreenLabel").objectReferenceValue = fullscreen.GetComponentInChildren<TextMeshProUGUI>();
            serialized.FindProperty("back").objectReferenceValue = back;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return settings;
        }

        private static GameObject NewCanvas(Transform parent, string canvasName, int sortingOrder)
        {
            var canvasObject = new GameObject(canvasName, typeof(RectTransform));
            if (parent != null)
                canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvasObject;
        }

        private static RectTransform Panel(Transform parent, string panelName, Vector2 size)
        {
            var panelObject = new GameObject(panelName, typeof(RectTransform), typeof(Image));
            var rect = panelObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            panelObject.GetComponent<Image>().color = PanelColor;
            return rect;
        }

        private static Button Button(Transform parent, string objectName, string text, Vector2 position)
        {
            return GameOverSetupMenu.MenuButton(parent, objectName, text, position, ButtonColor);
        }

        private static void RowLabel(RectTransform parent, string objectName, string text, float y)
        {
            TextMeshProUGUI label = GameOverSetupMenu.Label(parent, objectName, text, 30f, TextColor, FontStyles.Bold, new Vector2(-250f, y), new Vector2(380f, 50f));
            label.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private static Slider NewSlider(RectTransform parent, string objectName, Vector2 position)
        {
            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.name = objectName;
            var rect = sliderObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(340f, 28f);
            foreach (Image image in sliderObject.GetComponentsInChildren<Image>(true))
            {
                image.color = image.name switch
                {
                    "Background" => new Color(0.2f, 0.2f, 0.22f),
                    "Fill" => AccentColor,
                    _ => TextColor,
                };
            }
            Transform handle = sliderObject.transform.Find("Handle Slide Area/Handle");
            if (handle != null)
                handle.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 0f);
            return sliderObject.GetComponent<Slider>();
        }

        private static void ScrollText(RectTransform parent, string text, Vector2 position, Vector2 size)
        {
            GameObject scrollObject = DefaultControls.CreateScrollView(new DefaultControls.Resources());
            scrollObject.name = "Scroll";
            var rect = scrollObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            scrollObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            if (scroll.horizontalScrollbar != null)
            {
                Object.DestroyImmediate(scroll.horizontalScrollbar.gameObject);
                scroll.horizontalScrollbar = null;
            }
            foreach (Image image in scrollObject.GetComponentsInChildren<Image>(true))
            {
                if (image.gameObject == scrollObject)
                    continue;
                if (image.name == "Viewport")
                    continue;
                image.color = image.name == "Handle" ? new Color(0.6f, 0.6f, 0.6f) : new Color(0.15f, 0.15f, 0.17f);
            }

            RectTransform content = scroll.content;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 20, 20);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI label = GameOverSetupMenu.Label(content, "Text", text, 28f, TextColor, FontStyles.Normal, Vector2.zero, Vector2.zero);
            label.alignment = TextAlignmentOptions.Top;
            label.textWrappingMode = TextWrappingModes.Normal;
        }

        /// <summary>A full-screen dark layer (blocks clicks to anything behind) with a centred box on it.</summary>
        private static RectTransform DimmedPanel(Transform parent, string objectName, Vector2 boxSize, out RectTransform box)
        {
            var root = new GameObject(objectName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            GameOverSetupMenu.Stretch(root);
            root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            box = Panel(root, "Box", boxSize);
            return root;
        }

        private static void RemoveChild(Transform parent, string childName)
        {
            var old = new List<GameObject>();
            foreach (Transform child in parent)
            {
                if (child.name == childName)
                    old.Add(child.gameObject);
            }
            foreach (GameObject child in old)
                Object.DestroyImmediate(child);
        }
    }
}
