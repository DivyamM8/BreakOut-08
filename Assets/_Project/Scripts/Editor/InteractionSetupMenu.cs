using BreakOut08.Core;
using BreakOut08.Player;
using BreakOut08.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 10 one-click setup (BreakOut08 > Phase 10 > Set Up Interaction), run with Main open after Phase 7's setup:
    /// adds PlayerInteractor to the player prefab, builds Level/UI/HudCanvas with the interaction prompt (rebuilt every
    /// run), and makes Game Over and the escape switch the interactor off. Doors come from the kit (Build Architecture Kit).
    /// </summary>
    public static class InteractionSetupMenu
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string CanvasName = "HudCanvas";

        [MenuItem("BreakOut08/Phase 10/Set Up Interaction")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[InteractionSetup] Open and save Main first.");
                return;
            }
            var gameState = GameOverSetupMenu.FindInScene<GameStateController>(scene);
            if (gameState == null || Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[InteractionSetup] Main needs the GameStateController and TextMeshPro's essential resources (Phase 7 > Set Up Game Over and Debug).");
                return;
            }

            AddInteractorToPlayerPrefab();
            var interactor = GameOverSetupMenu.FindInScene<PlayerInteractor>(scene);
            if (interactor == null)
            {
                Debug.LogError("[InteractionSetup] The player in Main has no PlayerInteractor after updating the prefab. Is Level/Player an instance of Player.prefab?");
                return;
            }

            AddToDisableList(gameState, interactor);
            Transform level = BuildingBuilder.GetOrCreateRoot(scene, "Level");
            BuildHud(GameOverSetupMenu.GetOrCreateChild(level, "UI"), interactor);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[InteractionSetup] Done: PlayerInteractor on the player, HUD prompt built, interactor switched off on Game Over and escape.");
        }

        /// <summary>Adds PlayerInteractor to the player prefab (if missing) and wires it to the player's camera.</summary>
        internal static void AddInteractorToPlayerPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var interactor = root.GetComponent<PlayerInteractor>();
                if (interactor == null)
                    interactor = root.AddComponent<PlayerInteractor>();
                var serialized = new SerializedObject(interactor);
                serialized.FindProperty("view").objectReferenceValue = root.GetComponentInChildren<Camera>(true);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddToDisableList(GameStateController gameState, PlayerInteractor interactor)
        {
            var serialized = new SerializedObject(gameState);
            SerializedProperty list = serialized.FindProperty("disableOnFailure");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == interactor)
                    return;
            }
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = interactor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void BuildHud(Transform ui, PlayerInteractor interactor)
        {
            Transform old = ui.Find(CanvasName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var canvasObject = new GameObject(CanvasName, typeof(RectTransform));
            canvasObject.transform.SetParent(ui, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var promptObject = new GameObject("InteractionPrompt", typeof(RectTransform));
            promptObject.transform.SetParent(canvasObject.transform, false);
            var rect = promptObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -120f);
            rect.sizeDelta = new Vector2(600f, 60f);
            var background = promptObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.45f);
            background.raycastTarget = false;
            var group = promptObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            TextMeshProUGUI label = GameOverSetupMenu.Label(promptObject.transform, "Label", "<b>E</b>   Open door", 32f,
                new Color(0.92f, 0.9f, 0.85f), FontStyles.Normal, Vector2.zero, Vector2.zero);
            GameOverSetupMenu.Stretch(label.rectTransform);

            var prompt = promptObject.AddComponent<InteractionPrompt>();
            var serialized = new SerializedObject(prompt);
            serialized.FindProperty("interactor").objectReferenceValue = interactor;
            serialized.FindProperty("group").objectReferenceValue = group;
            serialized.FindProperty("label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
