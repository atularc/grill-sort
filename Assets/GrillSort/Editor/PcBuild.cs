using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// The PC creative build for iKame's ad team (Workspace > "PC Build" tab, 2026-12-09): a Windows .exe with the F12
    /// cheat menu (GameController.Cheats.cs). Not for release.
    /// Safe for the phone builds: it only touches desktop-only player settings (window size, fullscreen switch, resizable),
    /// and it switches the Editor back to the platform it was on (Android) when it is done.
    /// </summary>
    public static class PcBuild
    {
        const string Scene = "Assets/GrillSort/Scenes/Game.unity";
        const string ExeName = "/Sizzle Streak Sort.exe";

        [MenuItem("Grill Sort/Build PC (Creative, F12 menu)")]
        public static void Build() => Build(true);

        /// <summary>Same build, but the mouse is free to leave the game window (iKame's creative team, 2026-12-23).</summary>
        [MenuItem("Grill Sort/Build PC (Creative, no cursor lock)")]
        public static void BuildNoCursorLock() => Build(false);

        static void Build(bool confineCursor)
        {
            string OutDir = confineCursor ? "Build/PC" : "Build/PC_NoCursorLock";
            string Exe = OutDir + ExeName;
            if (EditorApplication.isPlaying) { Debug.LogError("[PcBuild] stop Play mode first"); return; }
            var prevTarget = EditorUserBuildSettings.activeBuildTarget;
            var prevGroup = BuildPipeline.GetBuildTargetGroup(prevTarget);

            var scene = EditorSceneManager.OpenScene(Scene);
            var gc = Object.FindFirstObjectByType<GameController>();
            if (gc == null || gc.ui == null || gc.ui.cheatPanel == null) { Debug.LogError("[PcBuild] no cheat menu in the scene: run Grill Sort > Run Full Setup first"); return; }
            gc.tierDemo = false; gc.useTestLevel = false; gc.homeScreen = false;
            gc.confineCursor = confineCursor;
            EditorUtility.SetDirty(gc);
            EditorSceneManager.SaveScene(scene);

            // desktop-only window settings (Android / iOS never read these): a portrait window; Alt+Enter is handled by
            // the game itself (it keeps 9:16), so Unity's own fullscreen switch is off
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 608;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.allowFullscreenSwitch = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;

            BuildReport report = null;
            try
            {
                Directory.CreateDirectory(OutDir);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = Exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                Debug.Log($"[PcBuild] {report.summary.result}: {Exe} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors)");
                if (report.summary.result == BuildResult.Succeeded) File.WriteAllText(OutDir + "/README.txt", confineCursor ? Readme
                    : Readme.Replace("  The mouse stays inside the game window while it has focus (Mouse lock in the F12 menu turns this off).", "  The mouse can leave the game window (Mouse lock in the F12 menu keeps it inside)."));
            }
            finally
            {
                // the scene keeps the default (cursor stays in the window)
                // (the build reloads the scene, so look the controller up again)
                if (!confineCursor)
                {
                    var open = EditorSceneManager.OpenScene(Scene);
                    var g = Object.FindFirstObjectByType<GameController>();
                    if (g != null) { g.confineCursor = true; EditorUtility.SetDirty(g); EditorSceneManager.SaveScene(open); }
                }
                // back to the phone platform the project was on
                if (EditorUserBuildSettings.activeBuildTarget != prevTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(prevGroup, prevTarget);
            }
            if (Application.isBatchMode) EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        const string Readme =
@"Sizzle Streak Sort - PC creative build (for recording ads, not for release)

Start: Sizzle Streak Sort.exe (keep the _Data folder next to it).

Keys
  F12        open / close the creative menu
  Alt+Enter  fullscreen on / off (the game stays 9:16, black bars at the sides)
  The mouse stays inside the game window while it has focus (Mouse lock in the F12 menu turns this off).

Creative menu
  Audio       Music on/off, SFX on/off
  Screen      Hide UI (HUD, boosters, tips, banner), Ads on/off (off by default here),
              Mouse lock on/off (keeps the mouse inside the game window)
  Level       type a number + Go, or Prev / Next
  Mode        Normal (all levels) or the 5-Tier Demo
  Cheats      Unlock all (every booster on every level), +1,000,000 coins, +10 of every booster
  Customers   everyone the same person (12 people) or Mixed
  Background  Game / Colour (hex, e.g. #00FF00 for a green screen) / Image (paste the full path of a .png or .jpg + Load)
  Play        Auto-play the level (the solver plays it), Restart
";
    }
}
