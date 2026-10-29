using System.IO;
using BreakOut08.Audio;
using BreakOut08.Environment;
using BreakOut08.Player;
using BreakOut08.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 16 one-click setup (BreakOut08 > Phase 16 > Set Up Keys), run with Main open after Phase 15's setup:
    /// - builds the key board prefab (Prefabs/Props/Key_Board: six numbered keys on hooks, one fits the gate);
    /// - adds PlayerKeys to the player prefab;
    /// - builds Level/UI/KeyHudCanvas (the key in hand, above the health bar);
    /// - generates the gate creak and fills the key and gate sounds in AudioConfig;
    /// - rebuilds the kit (stair gates now lock) and the building (a key board near every stair gate, floor plans).
    /// </summary>
    public static class KeySetupMenu
    {
        public const string BoardPrefabPath = "Assets/_Project/Prefabs/Props/Key_Board.prefab";
        /// <summary>Height of the key board's middle above the floor.</summary>
        public const float BoardHeight = 1.5f;
        private const int KeysPerBoard = 6;
        private const int KeysPerRow = 3;
        private const string KeyModelPath = "Assets/_Project/Art/Models/Props/Key/OldKey.fbx";
        /// <summary>Length of a hanging key (the model is scaled to it).</summary>
        private const float KeyLength = 0.13f;
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string MaterialFolder = "Assets/_Project/Materials/Props/Pickups";
        private const string HudName = "KeyHudCanvas";

        [MenuItem("BreakOut08/Phase 16/Set Up Keys")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path) || Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[KeySetup] Open and save Main first (and import TMP Essential Resources).");
                return;
            }

            SoundSetupMenu.GenerateSounds();
            AssetDatabase.Refresh();
            SoundSetupMenu.ApplyImportSettings();
            AudioConfig audio = SoundSetupMenu.GetOrCreateConfig();
            SoundSetupMenu.FillConfig(audio);

            BuildBoardPrefab();
            AddKeysToPlayerPrefab();
            var keys = GameOverSetupMenu.FindInScene<PlayerKeys>(scene);
            if (keys == null)
            {
                Debug.LogError("[KeySetup] No player with PlayerKeys in the scene.");
                return;
            }
            Transform ui = GameOverSetupMenu.GetOrCreateChild(BuildingBuilder.GetOrCreateRoot(scene, "Level"), "UI");
            BuildHud(ui, keys);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[KeySetup] Key board prefab, player keys, key HUD and sounds set up.");
            ArchitectureKitBuilder.BuildKit();
            BuildingBuilder.BuildBuilding();
        }

        /// <summary>
        /// The key board, built facing +Z with its middle at the origin: a dark plate titled "STAIR KEYS", six numbered
        /// hooks, and on each a key (HangingKey with its own collider) with a faintly glowing yellow tag that turns red
        /// once the key has been tried and did not fit.
        /// </summary>
        private static void BuildBoardPrefab()
        {
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(BoardPrefabPath).Replace('\\', '/'));
            Material steel = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Key_Steel", new Color(0.62f, 0.6f, 0.55f), 0.85f, 0.55f);
            Material plate = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Key_Plate", new Color(0.2f, 0.21f, 0.2f), 0.6f, 0.4f);
            Material tag = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Key_Tag", new Color(0.85f, 0.65f, 0.08f), new Color(0.55f, 0.38f, 0.03f));
            Material tried = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Key_Tag_Tried", new Color(0.7f, 0.08f, 0.05f), new Color(0.6f, 0.04f, 0.02f));
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            GameObject keyModel = ImportKeyModel();
            Material keyMaterial = keyModel != null
                ? WeaponSetupMenu.TexturedMaterialAt(KeyModelPath.Substring(0, KeyModelPath.Length - 4), "Key_Old", MaterialFolder)
                : null;

            var root = new GameObject("Key_Board");
            try
            {
                BlockoutGeometry.Box(root.transform, "Plate", new Vector3(-0.3f, -0.33f, 0f), new Vector3(0.3f, 0.22f, 0.02f), plate, false);
                Label(root.transform, font, "STAIR KEYS", new Vector3(0f, 0.175f, 0.022f), new Vector2(0.52f, 0.06f));
                var board = root.AddComponent<KeyBoard>();
                var keys = new HangingKey[KeysPerBoard];
                for (int i = 0; i < KeysPerBoard; i++)
                {
                    // Two rows of three, 17 cm apart across and 23 cm between the rows.
                    float x = (i % KeysPerRow - (KeysPerRow - 1) * 0.5f) * 0.17f;
                    float hook = 0.07f - (i / KeysPerRow) * 0.23f;
                    Label(root.transform, font, (i + 1).ToString(), new Vector3(x, hook + 0.045f, 0.022f), new Vector2(0.06f, 0.05f));
                    BlockoutGeometry.Box(root.transform, $"Hook_{i + 1}", new Vector3(x - 0.005f, hook, 0.02f), new Vector3(x + 0.005f, hook + 0.012f, 0.05f), steel, false);

                    var keyObject = new GameObject($"Key_{i + 1}");
                    keyObject.transform.SetParent(root.transform, false);
                    keyObject.transform.localPosition = new Vector3(x, hook, 0.04f);
                    Transform visuals = BlockoutGeometry.Group(keyObject.transform, "Visuals");
                    if (keyModel != null)
                    {
                        HangKeyModel(visuals, keyModel, keyMaterial);
                    }
                    else
                    {
                        BlockoutGeometry.Box(visuals, "Bow", new Vector3(-0.014f, -0.035f, -0.004f), new Vector3(0.014f, 0f, 0.004f), steel, false);
                        BlockoutGeometry.Box(visuals, "Shaft", new Vector3(-0.004f, -0.15f, -0.003f), new Vector3(0.004f, -0.035f, 0.003f), steel, false);
                        BlockoutGeometry.Box(visuals, "Tooth_1", new Vector3(0.004f, -0.13f, -0.003f), new Vector3(0.013f, -0.118f, 0.003f), steel, false);
                        BlockoutGeometry.Box(visuals, "Tooth_2", new Vector3(0.004f, -0.148f, -0.003f), new Vector3(0.011f, -0.138f, 0.003f), steel, false);
                    }
                    // A small tag on the hook in front of the bow: yellow, red once the key has been tried.
                    GameObject tagObject = BlockoutGeometry.Box(visuals, "Tag", new Vector3(0.006f, -0.05f, 0.008f), new Vector3(0.03f, -0.022f, 0.011f), tag, false);

                    var collider = keyObject.AddComponent<BoxCollider>();
                    collider.center = new Vector3(0f, -0.075f, 0f);
                    collider.size = new Vector3(0.07f, 0.17f, 0.05f);
                    var key = keyObject.AddComponent<HangingKey>();
                    var settings = new SerializedObject(key);
                    settings.FindProperty("board").objectReferenceValue = board;
                    settings.FindProperty("number").intValue = i + 1;
                    settings.FindProperty("visuals").objectReferenceValue = visuals.gameObject;
                    settings.FindProperty("tagRenderer").objectReferenceValue = tagObject.GetComponent<Renderer>();
                    settings.FindProperty("triedMaterial").objectReferenceValue = tried;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    keys[i] = key;
                }
                var boardSettings = new SerializedObject(board);
                SerializedProperty list = boardSettings.FindProperty("keys");
                list.arraySize = keys.Length;
                for (int i = 0; i < keys.Length; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = keys[i];
                boardSettings.ApplyModifiedPropertiesWithoutUndo();

                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                    part.gameObject.isStatic = false;
                PrefabUtility.SaveAsPrefabAsset(root, BoardPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Imports Art/Models/Props/Key/OldKey.fbx (no animation, no materials of its own); null if it is missing.</summary>
        private static GameObject ImportKeyModel()
        {
            if (!(AssetImporter.GetAtPath(KeyModelPath) is ModelImporter importer))
                return null;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(KeyModelPath);
        }

        /// <summary>
        /// Hangs one copy of the key model from the hook (the parent's origin): turned so its longest side hangs down
        /// with the bow (the wider end) at the top, its thinnest side facing out of the board, and scaled to
        /// KeyLength. The model sits inside a holder, so its own root transform is never changed.
        /// </summary>
        private static void HangKeyModel(Transform parent, GameObject keyModel, Material material)
        {
            var holder = new GameObject("Model").transform;
            holder.SetParent(parent, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(keyModel, holder);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
                part.sharedMaterial = material;

            var points = new System.Collections.Generic.List<Vector3>();
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                Matrix4x4 toHolder = holder.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                    points.Add(toHolder.MultiplyPoint3x4(vertex));
            }
            if (points.Count == 0)
                return;

            // Axes sorted by extent: longest (shaft), middle (bow width), thinnest (flat side).
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points)
                bounds.Encapsulate(point);
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            System.Array.Sort(axes, (a, b) => Vector3.Scale(bounds.size, b).sqrMagnitude.CompareTo(Vector3.Scale(bounds.size, a).sqrMagnitude));
            Vector3 longAxis = axes[0], wideAxis = axes[1], thinAxis = axes[2];
            float length = Vector3.Dot(bounds.size, longAxis);

            // The bow is the end that is wider across the middle axis.
            float centre = Vector3.Dot(bounds.center, longAxis);
            float Width(bool upper)
            {
                float min = float.MaxValue, max = float.MinValue;
                foreach (Vector3 point in points)
                {
                    float along = Vector3.Dot(point, longAxis) - centre;
                    if (upper ? along < length * 0.25f : along > -length * 0.25f)
                        continue;
                    float across = Vector3.Dot(point, wideAxis);
                    min = Mathf.Min(min, across);
                    max = Mathf.Max(max, across);
                }
                return max - min;
            }
            Vector3 towardsBow = Width(true) >= Width(false) ? longAxis : -longAxis;

            // Rotation taking the bow direction to up and the flat side's normal to +Z (out of the board).
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(thinAxis, towardsBow));
            float scale = KeyLength / Mathf.Max(0.0001f, length);
            model.transform.SetParent(holder, true);
            holder.localRotation = turn;
            holder.localScale = Vector3.one * scale;

            // Bow top at the hook, centred across and in depth.
            var placed = new Bounds();
            bool first = true;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Matrix4x4 toParent = parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 point = toParent.MultiplyPoint3x4(vertex);
                    if (first) { placed = new Bounds(point, Vector3.zero); first = false; }
                    else placed.Encapsulate(point);
                }
            }
            holder.localPosition = new Vector3(-placed.center.x, -placed.max.y, -placed.center.z);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>White stencilled text facing +Z (TextMeshPro reads from its local -Z side, so it is turned round).</summary>
        private static void Label(Transform parent, TMP_FontAsset font, string text, Vector3 centre, Vector2 size)
        {
            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            textObject.transform.SetLocalPositionAndRotation(centre, Quaternion.Euler(0f, 180f, 0f));
            var label = textObject.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = size;
            if (font != null)
                label.font = font;
            label.text = text;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.05f;
            label.fontSizeMax = 2f;
            label.color = new Color(0.92f, 0.92f, 0.9f);
            label.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void AddKeysToPlayerPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                // Explicit check: in the Editor a missing component is a "fake null" that ?? does not catch.
                if (!root.TryGetComponent(out PlayerKeys _))
                    root.AddComponent<PlayerKeys>();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>"KEY 3" with a small key icon, bottom left above the health bar. Rebuilt every run.</summary>
        private static void BuildHud(Transform ui, PlayerKeys keys)
        {
            Transform old = ui.Find(HudName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            GameObject canvasObject = HealthSetupMenu.NewCanvas(ui, HudName, 36);
            var panelObject = new GameObject("Key_Panel", typeof(RectTransform));
            panelObject.transform.SetParent(canvasObject.transform, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = Vector2.zero;
            panelRect.anchoredPosition = new Vector2(70f, 178f);
            panelRect.sizeDelta = new Vector2(420f, 40f);
            var panel = panelObject.AddComponent<CanvasGroup>();
            // Hidden until Play (KeyHud shows it once a key is carried).
            panel.alpha = 0f;

            var yellow = new Color(0.95f, 0.75f, 0.15f, 1f);
            HealthSetupMenu.Plate(panelRect, "Icon_Ring", new Vector2(0f, 8f), new Vector2(16f, 16f), yellow);
            HealthSetupMenu.Plate(panelRect, "Icon_Hole", new Vector2(5f, 13f), new Vector2(6f, 6f), new Color(0.05f, 0.05f, 0.05f, 1f));
            HealthSetupMenu.Plate(panelRect, "Icon_Shaft", new Vector2(16f, 14f), new Vector2(20f, 4f), yellow);
            HealthSetupMenu.Plate(panelRect, "Icon_Tooth", new Vector2(30f, 8f), new Vector2(4f, 6f), yellow);
            TextMeshProUGUI caption = HealthSetupMenu.HudText(panelRect, "Caption", "KEY", 18f, FontStyles.Normal, new Vector2(46f, 4f), new Vector2(60f, 30f));
            caption.characterSpacing = 8f;
            caption.color = new Color(0.75f, 0.75f, 0.72f);
            TextMeshProUGUI label = HealthSetupMenu.HudText(panelRect, "Keys", "", 26f, FontStyles.Bold, new Vector2(100f, 2f), new Vector2(300f, 36f));
            label.color = yellow;

            var hud = canvasObject.AddComponent<KeyHud>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("keys").objectReferenceValue = keys;
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.FindProperty("label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
