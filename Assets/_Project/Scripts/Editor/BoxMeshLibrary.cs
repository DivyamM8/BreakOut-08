using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Unit cube meshes (scaled by the transform, like Unity's primitive cube) whose texture coordinates are in metres,
    /// so textures keep their real size on boxes of any size. On the side faces V is the height above the piece's floor
    /// (the box's local bottom plus its height), so a painted band in a wall texture lines up on every wall piece.
    /// A "split" mesh puts the +Z face in a second submesh, for pieces whose exterior side uses another material.
    /// All meshes are sub-assets of one file, created on demand and reused by every generated prefab.
    /// </summary>
    internal static class BoxMeshLibrary
    {
        public const string AssetPath = "Assets/_Project/Art/Meshes/BoxMeshes.asset";

        private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        private static bool loaded;

        public static Mesh Get(Vector3 size, float bottom, bool splitPositiveZ)
        {
            Load();
            string key = $"Box_{Millimetres(size.x)}_{Millimetres(size.y)}_{Millimetres(size.z)}_{Millimetres(bottom)}{(splitPositiveZ ? "_Split" : "")}";
            if (cache.TryGetValue(key, out Mesh mesh) && mesh != null)
                return mesh;

            mesh = Build(key, size, bottom, splitPositiveZ);
            if (AssetDatabase.LoadMainAssetAtPath(AssetPath) == null)
            {
                BlockoutGeometry.EnsureFolder(System.IO.Path.GetDirectoryName(AssetPath).Replace('\\', '/'));
                AssetDatabase.CreateAsset(mesh, AssetPath);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, AssetPath);
            }
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>Writes new meshes to disk; call before saving a prefab that uses them.</summary>
        public static void SaveIfDirty()
        {
            Object main = AssetDatabase.LoadMainAssetAtPath(AssetPath);
            if (main != null)
                AssetDatabase.SaveAssetIfDirty(main);
        }

        private static void Load()
        {
            if (loaded && cache.Count > 0)
                return;
            loaded = true;
            cache.Clear();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetPath))
            {
                if (asset is Mesh mesh)
                    cache[mesh.name] = mesh;
            }
        }

        private static string Millimetres(float metres)
        {
            int value = Mathf.RoundToInt(metres * 1000f);
            return value < 0 ? $"m{-value}" : value.ToString();
        }

        private static Mesh Build(string meshName, Vector3 size, float bottom, bool splitPositiveZ)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var mainTriangles = new List<int>();
            var exteriorTriangles = new List<int>();

            // For each face: outward normal and the "up" direction of its texture. Right = cross(normal, up), which keeps
            // the winding clockwise as seen from outside (Unity's front faces).
            (Vector3 normal, Vector3 up)[] faces =
            {
                (Vector3.right, Vector3.up), (Vector3.left, Vector3.up),
                (Vector3.forward, Vector3.up), (Vector3.back, Vector3.up),
                (Vector3.up, Vector3.forward), (Vector3.down, Vector3.forward),
            };
            foreach ((Vector3 normal, Vector3 up) in faces)
            {
                Vector3 right = Vector3.Cross(normal, up);
                int first = vertices.Count;
                Vector2[] corners = { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };
                foreach (Vector2 corner in corners)
                {
                    Vector3 position = (normal + right * corner.x + up * corner.y) * 0.5f;
                    vertices.Add(position);
                    normals.Add(normal);
                    float u = (corner.x + 1f) * 0.5f * Mathf.Abs(Vector3.Dot(Vector3.Scale(right, size), Vector3.one));
                    float along = (corner.y + 1f) * 0.5f;
                    float v = up == Vector3.up ? bottom + along * size.y : along * size.z;
                    uvs.Add(new Vector2(u, v));
                }
                List<int> triangles = splitPositiveZ && normal == Vector3.forward ? exteriorTriangles : mainTriangles;
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = splitPositiveZ ? 2 : 1;
            mesh.SetTriangles(mainTriangles, 0);
            if (splitPositiveZ)
                mesh.SetTriangles(exteriorTriangles, 1);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
