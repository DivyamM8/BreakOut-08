using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Windows (64-bit, Mono) builds of the scenes in the build list (MainMenu, then Main; see ReleaseSetupMenu).
    /// IL2CPP for Windows cannot be built on Linux (§6). CREDITS.txt and README.txt are copied next to the exe.
    /// Development builds keep the debug tools (F1 free camera, debug countdown) and show the development console;
    /// release builds remove them. Output goes to Builds/, which Git ignores.
    /// </summary>
    public static class WindowsBuildMenu
    {
        // No colon: Windows uses the product name in folder paths (e.g. the player's saved data).
        private const string ProductName = "BREAKOUT 08";
        private const string ExecutableName = "BREAKOUT08.exe";
        // The company name is part of where Windows keeps the saved settings (PlayerPrefs).
        private const string CompanyName = "Divyam";
        private const string Version = "1.0";

        private const string ReadMe =
            "BREAKOUT: 08\r\n" +
            "============\r\n\r\n" +
            "Escape the island prison before the bombs go off. Climb 8 floors and reach the helicopter on the roof.\r\n\r\n" +
            "HOW TO START\r\n" +
            "Keep all files in this folder together and run BREAKOUT08.exe.\r\n" +
            "If Windows SmartScreen warns you, choose \"More info\" and then \"Run anyway\".\r\n\r\n" +
            "CONTROLS\r\n" +
            "W A S D      move\r\n" +
            "Mouse        look\r\n" +
            "Shift        sprint\r\n" +
            "Space        jump\r\n" +
            "C            crouch\r\n" +
            "Left mouse   shoot\r\n" +
            "Right mouse  aim\r\n" +
            "R            reload\r\n" +
            "Q / wheel    switch weapon\r\n" +
            "E            interact (doors, keys, weapons, supplies)\r\n" +
            "H            use medkit\r\n" +
            "Tab          inventory\r\n" +
            "Esc          pause (settings: mouse sensitivity, volume, graphics, fullscreen)\r\n\r\n" +
            "Asset credits are in CREDITS.txt.\r\n";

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

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0 || scenes[0] != ReleaseSetupMenu.MenuScenePath)
            {
                Debug.LogError("[WindowsBuild] The first build scene must be MainMenu. Run BreakOut08 > Release > Set Up Menus first.");
                return;
            }

            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            string folder = development ? "Builds/Windows-Development" : "Builds/Windows";
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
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
                File.Copy(ReleaseSetupMenu.CreditsPath, Path.Combine(folder, "CREDITS.txt"), true);
                File.WriteAllText(Path.Combine(folder, "README.txt"), ReadMe);
                // Burst debug information: Unity says not to ship it, so it is removed from the build folder.
                foreach (string backup in Directory.GetDirectories(folder, "*_BackUpThisFolder_ButDontShipItWithYourGame"))
                    Directory.Delete(backup, true);
                EditorUtility.RevealInFinder(folder);
            }
            else
            {
                Debug.LogError($"[WindowsBuild] {kind} build {summary.result}: {summary.totalErrors} error(s). See the Console above for details.");
            }
        }
    }
}
