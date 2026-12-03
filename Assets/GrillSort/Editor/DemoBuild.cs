using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GrillSort.EditorTools
{
    /// <summary>Builds the 5-tier demo APK for Aaron: the same game with GameController.tierDemo on (2026-11-26).</summary>
    public static class DemoBuild
    {
        const string Scene = "Assets/GrillSort/Scenes/Game.unity";
        const string Out = "Build/Grill Sort - 5 Tier Demo.apk";

        /// <summary>The full game (50 Level Curve levels, demo off, Home off) as "Build/Sizzle Streak Sort.apk" (2026-12-02).</summary>
        [MenuItem("Grill Sort/Build Game APK")]
        public static void BuildGame()
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            var gc = Object.FindFirstObjectByType<GameController>();
            gc.tierDemo = false; gc.useTestLevel = false; gc.homeScreen = false;
            EditorUtility.SetDirty(gc);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Build");
            const string staleData = "Library/Bee/Android/Prj/IL2CPP/Gradle/unityLibrary/src/main/assets/bin/Data";
            if (Directory.Exists(staleData)) Directory.Delete(staleData, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene }, locationPathName = "Build/Sizzle Streak Sort.apk",
                target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC,
            });
            Debug.Log($"[GameBuild] {report.summary.result}: Build/Sizzle Streak Sort.apk ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors)");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Grill Sort/Build 5 Tier Demo APK")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[DemoBuild] stop Play mode first"); return; }
            var scene = EditorSceneManager.OpenScene(Scene);
            var gc = Object.FindFirstObjectByType<GameController>();
            if (gc == null || gc.demoBank == null || gc.demoBank.levels.Count == 0) { Debug.LogError("[DemoBuild] no GameController or demo levels (run Design Demo Levels + Run Full Setup)"); return; }
            bool oldDemo = gc.tierDemo, oldTest = gc.useTestLevel;
            gc.tierDemo = true; gc.useTestLevel = false;
            EditorUtility.SetDirty(gc);
            EditorSceneManager.SaveScene(scene);
            try
            {
                Directory.CreateDirectory("Build");
                // stale game data from an earlier build can stay in the Gradle folder and get packed too (2026-11-26:
                // an old data.unity3d rode along and the APK grew 55 -> 73 MB), so start from an empty data folder
                const string staleData = "Library/Bee/Android/Prj/IL2CPP/Gradle/unityLibrary/src/main/assets/bin/Data";
                if (Directory.Exists(staleData)) Directory.Delete(staleData, true);
                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = Out,
                    target = BuildTarget.Android,
                    options = BuildOptions.CompressWithLz4HC,   // same packed data as the earlier APKs (None left it loose)
                };
                var report = BuildPipeline.BuildPlayer(opts);
                Debug.Log($"[DemoBuild] {report.summary.result}: {Out} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors)");
            }
            finally
            {
                gc.tierDemo = oldDemo; gc.useTestLevel = oldTest;
                EditorUtility.SetDirty(gc);
                EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
