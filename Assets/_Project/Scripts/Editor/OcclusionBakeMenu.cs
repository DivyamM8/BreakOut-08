using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 17 (decision 86): bakes occlusion culling for Main, so the camera only draws what walls and floors leave
    /// visible instead of the whole building. Every generated static piece takes part; glass is never an occluder
    /// (MeshMerger). Build Building clears the data, so bake again after every rebuild. The bake takes a few minutes.
    /// </summary>
    public static class OcclusionBakeMenu
    {
        private const float SmallestOccluder = 2.5f;
        private const float SmallestHole = 0.1f;
        private const float BackfaceThreshold = 100f;

        [MenuItem("BreakOut08/Phase 17/Bake Occlusion")]
        private static void BakeOcclusionMenu()
        {
            BakeOcclusion();
        }

        [MenuItem("BreakOut08/Phase 17/Bake Navigation and Occlusion")]
        private static void BakeBoth()
        {
            EnemySetupMenu.BakeNavigation();
            BakeOcclusion();
        }

        internal static void BakeOcclusion()
        {
            Scene scene = SceneManager.GetActiveScene();
            StaticOcclusionCulling.smallestOccluder = SmallestOccluder;
            StaticOcclusionCulling.smallestHole = SmallestHole;
            StaticOcclusionCulling.backfaceThreshold = BackfaceThreshold;
            float started = (float)EditorApplication.timeSinceStartup;
            if (!StaticOcclusionCulling.Compute())
            {
                Debug.LogError("[Occlusion] The occlusion bake failed or was cancelled.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Occlusion] Baked occlusion culling in {(float)EditorApplication.timeSinceStartup - started:0} s.");
        }
    }
}
