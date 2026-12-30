using IKame;
using UnityEditor;
using UnityEngine;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Real Firebase Remote Config in the Editor (user 2026-12-25: "can't we make it work in unity editor"). The SDK only
    /// starts from its PreloadScene, which the Editor never plays, so remote values were always "not set" here. This
    /// starts only the SDK's Firebase part (a copy of the "IKame.Firebase" object of its prefab) when Play is pressed:
    /// no ads, no update popup, no scene reload, so unsaved scene edits still play. Editor only, never in a build.
    /// On / off: Grill Sort > SDK > Remote Config In Play Mode (kept per computer; on by default).
    /// </summary>
    [InitializeOnLoad]
    static class EditorRemoteConfig
    {
        const string Menu = "Grill Sort/SDK/Remote Config In Play Mode", Pref = "GrillSort.EditorRemoteConfig";
        static bool On { get => EditorPrefs.GetBool(Pref, true); set => EditorPrefs.SetBool(Pref, value); }

        static EditorRemoteConfig() => EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) RemoveLeftover(); };

        /// <summary>As Play stops, the SDK's shutdown code can make one more "ServiceLocator [Global]", which then stays in
        /// the open scene: a red error on the next Play, and saving the scene would put it into the build. Never ours.</summary>
        static void RemoveLeftover()
        {
            foreach (var l in Object.FindObjectsByType<ServiceLocator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.name == "ServiceLocator [Global]") Object.DestroyImmediate(l.gameObject);
        }

        [MenuItem(Menu)]
        static void Toggle() => On = !On;

        [MenuItem(Menu, true)]
        static bool Check() { UnityEditor.Menu.SetChecked(Menu, On); return true; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            // the services are for phones; a "PC" Editor plays like the PC build (no SDK)
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (!On || (target != BuildTarget.Android && target != BuildTarget.iOS)) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.ikame.core/IKameSDK.prefab");
            var firebase = prefab != null ? prefab.transform.Find("IKame.Firebase") : null;
            if (firebase == null) { Debug.LogWarning("[RemoteConfig] the iKame SDK prefab has no \"IKame.Firebase\" object: Remote Config is off in the Editor"); return; }
            Object.Instantiate(firebase.gameObject).name = "IKame.Firebase (Editor)";
            _until = Time.realtimeSinceStartup + 30f;
            EditorApplication.update += Report;
        }

        static float _until;

        /// <summary>One Console line with what Firebase answered, so a typo or an unpublished change is easy to see.</summary>
        static void Report()
        {
            bool late = Time.realtimeSinceStartup > _until;
            if (Application.isPlaying && !late && !(IRemoteConfig.Exist && IRemoteConfig.Instance.IsDataFetched)) return;
            EditorApplication.update -= Report;
            if (!Application.isPlaying) return;
            if (late) { Debug.LogWarning("[RemoteConfig] no answer from Firebase (internet?): the last known values are used"); return; }
            var values = IRemoteConfig.Instance.CachedRemoteConfigValues;
            string Show(string key) => values.TryGetValue(key, out var v) ? $"{key} = {v}" : $"{key} is not in Firebase";
            Debug.Log($"[RemoteConfig] from Firebase: {Show(Sdk.BoostersKey)}, {Show(Sdk.WinAdRewardKey)}, {Show(Sdk.MinVersionKey)}");
        }
    }
}
