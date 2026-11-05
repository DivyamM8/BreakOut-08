using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Merges many static boxes into one mesh per material, so a kit piece (or a floor's markings) has a few renderers
    /// instead of dozens. Fewer renderers draw faster and keep Main.unity small: the building tool stores a rendering
    /// layer override for every renderer of every placed piece. Merged meshes are sub-assets of one file per library;
    /// a mesh with the same name is overwritten in place, so prefabs and scenes keep pointing at it.
    /// </summary>
    internal static class MeshMerger
    {
        public const string KitAssetPath = "Assets/_Project/Art/Meshes/KitMeshes.asset";
        public const string FloorAssetPath = "Assets/_Project/Art/Meshes/FloorMeshes.asset";

        /// <summary>Meshes to merge, grouped by material and shadow mode, in the order first seen.</summary>
        internal sealed class Batch
        {
            private readonly List<(Material material, ShadowCastingMode shadows)> keys = new List<(Material, ShadowCastingMode)>();
            private readonly Dictionary<(Material, ShadowCastingMode), List<CombineInstance>> parts = new Dictionary<(Material, ShadowCastingMode), List<CombineInstance>>();

            public bool IsEmpty => keys.Count == 0;

            public void Add(Mesh mesh, int subMesh, Material material, ShadowCastingMode shadows, Matrix4x4 transform)
            {
                var key = (material, shadows);
                if (!parts.TryGetValue(key, out List<CombineInstance> list))
                {
                    list = new List<CombineInstance>();
                    parts[key] = list;
                    keys.Add(key);
                }
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = subMesh, transform = transform });
            }

            /// <summary>Adds every mesh renderer of a prefab (or object), placed with <paramref name="placement"/>.</summary>
            public void AddObject(GameObject source, Matrix4x4 placement)
            {
                Matrix4x4 toRoot = source.transform.worldToLocalMatrix;
                foreach (MeshRenderer renderer in source.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Mesh mesh = renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                    if (mesh == null)
                        continue;
                    Matrix4x4 local = placement * toRoot * renderer.transform.localToWorldMatrix;
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < mesh.subMeshCount && i < materials.Length; i++)
                        Add(mesh, i, materials[i], renderer.shadowCastingMode, local);
                }
            }

            /// <summary>Creates one static child per material under <paramref name="parent"/>, meshes named prefix_index.</summary>
            public void Build(Transform parent, string assetPath, string prefix)
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    (Material material, ShadowCastingMode shadows) = keys[i];
                    Mesh mesh = GetOrCreateMesh(assetPath, $"{prefix}_{i}");
                    mesh.Clear();
                    CombineInstance[] instances = parts[keys[i]].ToArray();
                    int vertexCount = 0;
                    foreach (CombineInstance instance in instances)
                        vertexCount += instance.mesh.vertexCount;
                    mesh.indexFormat = vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.CombineMeshes(instances, true, true);
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);

                    var merged = new GameObject($"Merged_{(material != null ? material.name : "None")}");
                    merged.transform.SetParent(parent, false);
                    merged.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = merged.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = shadows;
                    merged.isStatic = true;
                    // See-through materials (glass) must not hide what is behind them in the occlusion bake.
                    if (material != null && material.renderQueue >= (int)RenderQueue.AlphaTest + 50)
                        GameObjectUtility.SetStaticEditorFlags(merged, GameObjectUtility.GetStaticEditorFlags(merged) & ~StaticEditorFlags.OccluderStatic);
                }
            }
        }

        /// <summary>
        /// Merges the static boxes of a kit piece. Moving parts (doors, camera heads, rotors) are not static and are left
        /// alone; boxes with a collider keep their collider object without the renderer.
        /// </summary>
        public static void MergePiece(Transform root, string pieceName)
        {
            var batch = new Batch();
            var merged = new List<MeshRenderer>();
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Mesh mesh = renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (!renderer.gameObject.isStatic || mesh == null || renderer.transform.childCount > 0)
                    continue;
                Matrix4x4 local = toRoot * renderer.transform.localToWorldMatrix;
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < mesh.subMeshCount && i < materials.Length; i++)
                    batch.Add(mesh, i, materials[i], renderer.shadowCastingMode, local);
                merged.Add(renderer);
            }
            if (merged.Count < 2)
                return;

            foreach (MeshRenderer renderer in merged)
            {
                GameObject part = renderer.gameObject;
                if (part.GetComponent<Collider>() != null)
                {
                    Object.DestroyImmediate(renderer);
                    Object.DestroyImmediate(part.GetComponent<MeshFilter>());
                }
                else
                {
                    Object.DestroyImmediate(part);
                }
            }
            batch.Build(root, KitAssetPath, pieceName);

            // Groups left with nothing in them (children first, so emptied parents go too).
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                Transform part = all[i];
                if (part != null && part != root && part.childCount == 0 && part.GetComponents<Component>().Length == 1)
                    Object.DestroyImmediate(part.gameObject);
            }
        }

        public static void SaveIfDirty(string assetPath)
        {
            Object main = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (main != null)
                AssetDatabase.SaveAssetIfDirty(main);
        }

        private static Mesh GetOrCreateMesh(string assetPath, string meshName)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (asset is Mesh existing && existing.name == meshName)
                    return existing;
            }
            var mesh = new Mesh { name = meshName };
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) == null)
            {
                BlockoutGeometry.EnsureFolder(System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/'));
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, assetPath);
            }
            return mesh;
        }
    }
}
