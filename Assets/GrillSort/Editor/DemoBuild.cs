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
                scenes = new[] { IKameSdkSetup.PreloadScene, Scene }, locationPathName = "Build/Sizzle Streak Sort.apk",
                target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC,
            });
            Debug.Log($"[GameBuild] {report.summary.result}: Build/Sizzle Streak Sort.apk ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors)");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// The Play Store bundle (internal / closed / open testing): the full game as an .aab signed with the project's
        /// keystore, version code +1 and the last number of the version name +1 (1.0.0.1 code 1 -> 1.0.0.2 code 2).
        /// Type the keystore + key passwords in Player Settings > Publishing Settings first (Unity keeps them only until
        /// the Editor closes). The version is only raised when the build succeeds.
        /// </summary>
        [MenuItem("Grill Sort/Build Store AAB (version +1)")]
        public static void BuildStoreAab()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[StoreAab] stop Play mode first"); return; }
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            { Debug.LogError("[StoreAab] type the keystore and key passwords in Player Settings > Publishing Settings first"); return; }
            int oldCode = PlayerSettings.Android.bundleVersionCode; string oldName = PlayerSettings.bundleVersion;
            int code = oldCode + 1;
            var parts = oldName.Split('.');
            if (int.TryParse(parts[parts.Length - 1], out int last)) parts[parts.Length - 1] = (last + 1).ToString();
            string name = string.Join(".", parts);
            PlayerSettings.Android.bundleVersionCode = code; PlayerSettings.bundleVersion = name;

            var scene = EditorSceneManager.OpenScene(Scene);
            var gc = Object.FindFirstObjectByType<GameController>();
            gc.tierDemo = false; gc.useTestLevel = false; gc.homeScreen = false;
            EditorUtility.SetDirty(gc);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Build");
            const string staleData = "Library/Bee/Android/Prj/IL2CPP/Gradle/unityLibrary/src/main/assets/bin/Data";
            if (Directory.Exists(staleData)) Directory.Delete(staleData, true);
            bool oldAab = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = true;
            string outPath = $"Build/Sizzle Streak Sort {name} ({code}).aab";
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { IKameSdkSetup.PreloadScene, Scene }, locationPathName = outPath, target = BuildTarget.Android, options = BuildOptions.None,
                });
                bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
                if (!ok) { PlayerSettings.Android.bundleVersionCode = oldCode; PlayerSettings.bundleVersion = oldName; }
                AssetDatabase.SaveAssets();
                Debug.Log($"[StoreAab] {report.summary.result}: {outPath} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors), version {(ok ? name : oldName)} code {(ok ? code : oldCode)}");
            }
            finally { EditorUserBuildSettings.buildAppBundle = oldAab; }
        }

        /// <summary>
        /// Test APK with the iKame SDK (PreloadScene + Game), signed with Unity's debug key so no keystore password is needed:
        /// proves Gradle builds every SDK / ad network library and lets QA sideload it. Not for Play Console (wrong key), and
        /// the SDK sends no tracking from a sideloaded install (its anti-cheat; the SDK debugger can bypass it). The version is
        /// not changed and the custom-keystore setting is restored afterwards.
        /// </summary>
        [MenuItem("Grill Sort/SDK/Build SDK Test APK (debug key)")]
        public static void BuildSdkTestApk()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[SdkTestApk] stop Play mode first"); return; }
            var scene = EditorSceneManager.OpenScene(Scene);
            var gc = Object.FindFirstObjectByType<GameController>();
            gc.tierDemo = false; gc.useTestLevel = false; gc.homeScreen = false;
            EditorUtility.SetDirty(gc);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Build");
            const string staleData = "Library/Bee/Android/Prj/IL2CPP/Gradle/unityLibrary/src/main/assets/bin/Data";
            if (Directory.Exists(staleData)) Directory.Delete(staleData, true);
            bool oldKs = PlayerSettings.Android.useCustomKeystore, oldAab = EditorUserBuildSettings.buildAppBundle;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            const string outPath = "Build/Sizzle Streak Sort - SDK test (debug key).apk";
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { IKameSdkSetup.PreloadScene, Scene }, locationPathName = outPath,
                    target = BuildTarget.Android, options = BuildOptions.None,
                });
                Debug.Log($"[SdkTestApk] {report.summary.result}: {outPath} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors, {report.summary.totalTime.TotalMinutes:F1} min)");
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = oldKs;
                EditorUserBuildSettings.buildAppBundle = oldAab;
                AssetDatabase.SaveAssets();
            }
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
                    scenes = new[] { IKameSdkSetup.PreloadScene, Scene },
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
