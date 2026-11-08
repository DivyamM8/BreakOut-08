using System.Collections.Generic;
using System.IO;
using BreakOut08.Core;
using BreakOut08.Environment;
using BreakOut08.Timer;
using BreakOut08.UI;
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
    /// Phase 9 one-click setup (BreakOut08 > Phase 9 > Set Up Escape), run with Main open after Phase 7's setup:
    /// builds the Helicopter and Fireball prefabs (rebuilt every run; their materials are kept once created) and the
    /// EscapeCanvas under Level/UI with its EscapeSequence. Then run Build Building to put the helicopter on the helipad.
    /// The helicopter is a placeholder built from boxes; an Asset Store model can replace it later.
    /// </summary>
    public static class EscapeSetupMenu
    {
        public const string HelicopterPrefabPath = "Assets/_Project/Prefabs/Props/Helicopter.prefab";
        private const string FireballPrefabPath = "Assets/_Project/Prefabs/Props/Fireball.prefab";
        private const string FirePrefabPath = "Assets/_Project/Prefabs/Props/Fire.prefab";
        private const string SmokePrefabPath = "Assets/_Project/Prefabs/Props/Smoke.prefab";
        private const string ParticleTexturePath = "Assets/_Project/Art/VFX/SoftParticle.png";
        private const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";
        private const string MaterialFolder = "Assets/_Project/Materials/Props";
        private const string CanvasName = "EscapeCanvas";

        [MenuItem("BreakOut08/Phase 9/Set Up Escape")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[EscapeSetup] Open and save Main first.");
                return;
            }
            var gameState = GameOverSetupMenu.FindInScene<GameStateController>(scene);
            var timer = GameOverSetupMenu.FindInScene<CountdownTimer>(scene);
            if (gameState == null || timer == null || Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[EscapeSetup] Main needs the CountdownTimer and GameStateController, and TextMeshPro's essential resources. " +
                               "Run Phase 6 > Set Up Countdown and Phase 7 > Set Up Game Over and Debug first.");
                return;
            }

            BlockoutGeometry.EnsureFolder("Assets/_Project/Prefabs/Props");
            BuildHelicopterPrefab();
            Fireball fireball = BuildFireballPrefab();
            Texture2D particleTexture = GetOrCreateParticleTexture();
            GameObject fire = BuildFirePrefab(particleTexture);
            GameObject smoke = BuildSmokePrefab(particleTexture);

            Transform level = BuildingBuilder.GetOrCreateRoot(scene, "Level");
            Transform ui = GameOverSetupMenu.GetOrCreateChild(level, "UI");
            BuildCanvas(ui, gameState, timer, fireball, fire, smoke, BuildingBounds());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[EscapeSetup] Done. Now run BreakOut08 > Build Building to place the helicopter on the helipad.");
        }

        /// <summary>The building's volume, from the floor grid size and the number of floors.</summary>
        private static Bounds BuildingBounds()
        {
            BuildingConfig config = ArchitectureKitBuilder.GetOrCreateConfig();
            var errors = new List<string>();
            FloorGrid grid = config.Floors.Count > 0 && config.Floors[0] != null && config.Floors[0].LayoutText != null
                ? FloorLayoutParser.Parse(config.Floors[0].LayoutText.text, config.Floors[0].LayoutText.name, errors)
                : null;
            float width = (grid != null ? grid.Width : 28) * config.CellSize;
            float depth = (grid != null ? grid.Depth : 20) * config.CellSize;
            float height = Mathf.Max(1, config.Floors.Count) * config.FloorHeight;
            Vector3 size = new Vector3(width, height, depth);
            return new Bounds(config.BuildingOrigin + size * 0.5f, size);
        }

        private static void BuildHelicopterPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(HelicopterModelFolder + "/Helicopter_Body.obj") != null)
            {
                BuildModelHelicopterPrefab();
                return;
            }

            Material body = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Helicopter_Body", new Color(0.17f, 0.19f, 0.15f), 0.4f, 0.35f);
            Material metal = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Helicopter_Metal", new Color(0.08f, 0.08f, 0.09f), 0.8f, 0.4f);
            Material glass = BlockoutGeometry.GetOrCreateTransparentMaterial(MaterialFolder, "Helicopter_Glass", new Color(0.4f, 0.55f, 0.6f, 0.35f), 0.9f);
            Material navigation = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Helicopter_Light", new Color(0.4f, 0f, 0f), new Color(4f, 0.05f, 0.03f));

            var root = new GameObject("Helicopter");
            try
            {
                Transform t = root.transform;
                BlockoutGeometry.Box(t, "Body", new Vector3(-1.1f, 0.6f, -1.5f), new Vector3(1.1f, 2.4f, 2.5f), body);
                BlockoutGeometry.Box(t, "Nose", new Vector3(-0.9f, 0.6f, 2.5f), new Vector3(0.9f, 1.3f, 3.4f), body);
                BlockoutGeometry.Box(t, "Cockpit", new Vector3(-1f, 1.3f, 2.5f), new Vector3(1f, 2.3f, 3.4f), glass);
                BlockoutGeometry.Box(t, "TailBoom", new Vector3(-0.25f, 1.5f, -6.5f), new Vector3(0.25f, 2f, -1.5f), body);
                BlockoutGeometry.Box(t, "TailFin", new Vector3(-0.06f, 1.5f, -6.8f), new Vector3(0.06f, 3f, -6f), body);
                BlockoutGeometry.Box(t, "NavLight", new Vector3(-0.1f, 3f, -6.5f), new Vector3(0.1f, 3.15f, -6.3f), navigation, false);
                BlockoutGeometry.Box(t, "Skid_Left", new Vector3(-1.25f, 0f, -1.6f), new Vector3(-1.05f, 0.12f, 2.6f), metal);
                BlockoutGeometry.Box(t, "Skid_Right", new Vector3(1.05f, 0f, -1.6f), new Vector3(1.25f, 0.12f, 2.6f), metal);
                foreach (float x in new[] { -1.15f, 1.15f })
                {
                    foreach (float z in new[] { -0.8f, 1.6f })
                        BlockoutGeometry.Box(t, "Strut", new Vector3(x - 0.05f, 0.12f, z - 0.05f), new Vector3(x + 0.05f, 0.6f, z + 0.05f), metal, false);
                }
                BlockoutGeometry.Box(t, "Mast", new Vector3(-0.12f, 2.4f, 0.3f), new Vector3(0.12f, 2.75f, 0.7f), metal, false);

                Transform mainRotor = BlockoutGeometry.Group(t, "MainRotor");
                mainRotor.localPosition = new Vector3(0f, 2.8f, 0.5f);
                BlockoutGeometry.Box(mainRotor, "Blade_A", new Vector3(-5.2f, -0.03f, -0.15f), new Vector3(5.2f, 0.03f, 0.15f), metal, false);
                BlockoutGeometry.Box(mainRotor, "Blade_B", new Vector3(-0.15f, -0.03f, -5.2f), new Vector3(0.15f, 0.03f, 5.2f), metal, false);
                Spinner mainSpinner = AddSpinner(mainRotor, Vector3.up, 1200f);

                Transform tailRotor = BlockoutGeometry.Group(t, "TailRotor");
                tailRotor.localPosition = new Vector3(0.32f, 2.2f, -6.4f);
                BlockoutGeometry.Box(tailRotor, "Blade_A", new Vector3(-0.03f, -0.9f, -0.1f), new Vector3(0.03f, 0.9f, 0.1f), metal, false);
                BlockoutGeometry.Box(tailRotor, "Blade_B", new Vector3(-0.03f, -0.1f, -0.9f), new Vector3(0.03f, 0.1f, 0.9f), metal, false);
                Spinner tailSpinner = AddSpinner(tailRotor, Vector3.right, 2400f);

                // The whole helicopter moves during the escape, so nothing in it is static.
                foreach (Transform child in t)
                    child.gameObject.isStatic = false;

                var helicopter = root.AddComponent<Helicopter>();
                var serialized = new SerializedObject(helicopter);
                SerializedProperty rotors = serialized.FindProperty("rotors");
                rotors.arraySize = 2;
                rotors.GetArrayElementAtIndex(0).objectReferenceValue = mainSpinner;
                rotors.GetArrayElementAtIndex(1).objectReferenceValue = tailSpinner;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true))
                    part.gameObject.isStatic = false;

                PrefabUtility.SaveAsPrefabAsset(root, HelicopterPrefabPath);
                Debug.Log($"[EscapeSetup] Built {HelicopterPrefabPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------- Helicopter from the downloaded model

        private const string HelicopterModelFolder = "Assets/_Project/Art/Models/Helicopter";
        /// <summary>Size factor on the prepared model (prepared in metres from centimetres; 1.5 gives a ~10 m helicopter).</summary>
        private const float HelicopterModelSize = 1.5f;
        // Rotor hubs in the prepared model's space (metres, before the size factor); see Art/Models/Helicopter/CREDITS.md.
        private static readonly Vector3 MainRotorPivot = new Vector3(0f, 2.333f, 0f);
        // The tail rotor's sideways offset is part of its mesh; it turns about its local X axis through this point.
        private static readonly Vector3 TailRotorPivot = new Vector3(0f, 2.047f, -4.204f);

        /// <summary>
        /// The helicopter built from the prepared model files: body, main rotor and tail rotor (each rotor's pivot at its
        /// hub, so the Spinners turn it in place), one textured material, and simple box colliders round the cabin and tail.
        /// Same conventions as the box helicopter: skids at y = 0, nose along +Z.
        /// </summary>
        private static void BuildModelHelicopterPrefab()
        {
            Material material = GetOrCreateHelicopterModelMaterial();
            var root = new GameObject("Helicopter");
            try
            {
                Transform t = root.transform;
                Transform model = BlockoutGeometry.Group(t, "Model");
                model.localScale = Vector3.one * HelicopterModelSize;

                ModelPart(model, "Body", "Helicopter_Body.obj", material);

                Transform mainRotor = BlockoutGeometry.Group(model, "MainRotor");
                mainRotor.localPosition = MainRotorPivot;
                ModelPart(mainRotor, "Rotor", "Helicopter_MainRotor.obj", material);
                Spinner mainSpinner = AddSpinner(mainRotor, Vector3.up, 1200f);

                Transform tailRotor = BlockoutGeometry.Group(model, "TailRotor");
                tailRotor.localPosition = TailRotorPivot;
                ModelPart(tailRotor, "Rotor", "Helicopter_TailRotor.obj", material);
                Spinner tailSpinner = AddSpinner(tailRotor, Vector3.right, 2400f);

                // Colliders so the player cannot walk through it: the cabin with its skids, and the tail boom and fin.
                Bounds body = LoadModelMesh("Helicopter_Body.obj").bounds;
                const float tailStart = -1f;
                AddBoxCollider(model, "Collider_Cabin", new Vector3(body.min.x, 0f, tailStart), new Vector3(body.max.x, body.max.y, body.max.z));
                AddBoxCollider(model, "Collider_Tail", new Vector3(-0.25f, 0.6f, body.min.z), new Vector3(0.25f, body.max.y, tailStart));

                // The whole helicopter moves during the escape, so nothing in it is static.
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    child.gameObject.isStatic = false;

                var helicopter = root.AddComponent<Helicopter>();
                var serialized = new SerializedObject(helicopter);
                SerializedProperty rotors = serialized.FindProperty("rotors");
                rotors.arraySize = 2;
                rotors.GetArrayElementAtIndex(0).objectReferenceValue = mainSpinner;
                rotors.GetArrayElementAtIndex(1).objectReferenceValue = tailSpinner;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, HelicopterPrefabPath);
                Debug.Log($"[EscapeSetup] Built {HelicopterPrefabPath} from the model in {HelicopterModelFolder}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ModelPart(Transform parent, string partName, string file, Material material)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = LoadModelMesh(file);
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void AddBoxCollider(Transform parent, string colliderName, Vector3 min, Vector3 max)
        {
            var box = new GameObject(colliderName);
            box.transform.SetParent(parent, false);
            var collider = box.AddComponent<BoxCollider>();
            collider.center = (min + max) * 0.5f;
            collider.size = max - min;
        }

        /// <summary>The mesh of a prepared model file; sets its import settings first (no generated materials, metres).</summary>
        private static Mesh LoadModelMesh(string file)
        {
            string path = $"{HelicopterModelFolder}/{file}";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || !Mathf.Approximately(importer.globalScale, 1f)
                || importer.importTangents != ModelImporterTangents.CalculateMikk)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.globalScale = 1f;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.SaveAndReimport();
            }
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Mesh mesh)
                    return mesh;
            }
            throw new System.InvalidOperationException($"[EscapeSetup] No mesh found in {path}.");
        }

        /// <summary>URP Lit material with the model's albedo, normal, metallic/smoothness, occlusion and emission maps. Kept once created.</summary>
        private static Material GetOrCreateHelicopterModelMaterial()
        {
            string path = $"{MaterialFolder}/Helicopter_Model.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            Texture2D albedo = ModelTexture("Helicopter_Albedo.png", TextureImporterType.Default, true);
            Texture2D normal = ModelTexture("Helicopter_Normal.png", TextureImporterType.NormalMap, false);
            Texture2D metallic = ModelTexture("Helicopter_MetallicSmoothness.png", TextureImporterType.Default, false);
            Texture2D occlusion = ModelTexture("Helicopter_Occlusion.png", TextureImporterType.Default, false);
            Texture2D emission = ModelTexture("Helicopter_Emission.png", TextureImporterType.Default, true);

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_MainTex", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", metallic);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetTexture("_OcclusionMap", occlusion);
            material.SetFloat("_OcclusionStrength", 1f);
            material.EnableKeyword("_OCCLUSIONMAP");
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", Color.white);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D ModelTexture(string file, TextureImporterType type, bool sRGB)
        {
            string path = $"{HelicopterModelFolder}/{file}";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != type || importer.sRGBTexture != sRGB || importer.maxTextureSize != 2048)
            {
                importer.textureType = type;
                importer.sRGBTexture = sRGB;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Spinner AddSpinner(Transform target, Vector3 axis, float degreesPerSecond)
        {
            var spinner = target.gameObject.AddComponent<Spinner>();
            var serialized = new SerializedObject(spinner);
            serialized.FindProperty("axis").vector3Value = axis;
            serialized.FindProperty("degreesPerSecond").floatValue = degreesPerSecond;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return spinner;
        }

        private static Fireball BuildFireballPrefab()
        {
            Material fire = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Fireball", new Color(1f, 0.45f, 0.1f), new Color(8f, 2.6f, 0.4f));
            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                root.name = "Fireball";
                Object.DestroyImmediate(root.GetComponent<Collider>());
                var sphere = root.GetComponent<MeshRenderer>();
                sphere.sharedMaterial = fire;
                sphere.shadowCastingMode = ShadowCastingMode.Off;

                var lightObject = new GameObject("Flash");
                lightObject.transform.SetParent(root.transform, false);
                var flash = lightObject.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.color = new Color(1f, 0.55f, 0.2f);
                flash.range = 45f;
                flash.intensity = 0f;
                flash.shadows = LightShadows.None;

                var fireball = root.AddComponent<Fireball>();
                var serialized = new SerializedObject(fireball);
                serialized.FindProperty("flash").objectReferenceValue = flash;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FireballPrefabPath);
                Debug.Log($"[EscapeSetup] Built {FireballPrefabPath}");
                return prefab.GetComponent<Fireball>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------- Fire and smoke

        /// <summary>A white, soft-edged round sprite for the particles (alpha falls off towards the edge).</summary>
        private static Texture2D GetOrCreateParticleTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexturePath);
            if (existing != null)
                return existing;

            BlockoutGeometry.EnsureFolder("Assets/_Project/Art/VFX");
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float falloff = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, falloff * falloff));
                }
            }
            texture.Apply();
            File.WriteAllBytes(ParticleTexturePath, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(ParticleTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ParticleTexturePath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexturePath);
        }

        /// <summary>A URP Particles/Unlit material, additive (glowing fire) or alpha-blended (smoke). Kept once created.</summary>
        internal static Material GetOrCreateParticleMaterial(string materialName, Texture2D texture, Color color, bool additive)
        {
            string path = $"{MaterialFolder}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find(ParticleShaderName));
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            // Same settings the URP material Inspector applies for Surface Type = Transparent, Blending Mode = Additive / Alpha.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject BuildFirePrefab(Texture2D texture)
        {
            Material material = GetOrCreateParticleMaterial("Fire", texture, new Color(2.5f, 1.2f, 0.5f, 1f), true);
            var root = new GameObject("Fire");
            try
            {
                ParticleSystem particles = AddParticles(root, material, 200);
                ParticleSystem.MainModule main = particles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
                main.startSize = new ParticleSystem.MinMaxCurve(2f, 4.5f);
                main.gravityModifier = -0.3f;
                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = 30f;
                ParticleSystem.ShapeModule shape = particles.shape;
                shape.angle = 18f;
                shape.radius = 1.8f;
                SetColorOverLifetime(particles,
                    new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.3f),
                            new GradientColorKey(new Color(0.6f, 0.15f, 0.05f), 0.7f), new GradientColorKey(new Color(0.2f, 0.05f, 0.02f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
                SetSizeOverLifetime(particles, 1f, 0.3f);

                var lightObject = new GameObject("Light");
                lightObject.transform.SetParent(root.transform, false);
                lightObject.transform.localPosition = Vector3.up * 2f;
                var fireLight = lightObject.AddComponent<Light>();
                fireLight.type = LightType.Point;
                fireLight.color = new Color(1f, 0.5f, 0.15f);
                fireLight.range = 16f;
                fireLight.shadows = LightShadows.None;
                lightObject.AddComponent<Flicker>();

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FirePrefabPath);
                Debug.Log($"[EscapeSetup] Built {FirePrefabPath}");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSmokePrefab(Texture2D texture)
        {
            Material material = GetOrCreateParticleMaterial("Smoke", texture, new Color(0.16f, 0.15f, 0.14f, 1f), false);
            var root = new GameObject("Smoke");
            try
            {
                ParticleSystem particles = AddParticles(root, material, 200);
                ParticleSystem.MainModule main = particles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
                main.startSize = new ParticleSystem.MinMaxCurve(5f, 10f);
                main.gravityModifier = -0.05f;
                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = 7f;
                ParticleSystem.ShapeModule shape = particles.shape;
                shape.angle = 20f;
                shape.radius = 2.5f;
                SetColorOverLifetime(particles,
                    new[] { new GradientColorKey(new Color(0.35f, 0.3f, 0.28f), 0f), new GradientColorKey(Color.white, 0.3f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.15f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
                SetSizeOverLifetime(particles, 0.5f, 2.5f);
                ParticleSystem.RotationOverLifetimeModule rotation = particles.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SmokePrefabPath);
                Debug.Log($"[EscapeSetup] Built {SmokePrefabPath}");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A looping, upward-emitting particle system in world space with random start rotation.</summary>
        private static ParticleSystem AddParticles(GameObject root, Material material, int maxParticles)
        {
            var particles = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.duration = 5f;
            main.maxParticles = maxParticles;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Color.white;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var particleRenderer = root.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = material;
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            return particles;
        }

        private static void SetColorOverLifetime(ParticleSystem particles, GradientColorKey[] colours, GradientAlphaKey[] alphas)
        {
            var gradient = new Gradient();
            gradient.SetKeys(colours, alphas);
            ParticleSystem.ColorOverLifetimeModule module = particles.colorOverLifetime;
            module.enabled = true;
            module.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetSizeOverLifetime(ParticleSystem particles, float start, float end)
        {
            ParticleSystem.SizeOverLifetimeModule module = particles.sizeOverLifetime;
            module.enabled = true;
            module.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, start, 1f, end));
        }

        private static void BuildCanvas(Transform ui, GameStateController gameState, CountdownTimer timer, Fireball fireball, GameObject fire, GameObject smoke, Bounds bounds)
        {
            Transform old = ui.Find(CanvasName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var canvasObject = new GameObject(CanvasName, typeof(RectTransform));
            canvasObject.transform.SetParent(ui, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            // Light enough that the burning prison stays visible behind the text.
            CanvasGroup tint = GameOverSetupMenu.FullScreenImage(canvasObject.transform, "Tint", new Color(0.02f, 0.03f, 0.06f, 0.5f));
            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(canvasObject.transform, false);
            GameOverSetupMenu.Stretch(contentObject.GetComponent<RectTransform>());
            var content = contentObject.AddComponent<CanvasGroup>();
            GameOverSetupMenu.Label(contentObject.transform, "Title", "ESCAPED", 110f, new Color(1f, 0.86f, 0.55f), FontStyles.Bold, new Vector2(0f, 150f), new Vector2(1600f, 150f));
            TextMeshProUGUI timeLeft = GameOverSetupMenu.Label(contentObject.transform, "TimeLeft", "with 00:00 left on the clock", 44f, new Color(0.88f, 0.86f, 0.82f), FontStyles.Normal, new Vector2(0f, 40f), new Vector2(1600f, 70f));
            var buttonColour = new Color(0.12f, 0.15f, 0.2f, 0.9f);
            Button restart = GameOverSetupMenu.MenuButton(contentObject.transform, "RestartButton", "PLAY AGAIN", new Vector2(0f, -110f), buttonColour);
            Button quit = GameOverSetupMenu.MenuButton(contentObject.transform, "QuitButton", "QUIT", new Vector2(0f, -220f), buttonColour);
            CanvasGroup flash = GameOverSetupMenu.FullScreenImage(canvasObject.transform, "Flash", Color.white);

            var sequence = canvasObject.AddComponent<EscapeSequence>();
            var serialized = new SerializedObject(sequence);
            serialized.FindProperty("gameState").objectReferenceValue = gameState;
            serialized.FindProperty("timer").objectReferenceValue = timer;
            serialized.FindProperty("flash").objectReferenceValue = flash;
            serialized.FindProperty("tint").objectReferenceValue = tint;
            serialized.FindProperty("content").objectReferenceValue = content;
            serialized.FindProperty("timeLeftLabel").objectReferenceValue = timeLeft;
            serialized.FindProperty("restartButton").objectReferenceValue = restart;
            serialized.FindProperty("quitButton").objectReferenceValue = quit;
            serialized.FindProperty("fireballPrefab").objectReferenceValue = fireball;
            serialized.FindProperty("firePrefab").objectReferenceValue = fire;
            serialized.FindProperty("smokePrefab").objectReferenceValue = smoke;
            serialized.FindProperty("buildingBounds").boundsValue = bounds;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (CanvasGroup group in new[] { tint, content, flash })
            {
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
        }
    }
}
