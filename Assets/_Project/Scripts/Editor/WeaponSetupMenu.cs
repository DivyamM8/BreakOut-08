using System.Collections.Generic;
using System.IO;
using System.Linq;
using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Player;
using BreakOut08.UI;
using BreakOut08.Weapons;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 14 setup.
    /// BreakOut08 > Phase 14 > Set Up Weapons (with Main open):
    /// - imports the four gun models (Art/Models/Weapons, FBX or OBJ; OBJ gets URP materials from its .mtl colours);
    ///   a model with a texture set next to it ({file}_BaseColor/_Normal/_MetallicSmoothness/_AO.png) gets one URP
    ///   Lit material from it instead; skinned (rigged) models are baked into a plain mesh in their rest pose;
    /// - builds a view prefab per weapon (Prefabs/Weapons): the model scaled to real length, barrel along +Z (the end
    ///   with the slimmer profile is taken as the muzzle), centred, with its muzzle and sights measured;
    /// - creates Config/Weapons/*.asset (stats, view positions; existing assets keep their values) and assigns the
    ///   sounds in Audio/Weapons to empty fields;
    /// - builds the glass gun cabinet Prefabs/Props/Weapon_Rack.prefab (assault rifle, SMG, shotgun);
    /// - gives the player prefab PlayerWeapons (with the pistol), a WeaponHolder under the camera, WeaponEffects, and
    ///   a near clip plane close enough for the gun in the hands;
    /// - adds PlayerWeapons to the Game Over/escape switch-off list, builds Level/UI/WeaponHudCanvas, and rebuilds the
    ///   building (the rack goes on the spawn room's 'R' wall).
    /// BreakOut08 > Phase 14 > Build Weapons Sandbox: a separate test scene with the rack and shooting targets.
    /// </summary>
    public static class WeaponSetupMenu
    {
        public const string RackPrefabPath = "Assets/_Project/Prefabs/Props/Weapon_Rack.prefab";
        private const string ModelFolder = "Assets/_Project/Art/Models/Weapons";
        private const string ViewFolder = "Assets/_Project/Prefabs/Weapons";
        private const string DataFolder = "Assets/_Project/Config/Weapons";
        private const string MaterialFolder = "Assets/_Project/Materials/Weapons";
        private const string SoundFolder = "Assets/_Project/Audio/Weapons";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string SandboxPath = "Assets/_Project/Scenes/Sandbox_Weapons.unity";
        private const string HudName = "WeaponHudCanvas";
        private const string ArmsModelPath = "Assets/_Project/Art/Models/Arms/FPSArms.fbx";
        private const string ArmsConfigPath = "Assets/_Project/Config/ViewArms.asset";
        /// <summary>Changes when the measuring changes, so every weapon is measured again (v2: barrel-line centring, v3: real sight picture, v4: muzzle test by end cross-section, hand grips, v5: AK mesh unbaked, pistol aimed further out).</summary>
        private const string MeasureVersion = "@v5";

        private sealed class Spec
        {
            public string Id;
            public string Model;
            public string Name;
            public string Summary;
            public float Length;
            public WeaponData.FireMode Mode;
            public float Rpm;
            public float Damage;
            public int Pellets = 1;
            public float Range;
            public float Falloff;
            public float Hip;
            public float Aim;
            public float Moving;
            public float PerShot;
            public float RecoilUp;
            public float RecoilSide;
            public float Kick;
            public int Magazine;
            public int Reserve;
            public float Reload;
            public bool OneByOne;
            public float AimFov;
            /// <summary>Parts of the model file left out of the view (e.g. a loose shell lying beside the gun).</summary>
            public string[] Exclude = new string[0];
            /// <summary>Right hand on the pistol grip: x in metres, y in gun lengths from the barrel line, z as a fraction of the length from the butt.</summary>
            public Vector3 RightGrip;
            /// <summary>Left hand on the handguard or pump (pistol: under the right hand), same units.</summary>
            public Vector3 LeftGrip;
        }

        private sealed class Measure
        {
            public float Length;
            public float HalfWidth;
            public float SightTop;
            public Vector3 Muzzle;
            /// <summary>The point aimed through: a red dot's centre, else the top of the front sight.</summary>
            public Vector3 Sight;
            /// <summary>The back end of the gun (the butt of the stock).</summary>
            public float Rear;
        }

        // Starting values (decision 11 weapons). Tune them in Config/Weapons afterwards; this list is only used when
        // an asset is created.
        private static readonly Spec[] Specs =
        {
            new Spec { Id = "AssaultRifle", Model = "AK47/AK47_2", Name = "Assault Rifle", Summary = "automatic · 30 rounds · steady at range", Length = 0.88f, RightGrip = new Vector3(0f, -0.085f, 0.275f), LeftGrip = new Vector3(0f, 0f, 0.68f),
                Mode = WeaponData.FireMode.Automatic, Rpm = 600f, Damage = 24f, Range = 150f, Falloff = 50f, Hip = 2.2f, Aim = 0.35f, Moving = 2.5f, PerShot = 0.35f,
                RecoilUp = 0.9f, RecoilSide = 0.35f, Kick = 0.04f, Magazine = 30, Reserve = 90, Reload = 2.1f, AimFov = 48f },
            new Spec { Id = "SMG", Model = "MPX/MPX", Name = "SMG", Summary = "automatic · 35 rounds · fast, close range", Length = 0.68f, RightGrip = new Vector3(0f, -0.12f, 0.45f), LeftGrip = new Vector3(0f, 0.035f, 0.84f),
                Mode = WeaponData.FireMode.Automatic, Rpm = 840f, Damage = 16f, Range = 80f, Falloff = 20f, Hip = 3f, Aim = 0.9f, Moving = 1.5f, PerShot = 0.3f,
                RecoilUp = 0.55f, RecoilSide = 0.45f, Kick = 0.03f, Magazine = 35, Reserve = 105, Reload = 1.8f, AimFov = 55f },
            new Spec { Id = "Shotgun", Model = "Remington870/Remington870", Name = "Shotgun", Summary = "pump · 6 shells · devastating up close", Length = 1f, RightGrip = new Vector3(0f, -0.075f, 0.21f), LeftGrip = new Vector3(0f, -0.028f, 0.68f), Exclude = new[] { "Bullet_l", "Circle" },
                Mode = WeaponData.FireMode.Pump, Rpm = 70f, Damage = 14f, Pellets = 8, Range = 40f, Falloff = 8f, Hip = 5.5f, Aim = 4f, Moving = 1f, PerShot = 0f,
                RecoilUp = 4f, RecoilSide = 1.2f, Kick = 0.12f, Magazine = 6, Reserve = 24, Reload = 0.5f, OneByOne = true, AimFov = 60f },
            new Spec { Id = "Pistol", Model = "Pistol/Pistol", Name = "Pistol", Summary = "semi-automatic · 12 rounds · always with you", Length = 0.2f, Exclude = new[] { "bullet", "bullet_1" }, RightGrip = new Vector3(0f, -0.3f, 0.25f), LeftGrip = new Vector3(-0.025f, -0.4f, 0.22f),
                Mode = WeaponData.FireMode.SemiAutomatic, Rpm = 400f, Damage = 26f, Range = 80f, Falloff = 25f, Hip = 1.8f, Aim = 0.5f, Moving = 1.5f, PerShot = 0.6f,
                RecoilUp = 1.6f, RecoilSide = 0.5f, Kick = 0.05f, Magazine = 12, Reserve = 36, Reload = 1.5f, AimFov = 60f },
        };

        [MenuItem("BreakOut08/Phase 14/Set Up Weapons")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path) || Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[WeaponSetup] Open and save Main first (and import TMP Essential Resources).");
                return;
            }

            Dictionary<string, WeaponData> weapons = BuildWeapons();
            BuildRack(new[] { weapons["AssaultRifle"], weapons["SMG"], weapons["Shotgun"] });
            SetUpPlayer(weapons["Pistol"]);

            var gameState = GameOverSetupMenu.FindInScene<GameStateController>(scene);
            var playerWeapons = GameOverSetupMenu.FindInScene<PlayerWeapons>(scene);
            if (gameState != null && playerWeapons != null)
                AddToDisableList(gameState, playerWeapons);
            Transform ui = GameOverSetupMenu.GetOrCreateChild(BuildingBuilder.GetOrCreateRoot(scene, "Level"), "UI");
            BuildHud(ui, playerWeapons);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[WeaponSetup] Weapons, rack, player and HUD set up.");
            BuildingBuilder.BuildBuilding();
        }

        // ---------------------------------------------------------------- Models, view prefabs and data

        private static Dictionary<string, WeaponData> BuildWeapons()
        {
            BlockoutGeometry.EnsureFolder(ViewFolder);
            BlockoutGeometry.EnsureFolder(DataFolder);
            BlockoutGeometry.EnsureFolder(MaterialFolder);
            var result = new Dictionary<string, WeaponData>();
            foreach (Spec spec in Specs)
            {
                GameObject model = ImportModel(spec.Model);
                if (model == null)
                {
                    Debug.LogError($"[WeaponSetup] Missing model {ModelFolder}/{spec.Model}.fbx or .obj");
                    continue;
                }
                GameObject view = BuildViewPrefab(spec, model, out Measure measure);
                result[spec.Id] = GetOrCreateData(spec, view, measure);
            }
            return result;
        }

        /// <summary>
        /// Imports Art/Models/Weapons/{file}.fbx (preferred) or .obj. OBJ models get URP materials from their .mtl
        /// colours; FBX models keep their own materials and textures (converted to URP by Unity's importer).
        /// </summary>
        private static GameObject ImportModel(string file)
        {
            string fbx = $"{ModelFolder}/{file}.fbx";
            string path = AssetImporter.GetAtPath(fbx) is ModelImporter ? fbx : $"{ModelFolder}/{file}.obj";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return null;
            foreach (KeyValuePair<string, Color> entry in ReadMtl($"{ModelFolder}/{file}.mtl"))
            {
                bool metal = entry.Key.ToLowerInvariant().Contains("metal");
                Material material = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, $"{Path.GetFileName(file)}_{entry.Key}", entry.Value.gamma, metal ? 0.6f : 0.1f, metal ? 0.45f : 0.3f);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), entry.Key), material);
            }
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importAnimation = false;
            importer.isReadable = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Diffuse colours (Kd, linear) by material name from a Wavefront .mtl file.</summary>
        private static Dictionary<string, Color> ReadMtl(string path)
        {
            var colours = new Dictionary<string, Color>();
            string full = Path.Combine(Directory.GetCurrentDirectory(), path);
            if (!File.Exists(full))
                return colours;
            string current = null;
            foreach (string raw in File.ReadAllLines(full))
            {
                string[] parts = raw.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && parts[0] == "newmtl")
                    current = parts[1];
                else if (parts.Length >= 4 && parts[0] == "Kd" && current != null)
                    colours[current] = new Color(Parse(parts[1]), Parse(parts[2]), Parse(parts[3]));
            }
            return colours;
        }

        private static float Parse(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        private static GameObject BuildViewPrefab(Spec spec, GameObject modelAsset, out Measure measure)
        {
            var root = new GameObject(spec.Id);
            try
            {
                // The imported model goes inside a holder that is turned, scaled and moved; the model keeps its own
                // root transform. (A single-node FBX such as the AK-47 has its scale and tilt on that root, which
                // setting it directly wiped out: the gun came out 100 times too small and on its side.)
                var model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                var imported = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                imported.transform.SetParent(model.transform, false);
                PrepareModel(spec, imported);

                // Turn the model's longest horizontal axis (X or Z) to Z, then choose the direction where the muzzle
                // (the slimmer end, away from the stock and grip) points forward. Models are expected upright (Y up).
                Bounds raw = BoundsOf(Points(root));
                float turn = raw.size.x > raw.size.z ? 90f : 0f;
                model.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                List<Vector3> points = Points(root);
                Bounds bounds = BoundsOf(points);
                if (EndArea(points, bounds, true) > EndArea(points, bounds, false))
                    model.transform.localRotation = Quaternion.Euler(0f, turn + 180f, 0f);

                bounds = BoundsOf(Points(root));
                model.transform.localScale = Vector3.one * (spec.Length / Mathf.Max(0.01f, bounds.size.z));
                bounds = BoundsOf(Points(root));
                model.transform.localPosition = -bounds.center;
                // Centre on the barrel line, not the bounding box: parts sticking out to one side (a charging handle)
                // would otherwise put the barrel off the gun's centre line.
                points = Points(root);
                bounds = BoundsOf(points);
                float barrelX = points.Where(p => p.z >= bounds.max.z - 0.03f * bounds.size.z).Average(p => p.x);
                model.transform.localPosition -= new Vector3(barrelX, 0f, 0f);
                points = Points(root);
                bounds = BoundsOf(points);

                measure = new Measure { Length = bounds.size.z, HalfWidth = Mathf.Max(bounds.max.x, -bounds.min.x) };
                float front = bounds.max.z - 0.03f * bounds.size.z;
                List<Vector3> tip = points.Where(p => p.z >= front).ToList();
                measure.Muzzle = new Vector3(tip.Average(p => p.x), tip.Average(p => p.y), bounds.max.z);
                List<Vector3> body = points.Where(p => p.z > bounds.min.z + 0.2f * bounds.size.z && p.z < bounds.max.z - 0.1f * bounds.size.z).ToList();
                measure.SightTop = body.Count > 0 ? body.Max(p => p.y) : bounds.max.y;
                measure.Rear = bounds.min.z;
                measure.Sight = SightPoint(root, points, bounds);

                foreach (Collider part in root.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(part);
                foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true))
                    part.shadowCastingMode = ShadowCastingMode.Off;
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ViewFolder}/{spec.Id}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Leaves out the spec's excluded parts, bakes skinned meshes into plain ones (rest pose) and gives the model its
        /// textured material (plus glass and a glowing red dot for sight parts) when a texture set exists.
        /// </summary>
        private static void PrepareModel(Spec spec, GameObject model)
        {
            var skinned = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (spec.Exclude.Length > 0 || skinned.Length > 0)
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                if (part != null && part != model.transform && spec.Exclude.Contains(part.name))
                    Object.DestroyImmediate(part.gameObject);
            }

            // Skinned meshes are shown as plain meshes in their modelled shape (on the same object). Baking them in the
            // bones' current pose instead moved parts of the AK-47 away from the gun.
            foreach (SkinnedMeshRenderer skin in skinned)
            {
                GameObject owner = skin.gameObject;
                Mesh mesh = skin.sharedMesh;
                Material[] materials = skin.sharedMaterials;
                Object.DestroyImmediate(skin);
                owner.AddComponent<MeshFilter>().sharedMesh = mesh;
                owner.AddComponent<MeshRenderer>().sharedMaterials = materials;
            }

            Material textured = TexturedMaterial(spec.Model);
            Dictionary<string, Material> sets = TextureSets(spec.Model);
            if (textured == null && sets.Count == 0)
                return;
            Material glass = BlockoutGeometry.GetOrCreateTransparentMaterial(MaterialFolder, "Sight_Glass", new Color(0.55f, 0.65f, 0.7f, 0.18f), 0.95f);
            Material dot = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Sight_Dot", new Color(0.6f, 0f, 0f), new Color(6f, 0.05f, 0.02f));
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string source = slots[i] != null ? slots[i].name.ToLowerInvariant() : "";
                    // A texture set named after part of the model's material name (AK-47: "Metal", "Wood") wins;
                    // otherwise the model's own set ({file}_BaseColor.png).
                    Material set = sets.Where(entry => source.Contains(entry.Key)).Select(entry => entry.Value).FirstOrDefault();
                    if (source.Contains("glass"))
                        slots[i] = glass;
                    else if (source.Contains("dot"))
                        slots[i] = dot;
                    else if (set != null)
                        slots[i] = set;
                    else if (textured != null)
                        slots[i] = textured;
                }
                renderer.sharedMaterials = slots;
            }
        }

        /// <summary>
        /// Extra texture sets in a model's folder, for models with several materials: {Part}_BaseColor.png etc. becomes
        /// the material for every model material whose name contains "part" (lower case). The model's own set
        /// ({file}_BaseColor.png) is not included.
        /// </summary>
        private static Dictionary<string, Material> TextureSets(string file)
        {
            var sets = new Dictionary<string, Material>();
            string folder = Path.GetDirectoryName($"{ModelFolder}/{file}").Replace('\\', '/');
            string own = Path.GetFileName(file);
            if (folder == ModelFolder)
                return sets;
            foreach (string path in Directory.GetFiles(Path.Combine(Directory.GetCurrentDirectory(), folder), "*_BaseColor.png"))
            {
                string part = Path.GetFileName(path);
                part = part.Substring(0, part.Length - "_BaseColor.png".Length);
                if (part == own)
                    continue;
                Material material = TexturedMaterialAt($"{folder}/{part}", $"{own}_{part}");
                if (material != null)
                    sets[part.ToLowerInvariant()] = material;
            }
            return sets;
        }

        /// <summary>A URP Lit material from the texture set beside a model ({file}_BaseColor.png etc.), or null if there is none.</summary>
        private static Material TexturedMaterial(string file)
        {
            return TexturedMaterialAt($"{ModelFolder}/{file}", Path.GetFileName(file));
        }

        /// <summary>A URP Lit material from {prefix}_BaseColor.png etc., saved as Materials/Weapons/{materialName}.mat.</summary>
        internal static Material TexturedMaterialAt(string prefix, string materialName, string materialFolder = MaterialFolder)
        {
            Texture2D Texture(string suffix, bool linear, bool normal)
            {
                string path = $"{prefix}_{suffix}.png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    return null;
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !linear;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            Texture2D baseColor = Texture("BaseColor", false, false);
            if (baseColor == null)
                return null;
            Texture2D normalMap = Texture("Normal", true, true);
            Texture2D metallic = Texture("MetallicSmoothness", true, false);
            Texture2D occlusion = Texture("AO", true, false);

            BlockoutGeometry.EnsureFolder(materialFolder);
            string materialPath = $"{materialFolder}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", baseColor);
            material.SetColor("_BaseColor", Color.white);
            void Map(string property, string keyword, Texture2D texture)
            {
                material.SetTexture(property, texture);
                if (texture != null)
                    material.EnableKeyword(keyword);
                else
                    material.DisableKeyword(keyword);
            }
            Map("_BumpMap", "_NORMALMAP", normalMap);
            Map("_MetallicGlossMap", "_METALLICSPECGLOSSMAP", metallic);
            Map("_OcclusionMap", "_OCCLUSIONMAP", occlusion);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_BumpScale", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// The aiming point: the centre of a sight window (Sight_Glass) or red dot (Sight_Dot) if the gun has one, else
        /// the highest point of its front 15 % (the front sight post), on the barrel line.
        /// </summary>
        private static Vector3 SightPoint(GameObject root, List<Vector3> points, Bounds bounds)
        {
            var dotPoints = new List<Vector3>();
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterial == null || (renderer.sharedMaterial.name != "Sight_Dot" && renderer.sharedMaterial.name != "Sight_Glass") || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                dotPoints.AddRange(filter.sharedMesh.vertices.Select(v => toRoot.MultiplyPoint3x4(v)));
            }
            if (dotPoints.Count > 0)
            {
                Bounds dot = BoundsOf(dotPoints);
                return new Vector3(0f, dot.center.y, dot.center.z);
            }
            List<Vector3> front = points.Where(p => p.z >= bounds.max.z - 0.15f * bounds.size.z && Mathf.Abs(p.x) < 0.02f).ToList();
            if (front.Count == 0)
                front = points.Where(p => p.z >= bounds.max.z - 0.15f * bounds.size.z).ToList();
            Vector3 top = front.OrderByDescending(p => p.y).First();
            return new Vector3(0f, top.y, top.z);
        }

        private static List<Vector3> Points(GameObject root)
        {
            var points = new List<Vector3>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                    points.Add(toRoot.MultiplyPoint3x4(vertex));
            }
            return points;
        }

        private static Bounds BoundsOf(List<Vector3> points)
        {
            var bounds = new Bounds(points.Count > 0 ? points[0] : Vector3.zero, Vector3.zero);
            foreach (Vector3 point in points)
                bounds.Encapsulate(point);
            return bounds;
        }

        /// <summary>
        /// Cross-section (height x width) of the model's last (front = +Z) or first 3 % along its length: the muzzle is
        /// the end with the smaller one. (Comparing the heights of the last 15 % failed on the MPX, whose raised front
        /// sight made its muzzle end look taller than the stock.)
        /// </summary>
        private static float EndArea(List<Vector3> points, Bounds bounds, bool front)
        {
            float cut = front ? bounds.max.z - 0.03f * bounds.size.z : bounds.min.z + 0.03f * bounds.size.z;
            List<Vector3> end = points.Where(p => front ? p.z >= cut : p.z <= cut).ToList();
            return end.Count == 0 ? 0f : (end.Max(p => p.y) - end.Min(p => p.y)) * (end.Max(p => p.x) - end.Min(p => p.x));
        }

        private static WeaponData GetOrCreateData(Spec spec, GameObject view, Measure m)
        {
            string path = $"{DataFolder}/{spec.Id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            bool created = data == null;
            if (created)
            {
                data = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(data, path);
            }

            var serialized = new SerializedObject(data);
            serialized.FindProperty("viewPrefab").objectReferenceValue = view;
            SerializedProperty measured = serialized.FindProperty("measuredModel");
            string measureId = spec.Model + MeasureVersion;
            if (!created && measured.stringValue != measureId)
            {
                // New model: measure its muzzle and redo the hold and aim positions (stats and sounds are kept).
                bool pistolSize = spec.Length < 0.4f;
                serialized.FindProperty("hipPosition").vector3Value = new Vector3(pistolSize ? 0.13f : 0.15f, -0.12f - m.SightTop, Mathf.Max(0.3f, 0.12f + m.Length * 0.28f));
                serialized.FindProperty("muzzle").vector3Value = m.Muzzle;
                serialized.FindProperty("ejectionPort").vector3Value = new Vector3(m.HalfWidth, m.SightTop * 0.5f, m.Length * 0.1f);
                SetAimPose(serialized, spec, m);
                SetHands(serialized, spec, m);
                Debug.Log($"[WeaponSetup] {spec.Name}: model {spec.Model} measured; hold and aim positions recalculated.");
            }
            measured.stringValue = measureId;
            if (created)
            {
                bool pistol = spec.Length < 0.4f;
                float hipZ = Mathf.Max(0.3f, 0.12f + m.Length * 0.28f);
                serialized.FindProperty("displayName").stringValue = spec.Name;
                serialized.FindProperty("summary").stringValue = spec.Summary;
                serialized.FindProperty("fireMode").enumValueIndex = (int)spec.Mode;
                serialized.FindProperty("roundsPerMinute").floatValue = spec.Rpm;
                serialized.FindProperty("damage").floatValue = spec.Damage;
                serialized.FindProperty("pellets").intValue = spec.Pellets;
                serialized.FindProperty("range").floatValue = spec.Range;
                serialized.FindProperty("falloffStart").floatValue = spec.Falloff;
                serialized.FindProperty("hipSpread").floatValue = spec.Hip;
                serialized.FindProperty("aimSpread").floatValue = spec.Aim;
                serialized.FindProperty("movingSpread").floatValue = spec.Moving;
                serialized.FindProperty("spreadPerShot").floatValue = spec.PerShot;
                serialized.FindProperty("recoilUp").floatValue = spec.RecoilUp;
                serialized.FindProperty("recoilSide").floatValue = spec.RecoilSide;
                serialized.FindProperty("kickBack").floatValue = spec.Kick;
                serialized.FindProperty("magazineSize").intValue = spec.Magazine;
                serialized.FindProperty("startingReserve").intValue = spec.Reserve;
                serialized.FindProperty("reloadSeconds").floatValue = spec.Reload;
                serialized.FindProperty("reloadsOneByOne").boolValue = spec.OneByOne;
                serialized.FindProperty("aimFieldOfView").floatValue = spec.AimFov;
                serialized.FindProperty("hipPosition").vector3Value = new Vector3(pistol ? 0.13f : 0.15f, -0.12f - m.SightTop, hipZ);
                serialized.FindProperty("muzzle").vector3Value = m.Muzzle;
                serialized.FindProperty("ejectionPort").vector3Value = new Vector3(m.HalfWidth, m.SightTop * 0.5f, m.Length * 0.1f);
            }
            if (created)
            {
                SetAimPose(serialized, spec, m);
                SetHands(serialized, spec, m);
            }
            AssignSounds(serialized, spec.Id);
            OwnArms(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>
        /// Real sight picture (set when a weapon is created or its model is measured again): the gun level and straight,
        /// its sight (red dot, else front sight post) on the camera's forward axis, i.e. on the crosshair. Long guns sit
        /// with the butt 0.2 m behind the eye (cheek on the stock); the pistol is held out with its back 0.3 m ahead.
        /// </summary>
        /// <summary>
        /// Hand grip points from the spec (fractions of the measured gun) and hand angles: right hand round the pistol
        /// grip (knuckles forward and down, palm facing the grip from the right); left hand under the handguard or pump
        /// (knuckles forward and to the right, palm up); pistol: left hand cupped under the right.
        /// </summary>
        private static void SetHands(SerializedObject serialized, Spec spec, Measure m)
        {
            bool pistol = spec.Length < 0.4f;
            Vector3 Point(Vector3 grip) => new Vector3(grip.x, m.Muzzle.y + grip.y * m.Length, m.Rear + grip.z * m.Length);
            Vector3 Euler(Vector3 knuckles, Vector3 palm) => Quaternion.LookRotation(knuckles.normalized, palm.normalized).eulerAngles;
            serialized.FindProperty("rightHandPosition").vector3Value = Point(spec.RightGrip);
            serialized.FindProperty("leftHandPosition").vector3Value = Point(spec.LeftGrip);
            serialized.FindProperty("aimRightHandPosition").vector3Value = Point(spec.RightGrip);
            serialized.FindProperty("aimLeftHandPosition").vector3Value = Point(spec.LeftGrip);
            serialized.FindProperty("rightHandRotation").vector3Value = Euler(new Vector3(-0.2f, -0.45f, 0.85f), Vector3.left);
            serialized.FindProperty("leftHandRotation").vector3Value = pistol
                ? Euler(new Vector3(0.55f, -0.3f, 0.75f), new Vector3(1f, 0.3f, 0f))
                : Euler(new Vector3(0.5f, 0.2f, 0.85f), new Vector3(0.45f, 0.9f, 0f));
            serialized.FindProperty("aimRightHandRotation").vector3Value = serialized.FindProperty("rightHandRotation").vector3Value;
            serialized.FindProperty("aimLeftHandRotation").vector3Value = serialized.FindProperty("leftHandRotation").vector3Value;
        }

        /// <summary>
        /// Gives a weapon its own arm settings (from Config/ViewArms) and an aim pose (a copy of its hip pose) when it
        /// has none yet, so tuning one weapon never changes another. Existing settings are kept.
        /// </summary>
        private static void OwnArms(SerializedObject serialized)
        {
            var config = AssetDatabase.LoadAssetAtPath<ViewArmsConfig>(ArmsConfigPath);
            if (!serialized.FindProperty("ownArmSettings").boolValue && config != null)
            {
                serialized.FindProperty("ownArmSettings").boolValue = true;
                serialized.FindProperty("armScale").floatValue = config.Scale;
                serialized.FindProperty("shoulderOffset").vector3Value = config.RootOffset;
                serialized.FindProperty("shoulderRotation").vector3Value = config.RootRotation.eulerAngles;
                serialized.FindProperty("rightElbowHint").vector3Value = config.RightElbowHint;
                serialized.FindProperty("leftElbowHint").vector3Value = config.LeftElbowHint;
                serialized.FindProperty("gripRadius").floatValue = config.GripRadius;
                serialized.FindProperty("rightCurl").vector3Value = config.RightCurl;
                serialized.FindProperty("leftCurl").vector3Value = config.LeftCurl;
            }
            if (!serialized.FindProperty("ownAimPose").boolValue)
            {
                CopyPose(serialized, "", "aim");
                serialized.FindProperty("ownAimPose").boolValue = true;
            }
        }

        /// <summary>The fields of one pose: "" = hip (shoulderOffset, rightHandPosition, ...), "aim" = aimShoulderOffset, ...</summary>
        internal static readonly string[] PoseFields =
            { "shoulderOffset", "shoulderRotation", "rightElbowHint", "leftElbowHint", "rightHandPosition", "rightHandRotation", "leftHandPosition", "leftHandRotation" };

        internal static string PoseField(string pose, string field) => pose == "" ? field : pose + char.ToUpperInvariant(field[0]) + field.Substring(1);

        /// <summary>Copies the arm and hand fields of one pose to another (within one weapon, or between two weapons).</summary>
        internal static void CopyPose(SerializedObject from, string fromPose, string toPose, SerializedObject to = null)
        {
            to = to ?? from;
            foreach (string field in PoseFields)
                to.FindProperty(PoseField(toPose, field)).vector3Value = from.FindProperty(PoseField(fromPose, field)).vector3Value;
        }

        private static void SetAimPose(SerializedObject serialized, Spec spec, Measure m)
        {
            bool pistol = spec.Length < 0.4f;
            float z = pistol ? 0.45f - m.Rear : -0.2f - m.Rear;
            z = Mathf.Max(z, 0.12f - m.Sight.z);
            serialized.FindProperty("aimRotation").vector3Value = Vector3.zero;
            serialized.FindProperty("aimPosition").vector3Value = new Vector3(-m.Sight.x, -m.Sight.y, z);
        }

        /// <summary>
        /// Assigns the sounds in Audio/Weapons on every run: {Id}_Shot_*, {Id}_Reload, {Id}_Action (else Rifle_Action),
        /// Dry_Fire and Equip. Replace a file there (same name) to change a weapon's sound.
        /// </summary>
        private static void AssignSounds(SerializedObject serialized, string id)
        {
            AudioClip Clip(string soundName) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFolder}/{soundName}.ogg")
                                                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFolder}/{soundName}.wav");
            SerializedProperty shots = serialized.FindProperty("shots");
            // The files in Audio/Weapons are the source: the shot list is rebuilt from them on every run, so replaced
            // or removed recordings take effect (and no reference is left to a deleted file).
            if (AssetDatabase.IsValidFolder(SoundFolder))
            {
                AudioClip[] clips = AssetDatabase.FindAssets("t:AudioClip", new[] { SoundFolder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith($"{id}_Shot"))
                    .OrderBy(p => p)
                    .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                    .ToArray();
                shots.arraySize = clips.Length;
                for (int i = 0; i < clips.Length; i++)
                    shots.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }
            void One(string field, AudioClip clip)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (clip != null)
                    property.objectReferenceValue = clip;
            }
            One("reload", Clip($"{id}_Reload"));
            One("action", Clip($"{id}_Action") ?? Clip("Rifle_Action"));
            One("dryFire", Clip("Dry_Fire"));
            One("equip", Clip("Equip"));
        }

        // ---------------------------------------------------------------- Rack

        /// <summary>
        /// The glass gun cabinet: 2.4 m wide, 2.1 m tall, standing against the wall (pivot on the wall line like the
        /// wall props, cabinet on the local +Z side). Three guns stand upright inside behind two glass doors.
        /// </summary>
        private static void BuildRack(WeaponData[] weapons)
        {
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(RackPrefabPath).Replace('\\', '/'));
            Material metal = KitMaterial(ArchitectureKitBuilder.MetalMaterial);
            Material glass = KitMaterial(ArchitectureKitBuilder.GlassMaterial);
            Material plate = KitMaterial(ArchitectureKitBuilder.LinePaintMaterial);
            Material painted = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Furniture/Prop_PaintedSteel.mat") ?? metal;

            const float halfWidth = 1.2f;
            const float height = 2.1f;
            const float back = 0.12f;
            const float front = 0.62f;
            var root = new GameObject("Weapon_Rack");
            try
            {
                Transform t = root.transform;
                BlockoutGeometry.Box(t, "Back", new Vector3(-halfWidth, 0f, back), new Vector3(halfWidth, height, back + 0.03f), painted);
                BlockoutGeometry.Box(t, "Side_Left", new Vector3(-halfWidth, 0f, back), new Vector3(-halfWidth + 0.05f, height, front), painted);
                BlockoutGeometry.Box(t, "Side_Right", new Vector3(halfWidth - 0.05f, 0f, back), new Vector3(halfWidth, height, front), painted);
                BlockoutGeometry.Box(t, "Top", new Vector3(-halfWidth, height - 0.06f, back), new Vector3(halfWidth, height, front), painted);
                BlockoutGeometry.Box(t, "Base", new Vector3(-halfWidth, 0f, back), new Vector3(halfWidth, 0.2f, front), painted);
                BlockoutGeometry.Box(t, "Top_Bar", new Vector3(-halfWidth + 0.05f, 1.9f, back + 0.03f), new Vector3(halfWidth - 0.05f, 1.94f, back + 0.08f), metal, false);
                Bulb(t, new Vector3(0f, height - 0.1f, back + 0.2f), metal);

                var rack = root.AddComponent<WeaponRack>();
                Transform leftDoor = Door(t, "Door_Left", -halfWidth, 1f, front, height, glass, metal);
                Transform rightDoor = Door(t, "Door_Right", halfWidth, -1f, front, height, glass, metal);

                float[] slots = { -0.75f, 0f, 0.75f };
                for (int i = 0; i < weapons.Length && i < slots.Length; i++)
                    RackGun(t, rack, weapons[i], new Vector3(slots[i], EyeLevel, back + 0.25f), plate, metal);

                var settings = new SerializedObject(rack);
                settings.FindProperty("leftDoor").objectReferenceValue = leftDoor;
                settings.FindProperty("rightDoor").objectReferenceValue = rightDoor;
                settings.ApplyModifiedPropertiesWithoutUndo();

                MeshMerger.MergePiece(t, "Weapon_Rack");
                BoxMeshLibrary.SaveIfDirty();
                MeshMerger.SaveIfDirty(MeshMerger.KitAssetPath);
                PrefabUtility.SaveAsPrefabAsset(root, RackPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Middle height of the guns in the rack (eye level).</summary>
        private const float EyeLevel = 1.45f;

        /// <summary>A small warm bulb in a cage at the top of the cabinet, with a mild yellowish light.</summary>
        private static void Bulb(Transform parent, Vector3 position, Material metal)
        {
            Material glow = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Rack_Bulb", new Color(1f, 0.9f, 0.7f), new Color(2.2f, 1.6f, 0.8f));
            Transform bulb = BlockoutGeometry.Group(parent, "Bulb");
            bulb.localPosition = position;
            BlockoutGeometry.Box(bulb, "Socket", new Vector3(-0.03f, 0.04f, -0.03f), new Vector3(0.03f, 0.1f, 0.03f), metal, false);
            GameObject glass = BlockoutGeometry.Box(bulb, "Glow", new Vector3(-0.035f, -0.04f, -0.035f), new Vector3(0.035f, 0.04f, 0.035f), glow, false);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(bulb, false);
            lightObject.transform.localPosition = new Vector3(0f, -0.08f, 0.05f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.82f, 0.55f);
            light.intensity = 1.6f;
            light.range = 2.2f;
            light.shadows = LightShadows.None;
        }

        /// <summary>A glass door leaf hinged at <paramref name="hingeX"/>, extending towards the middle.</summary>
        private static Transform Door(Transform parent, string doorName, float hingeX, float towardsMiddle, float z, float height, Material glass, Material metal)
        {
            Transform hinge = BlockoutGeometry.Group(parent, doorName);
            hinge.localPosition = new Vector3(hingeX, 0f, z + 0.01f);
            float width = 1.18f * towardsMiddle;
            Vector3 a = new Vector3(0f, 0.22f, -0.012f);
            Vector3 b = new Vector3(width, height - 0.08f, 0.012f);
            GameObject pane = BlockoutGeometry.Box(hinge, "Glass", a, b, glass);
            pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            BlockoutGeometry.Box(hinge, "Frame_Bottom", new Vector3(0f, 0.2f, -0.02f), new Vector3(width, 0.25f, 0.02f), metal, false);
            BlockoutGeometry.Box(hinge, "Frame_Top", new Vector3(0f, height - 0.11f, -0.02f), new Vector3(width, height - 0.06f, 0.02f), metal, false);
            BlockoutGeometry.Box(hinge, "Frame_Edge", new Vector3(width - 0.04f * towardsMiddle, 0.2f, -0.02f), new Vector3(width, height - 0.06f, 0.02f), metal, false);
            BlockoutGeometry.Box(hinge, "Handle", new Vector3(width - 0.1f * towardsMiddle, 1f, 0.02f), new Vector3(width - 0.07f * towardsMiddle, 1.3f, 0.05f), metal, false);
            foreach (Transform part in hinge.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;
            return hinge;
        }

        /// <summary>
        /// A gun standing upright in the rack (muzzle up, side towards the room) with its middle at <paramref name="centre"/>
        /// (eye level), resting on a peg, with its name plate on the back panel below it.
        /// </summary>
        private static void RackGun(Transform parent, WeaponRack rack, WeaponData weapon, Vector3 centre, Material plateMaterial, Material metal)
        {
            if (weapon == null || weapon.ViewPrefab == null)
                return;
            var holder = new GameObject($"Gun_{weapon.name}");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = centre;
            var gun = (GameObject)PrefabUtility.InstantiatePrefab(weapon.ViewPrefab, holder.transform);
            gun.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
            Bounds local = LocalBounds(holder.transform, gun);
            gun.transform.localPosition = -local.center;
            local = LocalBounds(holder.transform, gun);

            // Peg under the gun's foot.
            BlockoutGeometry.Box(parent, $"Peg_{weapon.name}", new Vector3(centre.x - 0.05f, centre.y + local.min.y - 0.04f, 0.15f),
                new Vector3(centre.x + 0.05f, centre.y + local.min.y, centre.z + 0.06f), metal, false);

            var box = holder.AddComponent<BoxCollider>();
            box.center = local.center;
            box.size = local.size + new Vector3(0.06f, 0.04f, 0.06f);
            var choice = holder.AddComponent<RackWeapon>();
            var settings = new SerializedObject(choice);
            settings.FindProperty("weapon").objectReferenceValue = weapon;
            settings.FindProperty("rack").objectReferenceValue = rack;
            settings.ApplyModifiedPropertiesWithoutUndo();
            foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;

            // Name plate on the back panel, below the gun.
            Transform plate = BlockoutGeometry.Group(parent, $"Plate_{weapon.name}");
            plate.localPosition = new Vector3(centre.x, centre.y + local.min.y - 0.14f, 0.15f);
            BlockoutGeometry.Box(plate, "Plate", new Vector3(-0.3f, -0.05f, 0f), new Vector3(0.3f, 0.05f, 0.006f), plateMaterial, false);
            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(plate, false);
            textObject.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.008f), Quaternion.Euler(0f, 180f, 0f));
            var label = textObject.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(0.56f, 0.08f);
            label.text = weapon.DisplayName.ToUpperInvariant();
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.1f;
            label.fontSizeMax = 1f;
            label.color = new Color(0.05f, 0.05f, 0.05f);
        }

        private static Bounds LocalBounds(Transform space, GameObject target)
        {
            bool any = false;
            var bounds = new Bounds();
            foreach (MeshFilter filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                Matrix4x4 toSpace = space.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 point = toSpace.MultiplyPoint3x4(vertex);
                    if (!any)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        any = true;
                    }
                    bounds.Encapsulate(point);
                }
            }
            return bounds;
        }

        private static Material KitMaterial(string materialName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{ArchitectureKitBuilder.MaterialFolder}/{materialName}.mat");
        }

        // ---------------------------------------------------------------- Player, effects and HUD

        private static void SetUpPlayer(WeaponData pistol)
        {
            (Material flash, Material spark, Material dust, Material hole, Material shell) = EffectMaterials();
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Camera view = root.GetComponentInChildren<Camera>(true);
                view.nearClipPlane = 0.02f;

                Transform holderTransform = view.transform.Find("WeaponHolder");
                if (holderTransform == null)
                {
                    holderTransform = new GameObject("WeaponHolder").transform;
                    holderTransform.SetParent(view.transform, false);
                }
                // Explicit checks: in the Editor a missing component is a "fake null" that ?? does not catch.
                if (!holderTransform.TryGetComponent(out WeaponViewPose holder))
                    holder = holderTransform.gameObject.AddComponent<WeaponViewPose>();
                if (!root.TryGetComponent(out WeaponEffects effects))
                    effects = root.AddComponent<WeaponEffects>();
                var effectSettings = new SerializedObject(effects);
                effectSettings.FindProperty("flashMaterial").objectReferenceValue = flash;
                effectSettings.FindProperty("sparkMaterial").objectReferenceValue = spark;
                effectSettings.FindProperty("dustMaterial").objectReferenceValue = dust;
                effectSettings.FindProperty("holeMaterial").objectReferenceValue = hole;
                effectSettings.FindProperty("shellMaterial").objectReferenceValue = shell;
                effectSettings.ApplyModifiedPropertiesWithoutUndo();

                if (!root.TryGetComponent(out PlayerWeapons weapons))
                    weapons = root.AddComponent<PlayerWeapons>();
                var settings = new SerializedObject(weapons);
                settings.FindProperty("pistol").objectReferenceValue = pistol;
                settings.FindProperty("view").objectReferenceValue = view;
                settings.FindProperty("holder").objectReferenceValue = holder;
                settings.FindProperty("effects").objectReferenceValue = effects;
                settings.FindProperty("arms").objectReferenceValue = SetUpArms(view.transform, holder.transform);
                settings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// The first-person arms (Art/Models/Arms/FPSArms.fbx with its texture set) under the camera, with ViewArms
        /// and Config/ViewArms.asset (kept once made). Rebuilt every run; skipped when the model is missing.
        /// </summary>
        private static ViewArms SetUpArms(Transform view, Transform holder)
        {
            Transform old = view.Find("ViewArms");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var importer = AssetImporter.GetAtPath(ArmsModelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[WeaponSetup] No arms model at {ArmsModelPath}; the weapons are shown without arms.");
                return null;
            }
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArmsModelPath);
            Material skin = TexturedMaterialAt(ArmsModelPath.Substring(0, ArmsModelPath.Length - 4), "FPSArms");

            var config = AssetDatabase.LoadAssetAtPath<ViewArmsConfig>(ArmsConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<ViewArmsConfig>();
                AssetDatabase.CreateAsset(config, ArmsConfigPath);
            }

            var arms = (GameObject)PrefabUtility.InstantiatePrefab(model, view);
            arms.name = "ViewArms";
            foreach (Renderer part in arms.GetComponentsInChildren<Renderer>(true))
            {
                if (skin != null)
                    part.sharedMaterials = Enumerable.Repeat(skin, part.sharedMaterials.Length).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = false;
                part.renderingLayerMask = uint.MaxValue;
                if (part is SkinnedMeshRenderer skinned)
                    skinned.updateWhenOffscreen = true;
            }
            var component = arms.AddComponent<ViewArms>();
            var serialized = new SerializedObject(component);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("holder").objectReferenceValue = holder;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        /// <summary>Generated textures and materials for the muzzle flash, impact sparks and dust, bullet holes and shells.</summary>
        private static (Material, Material, Material, Material, Material) EffectMaterials()
        {
            Texture2D soft = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/VFX/SoftParticle.png");
            Texture2D flashTexture = SaveTexture("Assets/_Project/Art/VFX/Muzzle_Flash.png", 128, (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                float r = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x);
                float star = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 3f)), 8f) * Mathf.Clamp01(1f - r) * 0.8f;
                float core = Mathf.Clamp01(1f - r * 1.8f);
                float a = Mathf.Clamp01(core + star);
                return new Color(1f, 1f, 1f, a * a);
            });
            Texture2D holeTexture = SaveTexture("Assets/_Project/Art/VFX/Bullet_Hole.png", 64, (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                float r = p.magnitude;
                float ragged = r + 0.08f * Mathf.Sin(Mathf.Atan2(p.y, p.x) * 7f);
                float hole = Mathf.Clamp01((0.35f - ragged) / 0.08f);
                float scorch = Mathf.Clamp01((0.95f - ragged) / 0.6f) * 0.55f;
                float a = Mathf.Max(hole, scorch);
                float shade = Mathf.Lerp(0.18f, 0.02f, hole);
                return new Color(shade, shade, shade, a);
            });
            Material flash = EscapeSetupMenu.GetOrCreateParticleMaterial("Muzzle_Flash", flashTexture, new Color(2.6f, 1.6f, 0.7f, 1f), true);
            Material spark = EscapeSetupMenu.GetOrCreateParticleMaterial("Impact_Spark", soft, new Color(2.2f, 1.5f, 0.7f, 1f), true);
            Material dust = EscapeSetupMenu.GetOrCreateParticleMaterial("Impact_Dust", soft, new Color(0.6f, 0.58f, 0.55f, 0.5f), false);
            Material hole = EscapeSetupMenu.GetOrCreateParticleMaterial("Bullet_Hole", holeTexture, Color.white, false);
            Material shell = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Brass", new Color(0.78f, 0.6f, 0.25f), 0.9f, 0.6f);
            return (flash, spark, dust, hole, shell);
        }

        private static Texture2D SaveTexture(string path, int size, System.Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size));
            texture.Apply();
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void AddToDisableList(GameStateController gameState, Behaviour component)
        {
            var serialized = new SerializedObject(gameState);
            SerializedProperty list = serialized.FindProperty("disableOnFailure");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == component)
                    return;
            }
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = component;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Ammunition (bottom right) and the crosshair. Rebuilt every run.</summary>
        internal static void BuildHud(Transform ui, PlayerWeapons weapons)
        {
            Transform old = ui.Find(HudName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var canvasObject = new GameObject(HudName, typeof(RectTransform));
            canvasObject.transform.SetParent(ui, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            TextMeshProUGUI ammo = Corner(canvasObject.transform, "Ammo", 56f, new Vector2(-70f, 60f), FontStyles.Bold);
            TextMeshProUGUI weaponName = Corner(canvasObject.transform, "Weapon_Name", 22f, new Vector2(-70f, 130f), FontStyles.Normal);
            weaponName.characterSpacing = 8f;
            weaponName.color = new Color(0.75f, 0.75f, 0.72f);

            var crosshair = new GameObject("Crosshair", typeof(RectTransform)).GetComponent<RectTransform>();
            crosshair.SetParent(canvasObject.transform, false);
            var arms = new RectTransform[4];
            Vector2[] sizes = { new Vector2(3f, 16f), new Vector2(3f, 16f), new Vector2(16f, 3f), new Vector2(16f, 3f) };
            for (int i = 0; i < 4; i++)
                arms[i] = Mark(crosshair, $"Arm_{i}", sizes[i]);
            RectTransform dot = Mark(crosshair, "Dot", new Vector2(4f, 4f));
            var cross = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                cross[i] = Mark(crosshair, $"X_{i}", new Vector2(3f, 14f));
                cross[i].localRotation = Quaternion.Euler(0f, 0f, 45f + 90f * i);
            }

            var hud = canvasObject.AddComponent<WeaponHud>();
            var settings = new SerializedObject(hud);
            settings.FindProperty("weapons").objectReferenceValue = weapons;
            settings.FindProperty("group").objectReferenceValue = group;
            settings.FindProperty("weaponName").objectReferenceValue = weaponName;
            settings.FindProperty("ammo").objectReferenceValue = ammo;
            SerializedProperty armList = settings.FindProperty("arms");
            armList.arraySize = 4;
            for (int i = 0; i < 4; i++)
                armList.GetArrayElementAtIndex(i).objectReferenceValue = arms[i];
            settings.FindProperty("dot").objectReferenceValue = dot;
            SerializedProperty crossList = settings.FindProperty("aimCross");
            crossList.arraySize = 4;
            for (int i = 0; i < 4; i++)
                crossList.GetArrayElementAtIndex(i).objectReferenceValue = cross[i];
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI Corner(Transform parent, string objectName, float size, Vector2 position, FontStyles style)
        {
            var labelObject = new GameObject(objectName, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(500f, size * 1.4f);
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.color = new Color(0.92f, 0.92f, 0.88f);
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Mark(RectTransform parent, string markName, Vector2 size)
        {
            var mark = new GameObject(markName, typeof(RectTransform), typeof(Image));
            var rect = mark.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            var image = mark.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.85f);
            image.raycastTarget = false;
            return rect;
        }

        // ---------------------------------------------------------------- Sandbox

        [MenuItem("BreakOut08/Phase 14/Build Weapons Sandbox")]
        private static void BuildSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var rackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RackPrefabPath);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var audio = AssetDatabase.LoadAssetAtPath<AudioConfig>("Assets/_Project/Config/AudioConfig.asset");
            if (rackPrefab == null || playerPrefab == null)
            {
                Debug.LogError("[WeaponSetup] Run Phase 14 > Set Up Weapons first.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);

            Material floor = KitMaterial(ArchitectureKitBuilder.FloorMaterial);
            Material wall = KitMaterial(ArchitectureKitBuilder.ExteriorMaterial);
            Material red = KitMaterial(ArchitectureKitBuilder.RedPaintMaterial);
            Material paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Furniture/Prop_Paper.mat") ?? wall;
            Material metal = KitMaterial(ArchitectureKitBuilder.MetalMaterial);
            Transform range = new GameObject("Range").transform;
            BlockoutGeometry.Box(range, "Floor", new Vector3(-12f, -0.2f, -6f), new Vector3(12f, 0f, 64f), floor);
            BlockoutGeometry.Box(range, "Wall_Back", new Vector3(-12f, 0f, 64f), new Vector3(12f, 6f, 64.5f), wall);
            BlockoutGeometry.Box(range, "Wall_Left", new Vector3(-12.5f, 0f, -6f), new Vector3(-12f, 6f, 64f), wall);
            BlockoutGeometry.Box(range, "Wall_Right", new Vector3(12f, 0f, -6f), new Vector3(12.5f, 6f, 64f), wall);
            BlockoutGeometry.Box(range, "Wall_Front", new Vector3(-12f, 0f, -6.5f), new Vector3(12f, 6f, -6f), wall);
            BlockoutGeometry.Box(range, "Steel_Plate", new Vector3(5f, 0f, 20f), new Vector3(7f, 2f, 20.2f), metal);

            float[] distances = { 5f, 10f, 20f, 35f, 55f };
            for (int i = 0; i < distances.Length; i++)
            {
                var hinge = new GameObject($"Target_{distances[i]:0}m");
                hinge.transform.SetParent(range, false);
                hinge.transform.localPosition = new Vector3((i % 2 == 0 ? -1f : 1f) * (1.5f + i * 0.6f), 0f, distances[i]);
                BlockoutGeometry.Box(hinge.transform, "Post", new Vector3(-0.04f, 0f, -0.02f), new Vector3(0.04f, 0.5f, 0.02f), metal);
                BlockoutGeometry.Box(hinge.transform, "Board", new Vector3(-0.3f, 0.5f, -0.02f), new Vector3(0.3f, 1.7f, 0.02f), paper);
                BlockoutGeometry.Box(hinge.transform, "Bullseye", new Vector3(-0.1f, 1.25f, -0.03f), new Vector3(0.1f, 1.45f, -0.02f), red, false);
                foreach (Transform part in hinge.GetComponentsInChildren<Transform>(true))
                    part.gameObject.isStatic = false;
                hinge.AddComponent<ShootingTarget>();
            }

            var rack = (GameObject)PrefabUtility.InstantiatePrefab(rackPrefab);
            rack.transform.SetPositionAndRotation(new Vector3(-12f, 0f, 2f), Quaternion.Euler(0f, 90f, 0f));
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0f, 0.05f, 0f);

            if (audio != null)
            {
                var system = new GameObject(nameof(SoundSystem)).AddComponent<SoundSystem>();
                var settings = new SerializedObject(system);
                settings.FindProperty("config").objectReferenceValue = audio;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform ui = new GameObject("UI").transform;
            InteractionSetupMenu.BuildHud(ui, player.GetComponent<PlayerInteractor>());
            BuildHud(ui, player.GetComponent<PlayerWeapons>());

            EditorSceneManager.SaveScene(scene, SandboxPath);
            Debug.Log($"[WeaponSetup] Built {SandboxPath}: the rack on the left wall, targets at 5-55 m, a steel plate.");
        }
    }
}
