using System.Linq;
using BreakOut08.Weapons;
using UnityEditor;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// BreakOut08 > Weapon View Tuner: everything about how one weapon looks in the hands, for one pose at a time.
    /// Pick the weapon and the pose (Hip or Aim) at the top; in Play Mode the weapon is put in the player's hands and
    /// the pose is held, so the sliders show live. Every value belongs to that weapon and pose only (the view blends
    /// from the hip pose to the aim pose as the gun comes up). Values are saved at once; Ctrl+Z undoes. Set Up Weapons
    /// keeps them (it only recalculates a weapon whose model changes).
    /// </summary>
    public class WeaponViewTunerWindow : EditorWindow
    {
        private const string WeaponFolder = "Assets/_Project/Config/Weapons";
        private static readonly string[] PoseNames = { "Hip", "Aim" };

        private WeaponData[] weapons = new WeaponData[0];
        private int selected;
        private int pose;
        private int copyFrom;
        private Vector2 scroll;

        [MenuItem("BreakOut08/Weapon View Tuner")]
        private static void Open()
        {
            GetWindow<WeaponViewTunerWindow>("Weapon View Tuner").Show();
        }

        private void OnEnable()
        {
            weapons = AssetDatabase.FindAssets("t:WeaponData", new[] { WeaponFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(data => data != null).OrderBy(data => data.name).ToArray();
        }

        private void OnDisable()
        {
            PlayerWeapons.PreviewAim = false;
        }

        private void OnGUI()
        {
            if (weapons.Length == 0)
            {
                EditorGUILayout.HelpBox("No weapons yet; run BreakOut08 > Phase 14 > Set Up Weapons.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox("Pick a weapon and a pose, enter Play Mode, and drag the sliders while watching the Game view. " +
                                    "Weapon space: x = right, y = up, z = forward (metres). Each weapon and pose has its own values.", MessageType.None);

            selected = Mathf.Clamp(EditorGUILayout.Popup("Weapon", selected, weapons.Select(w => w.DisplayName).ToArray()), 0, weapons.Length - 1);
            pose = GUILayout.Toolbar(pose, PoseNames);
            WeaponData weapon = weapons[selected];
            bool aim = pose == 1;

            if (Application.isPlaying)
            {
                // Show what is being tuned: this weapon in the hands, held in this pose.
                var player = Object.FindFirstObjectByType<PlayerWeapons>();
                if (player != null && player.Current != weapon)
                    player.EquipForTuning(weapon);
                PlayerWeapons.PreviewAim = aim;
            }
            else
            {
                EditorGUILayout.HelpBox("Enter Play Mode to see the changes live (the weapon is put in the player's hands).", MessageType.Info);
            }

            var data = new SerializedObject(weapon);
            data.Update();
            string prefix = aim ? "aim" : "";
            string poseName = PoseNames[pose].ToLowerInvariant();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            Header($"Gun ({poseName})");
            Position(data, aim ? "aimPosition" : "hipPosition", "Position", 0.7f);
            Angles(data, aim ? "aimRotation" : "hipRotation", "Angle");

            Header($"Right hand on the grip ({poseName})");
            Position(data, WeaponSetupMenu.PoseField(prefix, "rightHandPosition"), "Position", 0.6f);
            Angles(data, WeaponSetupMenu.PoseField(prefix, "rightHandRotation"), "Angle");

            Header($"Left hand ({poseName})");
            Position(data, WeaponSetupMenu.PoseField(prefix, "leftHandPosition"), "Position", 0.6f);
            Angles(data, WeaponSetupMenu.PoseField(prefix, "leftHandRotation"), "Angle");

            Header($"Shoulders and elbows ({poseName})");
            Position(data, WeaponSetupMenu.PoseField(prefix, "shoulderOffset"), "Shoulders position", 0.7f);
            Angles(data, WeaponSetupMenu.PoseField(prefix, "shoulderRotation"), "Shoulders angle");
            Position(data, WeaponSetupMenu.PoseField(prefix, "rightElbowHint"), "Right elbow points to", 1.5f);
            Position(data, WeaponSetupMenu.PoseField(prefix, "leftElbowHint"), "Left elbow points to", 1.5f);

            Header("This weapon, both poses");
            Slider(data.FindProperty("armScale"), "Arm size", 0.5f, 2f);
            Slider(data.FindProperty("gripRadius"), "Palm distance from grip", 0f, 0.06f);
            Curl(data.FindProperty("rightCurl"), "Right fingers bend");
            Curl(data.FindProperty("leftCurl"), "Left fingers bend");

            Header("Copy");
            using (new EditorGUILayout.HorizontalScope())
            {
                string other = aim ? "hip" : "aim";
                if (GUILayout.Button($"Copy hands, shoulders and elbows from the {other} pose"))
                    WeaponSetupMenu.CopyPose(data, aim ? "" : "aim", prefix);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                copyFrom = Mathf.Clamp(EditorGUILayout.Popup(copyFrom, weapons.Select(w => $"Copy this pose from: {w.DisplayName}").ToArray()), 0, weapons.Length - 1);
                if (GUILayout.Button("Copy", GUILayout.Width(60f)) && weapons[copyFrom] != weapon)
                {
                    var source = new SerializedObject(weapons[copyFrom]);
                    WeaponSetupMenu.CopyPose(source, prefix, prefix, data);
                }
            }
            EditorGUILayout.EndScrollView();

            if (data.ApplyModifiedProperties())
                EditorUtility.SetDirty(weapon);
            if (GUILayout.Button("Save assets"))
                AssetDatabase.SaveAssets();
        }

        private static void Header(string text)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

        private static void Position(SerializedObject target, string field, string label, float range)
        {
            SerializedProperty property = target.FindProperty(field);
            Vector3 value = property.vector3Value;
            EditorGUILayout.LabelField(label);
            EditorGUI.indentLevel++;
            value.x = EditorGUILayout.Slider("Left – right", value.x, -range, range);
            value.y = EditorGUILayout.Slider("Down – up", value.y, -range, range);
            value.z = EditorGUILayout.Slider("Back – forward", value.z, -range, range);
            EditorGUI.indentLevel--;
            property.vector3Value = value;
        }

        private static void Angles(SerializedObject target, string field, string label)
        {
            SerializedProperty property = target.FindProperty(field);
            Vector3 value = property.vector3Value;
            EditorGUILayout.LabelField(label);
            EditorGUI.indentLevel++;
            value.x = EditorGUILayout.Slider("Tilt (pitch)", Wrap(value.x), -180f, 180f);
            value.y = EditorGUILayout.Slider("Turn (yaw)", Wrap(value.y), -180f, 180f);
            value.z = EditorGUILayout.Slider("Roll", Wrap(value.z), -180f, 180f);
            EditorGUI.indentLevel--;
            property.vector3Value = value;
        }

        private static void Curl(SerializedProperty property, string label)
        {
            Vector3 value = property.vector3Value;
            EditorGUILayout.LabelField(label);
            EditorGUI.indentLevel++;
            value.x = EditorGUILayout.Slider("Index finger", value.x, -60f, 120f);
            value.y = EditorGUILayout.Slider("Other fingers", value.y, -60f, 120f);
            value.z = EditorGUILayout.Slider("Thumb", value.z, -60f, 120f);
            EditorGUI.indentLevel--;
            property.vector3Value = value;
        }

        private static void Slider(SerializedProperty property, string label, float min, float max)
        {
            property.floatValue = EditorGUILayout.Slider(label, property.floatValue, min, max);
        }

        private static float Wrap(float degrees) => Mathf.Repeat(degrees + 180f, 360f) - 180f;
    }
}
