using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Makes every Android build work on any computer, with no menu to click (2026-12-11, iKame SDK):
    /// <list type="number">
    /// <item>Before the build: if the Android libraries the SDK needs are not resolved yet (a fresh clone: the External
    /// Dependency Manager's Firebase copy in Assets/GeneratedLocalRepo is git-ignored), resolve them now.</item>
    /// <item>Before the build: if Secrets/ikame_sdk_keys.json is on this computer, write the SDK ids (IKameSdkSetup.Apply).
    /// Without it (it is never in the public repo) the build still works, with a warning: the SDK has no ad / Adjust ids.</item>
    /// <item>After Unity writes the Gradle project: escape spaces in local file:/// repository paths (this project lives in
    /// "D:/unity projects/iKame Projects/..."; Gradle refuses "Cannot convert URI ... to a file"), so the build works
    /// wherever the project is, with or without spaces in the path.</item>
    /// </list>
    /// </summary>
    public sealed class AndroidBuildAutoFix : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => -100;   // before the SDK's own build steps

        const string FirebaseLocalRepo = "Assets/GeneratedLocalRepo/Firebase/m2repository";
        const string MainTemplate = "Assets/Plugins/Android/mainTemplate.gradle";

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            // 1. SDK keys (local only)
            if (File.Exists("Secrets/ikame_sdk_keys.json")) IKameSdkSetup.Apply();
            else Debug.LogWarning("[AndroidBuildAutoFix] Secrets/ikame_sdk_keys.json is not on this computer: the build works, but the iKame SDK has no ad / Adjust ids. Get the Secrets folder from the team (never from GitHub).");

            // 2. Android libraries resolved for this computer
            bool resolved = Directory.Exists(FirebaseLocalRepo) && File.Exists(MainTemplate)
                            && File.ReadAllText(MainTemplate).Contains("Android Resolver Dependencies Start");
            if (!resolved)
            {
                Debug.Log("[AndroidBuildAutoFix] Android libraries not resolved on this computer yet: resolving now");
                var resolver = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("GooglePlayServices.PlayServicesResolver")).FirstOrDefault(t => t != null);
                var sync = resolver?.GetMethod("ResolveSync", new[] { typeof(bool) });
                bool ok = sync != null && (bool)sync.Invoke(null, new object[] { true });
                if (!ok) throw new BuildFailedException("[AndroidBuildAutoFix] Android dependency resolution failed: check the console (internet needed the first time)");
            }

            // 3. Gradle memory. AppLovin's Ad Review step (safedk) rewrites every ad network's code during the build and
            // runs out of Unity's default 4 GB. Unity passes its own heap on the command line (Preferences > External
            // Tools > Maximum JVM heap size), which overrides gradleTemplate.properties, so set that value here: every
            // computer gets it, no manual step.
            const int heapMb = 6144;
            if (UnityEditor.Android.AndroidExternalToolsSettings.maxJvmHeapSize < heapMb)
            {
                Debug.Log($"[AndroidBuildAutoFix] Gradle heap {UnityEditor.Android.AndroidExternalToolsSettings.maxJvmHeapSize} MB -> {heapMb} MB (AppLovin Ad Review needs it)");
                UnityEditor.Android.AndroidExternalToolsSettings.maxJvmHeapSize = heapMb;
            }
        }

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            // the root of the generated Gradle project is the parent of unityLibrary
            var root = Directory.GetParent(unityLibraryPath).FullName;
            foreach (var name in new[] { "settings.gradle", "build.gradle" })
            {
                foreach (var file in new[] { Path.Combine(root, name), Path.Combine(unityLibraryPath, name), Path.Combine(root, "launcher", name) })
                {
                    if (!File.Exists(file)) continue;
                    var text = File.ReadAllText(file);
                    // file:///<path> up to the closing quote or Groovy dollar-slash: spaces -> %20
                    var fixedText = Regex.Replace(text, @"file:///[^""'\r\n]*?(?=/\$|[""'])", m => m.Value.Replace(" ", "%20"));
                    if (fixedText != text) File.WriteAllText(file, fixedText);
                }
            }
        }
    }
}
