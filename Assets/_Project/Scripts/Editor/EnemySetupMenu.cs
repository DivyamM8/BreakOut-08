using System.Collections.Generic;
using System.IO;
using System.Linq;
using BreakOut08.Enemies;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 17 one-click setup (BreakOut08 > Phase 17 > Set Up Guards), run with Main open:
    /// - navigation agent size for the guards (0.35 m radius, 1.8 m tall);
    /// - imports the security guard (Humanoid) and its Mixamo animations (Art/Animations/Guard), and builds
    ///   Animations/Guard.controller (relaxed and combat movement by speed, firing, crouch firing, hit, five deaths);
    /// - builds the guard guns (Prefabs/Enemies/Guns: their own models in Art/Models/Enemies/Weapons, turned barrel
    ///   forward, scaled, with muzzle, grip and handguard points, a flash and a gunshot);
    /// - builds Prefabs/Enemies/Security_Guard.prefab and Config/Enemies/Guard.asset (kept once made);
    /// - rebuilds the kit (doors are left out of the navigation mesh, guards open them) and the building (places the
    ///   guards), then bakes the navigation mesh of the building.
    /// BreakOut08 > Phase 17 > Bake Navigation re-bakes only the navigation mesh.
    /// Phase 18 (decision 89): the same setup builds every enemy type in <see cref="Types"/> (guard, riot officer, SWAT,
    /// soldier): its own model and textures, the shared animations and controller, its own guns and config.
    /// </summary>
    public static class EnemySetupMenu
    {
        public const string GuardPrefabPath = "Assets/_Project/Prefabs/Enemies/Security_Guard.prefab";
        public const string GuardConfigPath = "Assets/_Project/Config/Enemies/Guard.asset";
        private const string GuardModelPath = "Assets/_Project/Art/Models/Enemies/SecurityGuard/SecurityGuard.fbx";
        private const string GuardTextureFolder = "Assets/_Project/Art/Models/Enemies/SecurityGuard";
        private const string AnimationFolder = "Assets/_Project/Art/Animations/Guard";
        private const string ControllerPath = "Assets/_Project/Animations/Guard.controller";
        private const string GunModelFolder = "Assets/_Project/Art/Models/Enemies/Weapons";
        private const string GunPrefabFolder = "Assets/_Project/Prefabs/Enemies/Guns";
        private const string MaterialFolder = "Assets/_Project/Materials/Enemies";
        private const string NavMeshDataPath = "Assets/_Project/Scenes/Main_NavMesh.asset";
        private const string SoundFolder = "Assets/_Project/Audio/Weapons";
        private const float GuardHeight = 1.8f;
        private const string PickupFolder = "Assets/_Project/Prefabs/Props/Pickups";

        /// <summary>How a character's renderers get their materials.</summary>
        internal enum Look { SecurityGuard, RiotOfficer, Soldier, Swat }

        /// <summary>One enemy type: model, look, guns, prefab and config.</summary>
        internal sealed class EnemyType
        {
            public string Name;
            public string ModelPath;
            public Look Look;
            public string[] Guns;
            public string PrefabPath;
            public string ConfigPath;
        }

        /// <summary>
        /// Every enemy type, from the first floors to the last. Build Building fills each floor with the later (tougher)
        /// types first, then the earlier ones take the rooms that are left.
        /// </summary>
        internal static readonly EnemyType[] Types =
        {
            new EnemyType { Name = "Guard", ModelPath = GuardModelPath, Look = Look.SecurityGuard, Guns = new[] { "MP5", "Thompson", "AR18" },
                            PrefabPath = GuardPrefabPath, ConfigPath = GuardConfigPath },
            new EnemyType { Name = "RiotOfficer", ModelPath = "Assets/_Project/Art/Models/Enemies/RiotOfficer/RiotOfficer.fbx", Look = Look.RiotOfficer,
                            Guns = new[] { "HK_MP5", "Thompson" }, PrefabPath = "Assets/_Project/Prefabs/Enemies/Riot_Officer.prefab",
                            ConfigPath = "Assets/_Project/Config/Enemies/RiotOfficer.asset" },
            new EnemyType { Name = "Swat", ModelPath = "Assets/_Project/Art/Models/Enemies/Soldier/Soldier.fbx", Look = Look.Swat,
                            Guns = new[] { "M4A1", "HK_MP5" }, PrefabPath = "Assets/_Project/Prefabs/Enemies/Swat_Officer.prefab",
                            ConfigPath = "Assets/_Project/Config/Enemies/Swat.asset" },
            new EnemyType { Name = "Soldier", ModelPath = "Assets/_Project/Art/Models/Enemies/Soldier/Soldier.fbx", Look = Look.Soldier,
                            Guns = new[] { "M4A1", "AR18" }, PrefabPath = "Assets/_Project/Prefabs/Enemies/Military_Soldier.prefab",
                            ConfigPath = "Assets/_Project/Config/Enemies/Soldier.asset" },
        };

        private sealed class GunSpec
        {
            public string Name;
            public float Length;
            public string Shot;
        }

        private static readonly GunSpec[] Guns =
        {
            new GunSpec { Name = "MP5", Length = 0.68f, Shot = "SMG_Shot_1" },
            new GunSpec { Name = "HK_MP5", Length = 0.68f, Shot = "SMG_Shot_1" },
            new GunSpec { Name = "Thompson", Length = 0.85f, Shot = "SMG_Shot_1" },
            new GunSpec { Name = "AR18", Length = 0.97f, Shot = "AssaultRifle_Shot_1" },
            new GunSpec { Name = "M4A1", Length = 0.84f, Shot = "AssaultRifle_Shot_1" },
        };

        // Animation files (Art/Animations/Guard/{name}.fbx); RifleRun is optional (the walk, played faster, stands in).
        private static readonly string[] LoopingClips = { "RifleIdle", "RifleAimingIdle", "WalkWithRifle", "RifleRun", "WalkingBackwards", "FiringRifle", "CrouchRapidFire" };
        private static readonly string[] DeathClips = { "Death", "Dying", "CrouchDeath", "DeathCrouchingHeadshotFront", "WalkingToDying" };

        [MenuItem("BreakOut08/Phase 17/Set Up Guards")]
        [MenuItem("BreakOut08/Phase 18/Set Up Enemies")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[EnemySetup] Open and save Main first.");
                return;
            }
            SetAgentSize();
            Avatar avatar = ImportCharacter(GuardModelPath);
            if (avatar == null)
            {
                Debug.LogError($"[EnemySetup] The guard model at {GuardModelPath} has no Humanoid avatar; see the importer's Rig tab.");
                return;
            }
            Dictionary<string, AnimationClip> clips = ImportAnimations(avatar);
            AnimatorController controller = BuildController(clips);
            Dictionary<string, EnemyGun> guns = Guns.Select(BuildGun).Where(g => g != null).ToDictionary(g => g.name);
            Debug.Log($"[EnemySetup] {clips.Count} animations, {guns.Count} guns" + (clips.ContainsKey("RifleRun") ? "." : "; no RifleRun, the walk stands in for running."));

            foreach (EnemyType type in Types)
            {
                Avatar typeAvatar = type.ModelPath == GuardModelPath ? avatar : ImportCharacter(type.ModelPath);
                if (typeAvatar == null)
                {
                    Debug.LogError($"[EnemySetup] {type.Name}: the model at {type.ModelPath} is missing or has no valid Humanoid avatar " +
                                   "(select it, Rig tab, Configure...); this type is skipped.");
                    continue;
                }
                EnemyConfig config = GetOrCreateConfig(type);
                List<EnemyGun> carried = type.Guns.Where(guns.ContainsKey).Select(n => guns[n]).ToList();
                BuildPrefab(type, controller, typeAvatar, carried, config);
                Debug.Log($"[EnemySetup] {type.Name}: prefab {type.PrefabPath}, {carried.Count} gun(s), armour {config.BodyArmour:0.##}.");
            }
            AssetDatabase.SaveAssets();

            ArchitectureKitBuilder.BuildKit();
            BuildingBuilder.BuildBuilding();
            BakeNavigation();
        }

        // ------------------------------------------------------------------ Navigation

        /// <summary>The Humanoid agent type matches the guards: 0.35 m radius (doorways are 1.04 m clear), 1.8 m tall.</summary>
        private static void SetAgentSize()
        {
            Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset").FirstOrDefault();
            if (settings == null)
                return;
            var serialized = new SerializedObject(settings);
            SerializedProperty agent = serialized.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            agent.FindPropertyRelative("agentRadius").floatValue = 0.35f;
            agent.FindPropertyRelative("agentHeight").floatValue = 1.8f;
            agent.FindPropertyRelative("agentClimb").floatValue = 0.35f;
            agent.FindPropertyRelative("agentSlope").floatValue = 40f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("BreakOut08/Phase 17/Bake Navigation")]
        internal static void BakeNavigation()
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject building = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Building");
            if (building == null)
            {
                Debug.LogError("[EnemySetup] No Building in the scene; run Build Building first.");
                return;
            }
            if (!building.TryGetComponent(out NavMeshSurface surface))
                surface = building.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << 2);
            surface.RemoveData();
            surface.BuildNavMesh();
            if (surface.navMeshData != null)
            {
                AssetDatabase.DeleteAsset(NavMeshDataPath);
                AssetDatabase.CreateAsset(surface.navMeshData, NavMeshDataPath);
                surface.AddData();
            }
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            NavMeshTriangulation triangles = NavMesh.CalculateTriangulation();
            Debug.Log($"[EnemySetup] Baked the navigation mesh: {triangles.indices.Length / 3} triangles, saved to {NavMeshDataPath}.");
        }

        // ------------------------------------------------------------------ Guard model and animations

        /// <summary>Imports a character as Humanoid (its own avatar) and returns the avatar, or null if it is not valid.</summary>
        private static Avatar ImportCharacter(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                return null;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            // The guard's materials are matched by mesh name; the others by their material names.
            importer.materialImportMode = path == GuardModelPath ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            return avatar != null && avatar.isHuman && avatar.isValid ? avatar : null;
        }

        private static Dictionary<string, AnimationClip> ImportAnimations(Avatar avatar)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (string path in Directory.GetFiles(AnimationFolder, "*.fbx"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                string assetPath = path.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(assetPath) is ModelImporter importer))
                    continue;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatar;
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                ModelImporterClipAnimation[] takes = importer.defaultClipAnimations;
                bool loop = LoopingClips.Contains(name);
                foreach (ModelImporterClipAnimation take in takes)
                {
                    take.name = name;
                    take.loopTime = loop;
                    take.loopPose = loop;
                    // Facing and height stay in the pose (crouching and falling go down); forward travel goes to the root,
                    // which the guard ignores (its NavMeshAgent moves it), so walks play in place.
                    take.lockRootRotation = true;
                    take.keepOriginalOrientation = true;
                    take.lockRootHeightY = true;
                    take.keepOriginalPositionY = true;
                    take.lockRootPositionXZ = false;
                }
                importer.clipAnimations = takes;
                importer.SaveAndReimport();
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip != null)
                    clips[name] = clip;
            }
            return clips;
        }

        private static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
        {
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(ControllerPath).Replace('\\', '/'));
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Alert", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Firing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("DeathIndex", AnimatorControllerParameterType.Int);

            AnimationClip Clip(string name) => clips.TryGetValue(name, out AnimationClip clip) ? clip : null;
            AnimationClip walk = Clip("WalkWithRifle");
            AnimationClip run = Clip("RifleRun");

            AnimatorState relaxed = controller.CreateBlendTreeInController("Relaxed", out BlendTree relaxedTree, 0);
            relaxedTree.blendParameter = "Speed";
            relaxedTree.useAutomaticThresholds = false;
            AddChild(relaxedTree, Clip("RifleIdle"), 0f, 1f);
            AddChild(relaxedTree, walk, 1.3f, 1f);
            AddChild(relaxedTree, run ?? walk, 3.6f, run != null ? 1f : 2.4f);

            AnimatorState combat = controller.CreateBlendTreeInController("Combat", out BlendTree combatTree, 0);
            combatTree.blendParameter = "Speed";
            combatTree.useAutomaticThresholds = false;
            AddChild(combatTree, Clip("WalkingBackwards"), -1.1f, 1f);
            AddChild(combatTree, Clip("RifleAimingIdle") ?? Clip("RifleIdle"), 0f, 1f);
            AddChild(combatTree, walk, 1.3f, 1f);
            AddChild(combatTree, run ?? walk, 3.6f, run != null ? 1f : 2.4f);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.defaultState = relaxed;
            AnimatorState fire = machine.AddState("Fire");
            fire.motion = Clip("FiringRifle");
            AnimatorState crouchFire = machine.AddState("CrouchFire");
            crouchFire.motion = Clip("CrouchRapidFire") ?? Clip("FiringRifle");
            AnimatorState hit = machine.AddState("Hit");
            hit.motion = Clip("HitReaction");

            Transition(relaxed, combat, 0.2f, ("Alert", AnimatorConditionMode.If, 0f));
            Transition(combat, relaxed, 0.3f, ("Alert", AnimatorConditionMode.IfNot, 0f));
            Transition(combat, fire, 0.1f, ("Firing", AnimatorConditionMode.If, 0f), ("Crouch", AnimatorConditionMode.IfNot, 0f));
            Transition(combat, crouchFire, 0.2f, ("Firing", AnimatorConditionMode.If, 0f), ("Crouch", AnimatorConditionMode.If, 0f));
            Transition(fire, combat, 0.15f, ("Firing", AnimatorConditionMode.IfNot, 0f));
            Transition(crouchFire, combat, 0.25f, ("Firing", AnimatorConditionMode.IfNot, 0f));

            AnimatorStateTransition toHit = machine.AddAnyStateTransition(hit);
            toHit.duration = 0.1f;
            toHit.canTransitionToSelf = false;
            toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            toHit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            AnimatorStateTransition fromHit = hit.AddTransition(combat);
            fromHit.hasExitTime = true;
            fromHit.exitTime = 0.35f;
            fromHit.duration = 0.2f;

            for (int i = 0; i < DeathClips.Length; i++)
            {
                AnimatorState death = machine.AddState($"Death_{i}");
                death.motion = Clip(DeathClips[i]) ?? Clip("Death");
                AnimatorStateTransition toDeath = machine.AddAnyStateTransition(death);
                toDeath.duration = 0.2f;
                toDeath.canTransitionToSelf = false;
                toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
                toDeath.AddCondition(AnimatorConditionMode.Equals, i, "DeathIndex");
            }

            // IK on the base layer: the hands are pulled onto the gun (GuardRig).
            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddChild(BlendTree tree, AnimationClip clip, float threshold, float timeScale)
        {
            if (clip == null)
                return;
            tree.AddChild(clip, threshold);
            ChildMotion[] children = tree.children;
            children[children.Length - 1].timeScale = timeScale;
            tree.children = children;
        }

        private static void Transition(AnimatorState from, AnimatorState to, float duration, params (string parameter, AnimatorConditionMode mode, float value)[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = duration;
            foreach ((string parameter, AnimatorConditionMode mode, float value) in conditions)
                transition.AddCondition(mode, value, parameter);
        }

        // ------------------------------------------------------------------ Guns

        /// <summary>
        /// A guard gun prefab: the model inside a holder, turned so the barrel runs along +Z with the muzzle at the
        /// end with the smaller cross-section and the magazine and grip below, scaled to its real length, with the
        /// barrel line at the origin's height; plus Muzzle, Grip and Handguard points, a flash and its gunshot.
        /// </summary>
        private static EnemyGun BuildGun(GunSpec spec)
        {
            string modelPath = $"{GunModelFolder}/{spec.Name}/{spec.Name}.fbx";
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer))
            {
                Debug.LogWarning($"[EnemySetup] Missing gun model {modelPath}; skipped.");
                return null;
            }
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.isReadable = true;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            Material textured = WeaponSetupMenu.TexturedMaterialAt($"{GunModelFolder}/{spec.Name}/{spec.Name}", $"Gun_{spec.Name}", MaterialFolder);

            BlockoutGeometry.EnsureFolder(GunPrefabFolder);
            var root = new GameObject(spec.Name);
            try
            {
                var holder = new GameObject("Model").transform;
                holder.SetParent(root.transform, false);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
                if (textured != null)
                {
                    foreach (Renderer part in instance.GetComponentsInChildren<Renderer>(true))
                        part.sharedMaterials = Enumerable.Repeat(textured, part.sharedMaterials.Length).ToArray();
                }
                foreach (Renderer part in instance.GetComponentsInChildren<Renderer>(true))
                    part.shadowCastingMode = ShadowCastingMode.Off;

                // Longest side along Z, second longest (height with grip and magazine) along Y.
                List<Vector3> points = Points(root.transform);
                Bounds bounds = BoundsOf(points);
                Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
                System.Array.Sort(axes, (a, b) => Vector3.Dot(bounds.size, b).CompareTo(Vector3.Dot(bounds.size, a)));
                holder.localRotation = Quaternion.Inverse(Quaternion.LookRotation(axes[0], axes[1]));
                points = Points(root.transform);
                bounds = BoundsOf(points);
                // Muzzle forward: the end with the smaller cross-section.
                if (EndArea(points, bounds, true) > EndArea(points, bounds, false))
                    holder.localRotation = Quaternion.Euler(0f, 180f, 0f) * holder.localRotation;
                points = Points(root.transform);
                bounds = BoundsOf(points);
                // Barrel near the top: if the muzzle sits below the middle, the gun is upside down.
                if (TipHeight(points, bounds) < bounds.center.y)
                    holder.localRotation = Quaternion.Euler(0f, 0f, 180f) * holder.localRotation;

                points = Points(root.transform);
                bounds = BoundsOf(points);
                holder.localScale = Vector3.one * (spec.Length / Mathf.Max(0.0001f, bounds.size.z));
                points = Points(root.transform);
                bounds = BoundsOf(points);
                Vector3 tip = TipCentre(points, bounds);
                holder.localPosition = -new Vector3(tip.x, tip.y, bounds.center.z);
                points = Points(root.transform);
                bounds = BoundsOf(points);

                float length = bounds.size.z;
                float rear = bounds.min.z;
                Transform Marker(string markerName, Vector3 position)
                {
                    var marker = new GameObject(markerName).transform;
                    marker.SetParent(root.transform, false);
                    marker.localPosition = position;
                    return marker;
                }
                Transform muzzle = Marker("Muzzle", new Vector3(0f, 0f, bounds.max.z));
                Transform grip = Marker("Grip", new Vector3(0f, Mathf.Max(bounds.min.y * 0.55f, -0.09f), rear + length * 0.32f));
                Transform handguard = Marker("Handguard", new Vector3(0f, Mathf.Max(bounds.min.y * 0.3f, -0.04f), rear + length * 0.66f));
                GameObject flash = BuildFlash(muzzle);

                var gun = root.AddComponent<EnemyGun>();
                var settings = new SerializedObject(gun);
                settings.FindProperty("muzzle").objectReferenceValue = muzzle;
                settings.FindProperty("grip").objectReferenceValue = grip;
                settings.FindProperty("handguard").objectReferenceValue = handguard;
                settings.FindProperty("flash").objectReferenceValue = flash;
                var shot = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFolder}/{spec.Shot}.ogg");
                SerializedProperty shots = settings.FindProperty("shots");
                shots.arraySize = shot != null ? 1 : 0;
                if (shot != null)
                    shots.GetArrayElementAtIndex(0).objectReferenceValue = shot;
                settings.ApplyModifiedPropertiesWithoutUndo();
                foreach (Collider part in root.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(part);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{GunPrefabFolder}/{spec.Name}.prefab").GetComponent<EnemyGun>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>A short muzzle flash: two crossed glowing quads and an orange light, hidden until a shot.</summary>
        private static GameObject BuildFlash(Transform muzzle)
        {
            var flash = new GameObject("Flash");
            flash.transform.SetParent(muzzle, false);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Muzzle_Flash.mat");
            Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            for (int i = 0; i < 2; i++)
            {
                var plane = new GameObject($"Quad_{i}");
                plane.transform.SetParent(flash.transform, false);
                plane.transform.localPosition = new Vector3(0f, 0f, 0.06f);
                plane.transform.localRotation = Quaternion.Euler(0f, 90f, i * 90f);
                plane.transform.localScale = new Vector3(0.18f, 0.12f, 1f);
                plane.AddComponent<MeshFilter>().sharedMesh = quad;
                var renderer = plane.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(flash.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.38f);
            light.intensity = 3f;
            light.range = 5f;
            light.shadows = LightShadows.None;
            flash.SetActive(false);
            return flash;
        }

        private static List<Vector3> Points(Transform root)
        {
            var points = new List<Vector3>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                Matrix4x4 toRoot = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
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

        /// <summary>Height × width of the last (front) or first 3 % of the gun's length.</summary>
        private static float EndArea(List<Vector3> points, Bounds bounds, bool front)
        {
            float cut = front ? bounds.max.z - 0.03f * bounds.size.z : bounds.min.z + 0.03f * bounds.size.z;
            List<Vector3> end = points.Where(p => front ? p.z >= cut : p.z <= cut).ToList();
            return end.Count == 0 ? 0f : (end.Max(p => p.y) - end.Min(p => p.y)) * (end.Max(p => p.x) - end.Min(p => p.x));
        }

        private static Vector3 TipCentre(List<Vector3> points, Bounds bounds)
        {
            List<Vector3> tip = points.Where(p => p.z >= bounds.max.z - 0.03f * bounds.size.z).ToList();
            return tip.Count == 0 ? bounds.center : new Vector3(tip.Average(p => p.x), tip.Average(p => p.y), tip.Average(p => p.z));
        }

        private static float TipHeight(List<Vector3> points, Bounds bounds) => TipCentre(points, bounds).y;

        // ------------------------------------------------------------------ Guard prefab and config

        /// <summary>The type's config, created with its starting values (kept once made); the ammo boxes are always set.</summary>
        private static EnemyConfig GetOrCreateConfig(EnemyType type)
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(type.ConfigPath);
            if (config == null)
            {
                BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(type.ConfigPath).Replace('\\', '/'));
                config = ScriptableObject.CreateInstance<EnemyConfig>();
                AssetDatabase.CreateAsset(config, type.ConfigPath);
                ApplyStartingValues(type.Name, new SerializedObject(config));
            }
            var settings = new SerializedObject(config);
            SerializedProperty drops = settings.FindProperty("ammoDrops");
            GameObject[] boxes = { AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupFolder}/Ammo_Primary.prefab"),
                                   AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupFolder}/Ammo_Primary.prefab"),
                                   AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupFolder}/Ammo_Pistol.prefab"),
                                   AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupFolder}/Medkit.prefab") };
            boxes = boxes.Where(b => b != null).ToArray();
            drops.arraySize = boxes.Length;
            for (int i = 0; i < boxes.Length; i++)
                drops.GetArrayElementAtIndex(i).objectReferenceValue = boxes[i];
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>Starting values of a new type's config (B2 value, G6 value); tune them in the asset afterwards.</summary>
        private static void ApplyStartingValues(string type, SerializedObject settings)
        {
            void Scaled(string name, float b2, float g6)
            {
                SerializedProperty stat = settings.FindProperty(name);
                stat.FindPropertyRelative("b2").floatValue = b2;
                stat.FindPropertyRelative("g6").floatValue = g6;
            }
            void Set(string name, float value) => settings.FindProperty(name).floatValue = value;
            void SetInt(string name, int value) => settings.FindProperty(name).intValue = value;
            void Strings(string name, params string[] values)
            {
                SerializedProperty list = settings.FindProperty(name);
                list.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    list.GetArrayElementAtIndex(i).stringValue = values[i];
            }
            void Floors(params int[] counts)
            {
                SerializedProperty list = settings.FindProperty("maxPerFloor");
                list.arraySize = counts.Length;
                for (int i = 0; i < counts.Length; i++)
                    list.GetArrayElementAtIndex(i).intValue = counts[i];
            }
            switch (type)
            {
                case "Guard":
                    Floors(14, 8, 8, 0, 0, 0, 0, 0);
                    break;
                case "RiotOfficer":
                    // Slow, armoured, pushes in close: G1 to G3.
                    Floors(0, 0, 4, 10, 6, 0, 0, 0);
                    Strings("majorRooms", "checkpoint", "security", "armoury", "guardroom", "hall", "warden", "mess", "lab", "medical");
                    Strings("sentryRooms", "checkpoint", "security", "armoury");
                    SetInt("corridorGuardsMin", 2); SetInt("corridorGuardsMax", 2);
                    Set("bodyArmour", 0.5f); Set("shotInterval", 0.15f); SetInt("warningBurstUpToFloor", 7);
                    Scaled("health", 120f, 260f); Scaled("damage", 3f, 6f); Scaled("spread", 9f, 5f); Scaled("reaction", 1.6f, 1f);
                    Scaled("burstMin", 2f, 2f); Scaled("burstMax", 3f, 3f); Scaled("burstPauseMin", 2f, 1.5f); Scaled("burstPauseMax", 2.8f, 2f);
                    Scaled("viewDistance", 18f, 30f); Scaled("hearing", 14f, 28f); Scaled("alertRadius", 10f, 20f);
                    Set("walkSpeed", 1.1f); Set("runSpeed", 3f); Set("keepDistance", 2.5f); Set("engageDistance", 9f);
                    break;
                case "Swat":
                    // Accurate, keeps its distance: G3 to G5 and the yard.
                    Floors(0, 0, 0, 0, 5, 10, 8, 0);
                    Strings("majorRooms", "hall", "security", "armoury", "guardroom", "warden", "mess", "outdoor");
                    Strings("sentryRooms", "security", "armoury");
                    SetInt("corridorGuardsMin", 2); SetInt("corridorGuardsMax", 2); SetInt("outdoorCount", 6);
                    SetInt("warningBurstUpToFloor", 7);
                    Set("bodyArmour", 0.3f);
                    Scaled("health", 110f, 240f); Scaled("damage", 3f, 7f); Scaled("spread", 8f, 4f); Scaled("reaction", 1.4f, 0.9f);
                    Scaled("viewDistance", 24f, 40f); Scaled("viewAngle", 110f, 140f); Scaled("hearing", 18f, 34f); Scaled("alertRadius", 14f, 26f);
                    Scaled("burstMin", 2f, 3f); Scaled("burstMax", 3f, 4f); Scaled("burstPauseMin", 1.8f, 1.2f); Scaled("burstPauseMax", 2.5f, 1.6f);
                    Set("keepDistance", 6f); Set("engageDistance", 20f);
                    break;
                case "Soldier":
                    // The toughest: G5 and the roof around the helicopter.
                    Floors(0, 0, 0, 0, 0, 0, 6, 11);
                    Strings("majorRooms", "hall", "security", "armoury", "guardroom", "warden", "mess", "office", "meeting", "outdoor");
                    Strings("sentryRooms", "security", "armoury", "warden");
                    SetInt("corridorGuardsMin", 2); SetInt("corridorGuardsMax", 2); SetInt("outdoorCount", 9);
                    SetInt("warningBurstUpToFloor", 7);
                    Set("bodyArmour", 0.5f);
                    Scaled("health", 136f, 255f); Scaled("damage", 3.4f, 6.8f); Scaled("spread", 7f, 3.5f); Scaled("reaction", 1.2f, 0.8f);
                    Scaled("viewDistance", 30f, 45f); Scaled("viewAngle", 120f, 150f); Scaled("hearing", 24f, 40f); Scaled("alertRadius", 20f, 30f);
                    Scaled("burstMin", 2f, 3f); Scaled("burstMax", 3f, 4f); Scaled("burstPauseMin", 1.6f, 1f); Scaled("burstPauseMax", 2.2f, 1.4f);
                    Set("keepDistance", 5f); Set("engageDistance", 22f);
                    break;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPrefab(EnemyType type, AnimatorController controller, Avatar avatar, List<EnemyGun> guns, EnemyConfig config)
        {
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(type.PrefabPath).Replace('\\', '/'));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(type.ModelPath);
            var root = new GameObject(Path.GetFileNameWithoutExtension(type.PrefabPath));
            try
            {
                var holder = new GameObject("Model").transform;
                holder.SetParent(root.transform, false);
                var character = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
                ApplyLook(type.Look, character);

                // 1.8 m tall, feet on the ground: measured from the head-top and toe bones (Mixamo rigs), otherwise from
                // the visible meshes.
                Transform headTop = FindBone(character.transform, "HeadTop_End");
                Transform[] toes = { FindBone(character.transform, "LeftToe_End"), FindBone(character.transform, "RightToe_End") };
                bool bones = headTop != null && toes.All(t => t != null);
                (float bottom, float top) Measure()
                {
                    if (bones)
                        return (toes.Min(t => t.position.y), headTop.position.y);
                    Renderer[] visible = character.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                    if (visible.Length == 0)
                        return (0f, GuardHeight);
                    Bounds all = visible[0].bounds;
                    foreach (Renderer part in visible)
                        all.Encapsulate(part.bounds);
                    return (all.min.y, all.max.y);
                }
                (float low, float high) = Measure();
                holder.localScale = Vector3.one * (GuardHeight / Mathf.Max(0.01f, high - low));
                holder.localPosition = new Vector3(0f, -Measure().bottom, 0f);

                if (!character.TryGetComponent(out Animator animator))
                    animator = character.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.avatar = avatar;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                GuardRig rig = character.AddComponent<GuardRig>();

                var agent = root.AddComponent<NavMeshAgent>();
                agent.agentTypeID = 0;
                agent.radius = 0.35f;
                agent.height = GuardHeight;
                agent.speed = config.WalkSpeed;
                agent.acceleration = 12f;
                agent.angularSpeed = 0f;
                agent.stoppingDistance = 0.3f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                var body = root.AddComponent<CapsuleCollider>();
                body.center = new Vector3(0f, 0.72f, 0f);
                body.height = 1.45f;
                body.radius = 0.3f;
                var health = root.AddComponent<EnemyHealth>();
                var modifier = root.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
                modifier.applyToChildren = true;

                // The head is its own hitbox: head shots do more damage.
                Transform head = FindBone(character.transform, "Head") ?? HumanBone(character.transform, avatar, "Head");
                if (head != null)
                {
                    var hitboxObject = new GameObject("Head_Hitbox");
                    hitboxObject.transform.SetParent(head, false);
                    hitboxObject.transform.localPosition = head.InverseTransformVector(Vector3.up * 0.08f);
                    var sphere = hitboxObject.AddComponent<SphereCollider>();
                    sphere.radius = 0.13f / Mathf.Max(0.0001f, head.lossyScale.x);
                    hitboxObject.AddComponent<EnemyHitbox>().SetUp(health, config.HeadMultiplier);
                }

                Transform gunGroup = BlockoutGeometry.Group(root.transform, "Guns");
                var carried = new List<EnemyGun>();
                foreach (EnemyGun gunPrefab in guns)
                {
                    var gun = (GameObject)PrefabUtility.InstantiatePrefab(gunPrefab.gameObject, gunGroup);
                    gun.SetActive(false);
                    carried.Add(gun.GetComponent<EnemyGun>());
                }

                var ai = root.AddComponent<GuardAI>();
                var settings = new SerializedObject(ai);
                settings.FindProperty("config").objectReferenceValue = config;
                settings.FindProperty("animator").objectReferenceValue = animator;
                settings.FindProperty("rig").objectReferenceValue = rig;
                SerializedProperty gunList = settings.FindProperty("guns");
                gunList.arraySize = carried.Count;
                for (int i = 0; i < carried.Count; i++)
                    gunList.GetArrayElementAtIndex(i).objectReferenceValue = carried[i];
                settings.FindProperty("deathAnimations").intValue = DeathClips.Length;
                settings.FindProperty("crouchDeathIndex").intValue = System.Array.IndexOf(DeathClips, "CrouchDeath");
                settings.ApplyModifiedPropertiesWithoutUndo();

                foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                    part.gameObject.isStatic = false;
                PrefabUtility.SaveAsPrefabAsset(root, type.PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ApplyLook(Look look, GameObject character)
        {
            switch (look)
            {
                case Look.SecurityGuard: ApplyGuardMaterials(character); break;
                case Look.RiotOfficer: ApplyRiotMaterials(character); break;
                default: ApplySoldierMaterials(character, look == Look.Swat); break;
            }
            foreach (SkinnedMeshRenderer skinned in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skinned.updateWhenOffscreen = false;
        }

        private const string ModelFolder = "Assets/_Project/Art/Models/Enemies";

        /// <summary>A URP Lit material with a base colour and (if found) a normal map.</summary>
        private static Material CharacterMaterial(string name, string baseColour, string normal)
        {
            Material material = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, name, Color.white, 0f, 0.3f);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseColour));
            material.SetColor("_BaseColor", Color.white);
            if (normal != null && AssetImporter.GetAtPath(normal) is TextureImporter importer)
            {
                if (importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                material.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Gives every material slot the material made from its original name; slots <paramref name="map"/> returns
        /// null for are hidden (their renderer is switched off when all its slots are hidden).
        /// </summary>
        private static void MapMaterials(GameObject character, System.Func<string, Material> map)
        {
            foreach (Renderer renderer in character.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                bool anyShown = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    Material mapped = map(slots[i] != null ? slots[i].name : "");
                    anyShown |= mapped != null;
                    slots[i] = mapped ?? slots[i];
                }
                renderer.sharedMaterials = slots;
                if (!anyShown)
                    renderer.enabled = false;
            }
        }

        /// <summary>Riot officer: body, boots and face textures; its own pistol and cigarette are hidden.</summary>
        private static void ApplyRiotMaterials(GameObject character)
        {
            string folder = $"{ModelFolder}/RiotOfficer";
            Material Make(string part) => CharacterMaterial($"Riot_{part}", $"{folder}/{part}_BaseColor.png", $"{folder}/{part}_Normal.png");
            Material body = Make("body"), boots = Make("boots"), face = Make("face");
            MapMaterials(character, name =>
            {
                string n = name.ToLowerInvariant();
                if (n.Contains("cigarette") || n.Contains("pistol"))
                    return null;
                return n.Contains("boot") ? boots : n.Contains("face") ? face : body;
            });
        }

        /// <summary>Soldier and SWAT (one model): olive gear for the soldier, the darkened gear set for SWAT.</summary>
        private static void ApplySoldierMaterials(GameObject character, bool swat)
        {
            string folder = $"{ModelFolder}/Soldier";
            string dark = $"{ModelFolder}/Swat";
            var made = new Dictionary<string, Material>();
            Material glasses = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Soldier_Glasses", new Color(0.03f, 0.03f, 0.035f), 0.6f, 0.9f);
            MapMaterials(character, name =>
            {
                if (name.Contains("SunGlus"))
                    return glasses;
                string part = name.Replace("Mark_", "").Replace(" (Instance)", "");
                if (part.StartsWith("Head"))
                    part = "Head";
                string colour = swat && File.Exists($"{dark}/{part}_BaseColor.png") ? $"{dark}/{part}_BaseColor.png" : $"{folder}/{part}_BaseColor.png";
                if (!File.Exists(colour))
                    return null;
                string key = (swat ? "Swat_" : "Soldier_") + part;
                if (!made.TryGetValue(key, out Material material))
                {
                    string normal = $"{folder}/{part}_Normal.png";
                    material = CharacterMaterial(key, colour, File.Exists(normal) ? normal : null);
                    made[key] = material;
                }
                return material;
            });
        }

        /// <summary>The transform the avatar maps to a human bone (for rigs without Mixamo names).</summary>
        private static Transform HumanBone(Transform root, Avatar avatar, string humanName)
        {
            if (avatar == null)
                return null;
            HumanBone mapping = avatar.humanDescription.human.FirstOrDefault(b => b.humanName == humanName);
            return string.IsNullOrEmpty(mapping.boneName) ? null : root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == mapping.boneName);
        }

        /// <summary>The guard's three textures on URP Lit materials, by mesh name (body, head, gear on "items").</summary>
        private static void ApplyGuardMaterials(GameObject character)
        {
            Material Make(string part)
            {
                Material material = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, $"Guard_{part}", Color.white, 0f, 0.25f);
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{GuardTextureFolder}/Guard_{part}_BaseColor.png"));
                material.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(material);
                return material;
            }
            Material body = Make("Body"), head = Make("Head"), gear = Make("Gear");
            foreach (Renderer renderer in character.GetComponentsInChildren<Renderer>(true))
            {
                string name = renderer.name.ToLowerInvariant();
                Material material = name.Contains("head") ? head : name.Contains("item") || name.Contains("gear") ? gear : body;
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                if (renderer is SkinnedMeshRenderer skinned)
                    skinned.updateWhenOffscreen = false;
            }
        }

        private static Transform FindBone(Transform root, string suffix)
        {
            return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == suffix || t.name.EndsWith(":" + suffix));
        }
    }
}
