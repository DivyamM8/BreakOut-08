using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Generates the ocean surface mesh: a square grid that is dense around the island (so the ocean shader can move
    /// its vertices into waves) and gets coarser towards the horizon, where fog hides it. The mesh is rebuilt whenever
    /// the component is enabled (also in the Editor) and is never saved into the scene.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class OceanSurface : MonoBehaviour
    {
        [Tooltip("Side length of the whole surface (m).")]
        [SerializeField, Min(100f)] private float size = 4000f;
        [Tooltip("Side length of the dense middle part (m).")]
        [SerializeField, Min(50f)] private float denseSize = 1400f;
        [Tooltip("Vertex spacing in the dense part (m).")]
        [SerializeField, Min(1f)] private float denseSpacing = 5f;
        [Tooltip("How fast the spacing grows outside the dense part (per row).")]
        [SerializeField, Range(1.01f, 2f)] private float growth = 1.12f;
        [Tooltip("Extra height of the mesh bounds, so waves are never culled.")]
        [SerializeField, Min(0f)] private float waveAllowance = 10f;

        private Mesh mesh;

        private void OnEnable()
        {
            Build();
        }

        private void OnDisable()
        {
            if (mesh == null)
                return;
            if (Application.isPlaying)
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
            mesh = null;
        }

        private void Build()
        {
            List<float> coordinates = Coordinates();
            int count = coordinates.Count;
            var vertices = new Vector3[count * count];
            var normals = new Vector3[vertices.Length];
            for (int z = 0; z < count; z++)
            {
                for (int x = 0; x < count; x++)
                {
                    vertices[z * count + x] = new Vector3(coordinates[x], 0f, coordinates[z]);
                    normals[z * count + x] = Vector3.up;
                }
            }

            var triangles = new int[(count - 1) * (count - 1) * 6];
            int t = 0;
            for (int z = 0; z < count - 1; z++)
            {
                for (int x = 0; x < count - 1; x++)
                {
                    int corner = z * count + x;
                    triangles[t++] = corner;
                    triangles[t++] = corner + count;
                    triangles[t++] = corner + 1;
                    triangles[t++] = corner + 1;
                    triangles[t++] = corner + count;
                    triangles[t++] = corner + count + 1;
                }
            }

            mesh = new Mesh
            {
                name = "OceanSurface (generated)",
                hideFlags = HideFlags.DontSave,
                indexFormat = IndexFormat.UInt32,
                vertices = vertices,
                normals = normals,
                triangles = triangles,
            };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, waveAllowance * 2f, size));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>Grid line positions along one axis: evenly spaced in the middle, growing gaps outside it.</summary>
        private List<float> Coordinates()
        {
            float half = size * 0.5f;
            float denseHalf = Mathf.Min(denseSize * 0.5f, half);
            var positive = new List<float>();
            float position = 0f;
            float step = denseSpacing;
            while (position < half)
            {
                if (position >= denseHalf)
                    step *= growth;
                position = Mathf.Min(position + step, half);
                positive.Add(position);
            }

            var coordinates = new List<float>(positive.Count * 2 + 1);
            for (int i = positive.Count - 1; i >= 0; i--)
                coordinates.Add(-positive[i]);
            coordinates.Add(0f);
            coordinates.AddRange(positive);
            return coordinates;
        }
    }
}
