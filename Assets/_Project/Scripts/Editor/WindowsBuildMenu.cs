using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Windows (64-bit, Mono) builds of Main. IL2CPP for Windows cannot be built on Linux (§6).
    /// Development builds keep the debug tools (F1 free camera, debug countdown) and show the development console;
    /// release builds remove them. Output goes to Builds/, which Git ignores.
    /// </summary>
    public static class WindowsBuildMenu
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        // No colon: Windows uses the product name in folder paths (e.g. the player's saved data).
        private const string ProductName = "BREAKOUT 08";
        private const string ExecutableName = "BREAKOUT08.exe";

        [MenuItem("BreakOut08/Phase 7/Build Windows (Development)")]
        private static void BuildDevelopment()
        {
            Build(true);
        }

        [MenuItem("BreakOut08/Phase 7/Build Windows (Release)")]
        private static void BuildRelease()
        {
            Build(false);
        }

        private static void Build(bool development)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            PlayerSettings.productName = ProductName;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            string folder = development ? "Builds/Windows-Development" : "Builds/Windows";
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = $"{folder}/{ExecutableName}",
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string kind = development ? "Development" : "Release";
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[WindowsBuild] {kind} build succeeded: {folder}/{ExecutableName} " +
                          $"({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0} s, {summary.totalWarnings} warnings).");
                EditorUtility.RevealInFinder(folder);
            }
            else
            {
                Debug.LogError($"[WindowsBuild] {kind} build {summary.result}: {summary.totalErrors} error(s). See the Console above for details.");
            }
        }
    }
}
