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
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[EnemySetup] Open and save Main first.");
                return;
            }
            SetAgentSize();
            Avatar avatar = ImportGuardModel();
            if (avatar == null)
            {
                Debug.LogError($"[EnemySetup] The guard model at {GuardModelPath} has no Humanoid avatar; see the importer's Rig tab.");
                return;
            }
            Dictionary<string, AnimationClip> clips = ImportAnimations(avatar);
            AnimatorController controller = BuildController(clips);
            List<EnemyGun> guns = Guns.Select(BuildGun).Where(g => g != null).ToList();
            EnemyConfig config = GetOrCreateConfig();
            BuildGuardPrefab(controller, avatar, guns, config);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnemySetup] Guard set up: {clips.Count} animations, {guns.Count} guns" + (clips.ContainsKey("RifleRun") ? "." : "; no RifleRun yet, the walk stands in for running."));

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

        private static Avatar ImportGuardModel()
        {
            if (!(AssetImporter.GetAtPath(GuardModelPath) is ModelImporter importer))
                return null;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(GuardModelPath).OfType<Avatar>().FirstOrDefault(a => a.isHuman);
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

        private static EnemyConfig GetOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(GuardConfigPath);
            if (config != null)
                return config;
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(GuardConfigPath).Replace('\\', '/'));
            config = ScriptableObject.CreateInstance<EnemyConfig>();
            AssetDatabase.CreateAsset(config, GuardConfigPath);
            return config;
        }

        private static void BuildGuardPrefab(AnimatorController controller, Avatar avatar, List<EnemyGun> guns, EnemyConfig config)
        {
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(GuardPrefabPath).Replace('\\', '/'));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(GuardModelPath);
            var root = new GameObject("Security_Guard");
            try
            {
                var holder = new GameObject("Model").transform;
                holder.SetParent(root.transform, false);
                var character = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
                ApplyGuardMaterials(character);

                // 1.8 m tall, feet on the ground: measured from the head-top and toe bones.
                Transform headTop = FindBone(character.transform, "HeadTop_End");
                Transform[] toes = { FindBone(character.transform, "LeftToe_End"), FindBone(character.transform, "RightToe_End") };
                float bottom = toes.Where(t => t != null).Select(t => t.position.y).DefaultIfEmpty(0f).Min();
                float top = headTop != null ? headTop.position.y : bottom + GuardHeight;
                holder.localScale = Vector3.one * (GuardHeight / Mathf.Max(0.01f, top - bottom));
                bottom = toes.Where(t => t != null).Select(t => t.position.y).DefaultIfEmpty(0f).Min();
                holder.localPosition = new Vector3(0f, -bottom, 0f);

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
                Transform head = FindBone(character.transform, "Head");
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
                PrefabUtility.SaveAsPrefabAsset(root, GuardPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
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
