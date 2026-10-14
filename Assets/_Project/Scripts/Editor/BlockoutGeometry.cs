using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Helpers shared by the editor tools for building simple box geometry and materials.
    /// </summary>
    internal static class BlockoutGeometry
    {
        private const string LitShaderName = "Universal Render Pipeline/Lit";

        /// <summary>
        /// Creates a static cube spanning two corners in the parent's local space. Its texture coordinates are in metres
        /// (see BoxMeshLibrary), so set texture tiling on the material as 1 / metres per repeat.
        /// </summary>
        public static GameObject Box(Transform parent, string name, Vector3 cornerA, Vector3 cornerB, Material material, bool hasCollider = true)
        {
            return Box(parent, name, cornerA, cornerB, material, null, hasCollider);
        }

        /// <summary>
        /// Like Box, but the +Z face uses <paramref name="positiveZMaterial"/> (e.g. plain exterior concrete on the outside
        /// of an exterior wall, whose inside has the painted band). Null uses <paramref name="material"/> everywhere.
        /// </summary>
        public static GameObject Box(Transform parent, string name, Vector3 cornerA, Vector3 cornerB, Material material, Material positiveZMaterial, bool hasCollider = true)
        {
            Vector3 min = Vector3.Min(cornerA, cornerB);
            Vector3 max = Vector3.Max(cornerA, cornerB);
            bool split = positiveZMaterial != null && positiveZMaterial != material;

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = (min + max) * 0.5f;
            box.transform.localScale = max - min;
            box.GetComponent<MeshFilter>().sharedMesh = BoxMeshLibrary.Get(max - min, min.y, split);
            var renderer = box.GetComponent<MeshRenderer>();
            if (split)
                renderer.sharedMaterials = new[] { material, positiveZMaterial };
            else
                renderer.sharedMaterial = material;
            if (!hasCollider)
                Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            box.isStatic = true;
            return box;
        }

        /// <summary>Creates a static collider with no visible mesh.</summary>
        public static GameObject InvisibleBlocker(Transform parent, string name, Vector3 cornerA, Vector3 cornerB)
        {
            Vector3 min = Vector3.Min(cornerA, cornerB);
            Vector3 max = Vector3.Max(cornerA, cornerB);

            var blocker = new GameObject(name);
            blocker.transform.SetParent(parent, false);
            var collider = blocker.AddComponent<BoxCollider>();
            collider.center = (min + max) * 0.5f;
            collider.size = max - min;
            blocker.isStatic = true;
            return blocker;
        }

        public static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>Loads a URP Lit material, or creates it with the given colour if it does not exist yet.</summary>
        public static Material GetOrCreateLitMaterial(string folder, string name, Color color, float metallic = 0f, float smoothness = 0.2f)
        {
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            EnsureFolder(folder);
            material = new Material(Shader.Find(LitShaderName));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Loads a glowing URP Lit material, or creates it if it does not exist yet.</summary>
        public static Material GetOrCreateEmissiveMaterial(string folder, string name, Color baseColor, Color emissionColor)
        {
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            EnsureFolder(folder);
            material = new Material(Shader.Find(LitShaderName));
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_EmissionColor", emissionColor);
            material.EnableKeyword("_EMISSION");
            // New materials are flagged "emissive is black"; URP's material validation then strips _EMISSION again.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Loads a transparent URP Lit material, or creates it if it does not exist yet.</summary>
        public static Material GetOrCreateTransparentMaterial(string folder, string name, Color color, float smoothness)
        {
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            EnsureFolder(folder);
            material = new Material(Shader.Find(LitShaderName));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);

            // Same settings the URP material Inspector applies for Surface Type = Transparent, Blending Mode = Alpha.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Creates every missing folder in an "Assets/..." path.</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
