using System;
using System.IO;
using System.Reflection;
using AppLovinMax.Scripts.IntegrationManager.Editor;
using UnityEditor;
using UnityEngine;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// iKame SDK v4.2.x setup (iKame Workspace sheet, tab "SDK + Task" + "IKame SDK Documentation"): writes every id from
    /// Secrets/ikame_sdk_keys.json (git-ignored: the repo is public) into the places the SDK reads them:
    ///  - AppLovin Integration Manager: SDK key, AdMob Android App ID, MAX Terms and Privacy Policy flow + privacy URL
    ///  - IKame > IKame Setting: MAX Rewarded / Interstitial / Banner ids (Android), Adjust app + IAP token, Production
    ///  - Assets/google-services.json (Firebase)
    ///  - Build scenes: the SDK's PreloadScene first ("Drag PreloadScene to be your first scene"), Game second (it loads
    ///    build index 1)
    /// Safe to run again; nothing else is touched.
    /// </summary>
    public static class IKameSdkSetup
    {
        const string KeysFile = "Secrets/ikame_sdk_keys.json";
        const string GoogleServicesSrc = "Secrets/google-services.json";
        public const string PreloadScene = "Packages/com.ikame.core/Scene/PreloadScene.unity";
        public const string GameScene = "Assets/GrillSort/Scenes/Game.unity";

        [Serializable]
        class Keys
        {
            public string adjustAppToken, adjustIapToken, admobAndroidAppId;
            public string maxRewardedAndroid, maxInterstitialAndroid, maxBannerAndroid;
            public string applovinSdkKey, privacyPolicyUrl;
        }

        [MenuItem("Grill Sort/SDK/Apply iKame SDK Settings")]
        public static void Apply()
        {
            if (!File.Exists(KeysFile)) { Debug.LogError($"[iKameSetup] {KeysFile} is missing (it is git-ignored; copy it from the team's secure storage)"); return; }
            var k = JsonUtility.FromJson<Keys>(File.ReadAllText(KeysFile));

            // 1. AppLovin Integration Manager (doc: "Input your AdMob App ID", "Input Applovin SDK key",
            //    "Enable MAX Terms and Privacy Policy Flow: Then Input Privacy Policy URL")
            var al = AppLovinSettings.Instance;
            al.SdkKey = k.applovinSdkKey;
            al.AdMobAndroidAppId = k.admobAndroidAppId;
            EditorUtility.SetDirty(al);
            var ali = AppLovinInternalSettings.Instance;
            ali.ConsentFlowEnabled = true;
            ali.ConsentFlowPrivacyPolicyUrl = k.privacyPolicyUrl;
            ali.Save();

            // 2. IKame > IKame Setting (internal class: edited through its serialized fields)
            var settingType = Type.GetType("IKame.IKameSetting, IKame");
            var setting = (ScriptableObject)settingType.BaseType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            var so = new SerializedObject(setting);
            so.FindProperty("adUnitDataAndroid.rewardedVideoId").stringValue = k.maxRewardedAndroid;
            so.FindProperty("adUnitDataAndroid.interstitialId").stringValue = k.maxInterstitialAndroid;
            so.FindProperty("adUnitDataAndroid.bannerId").stringValue = k.maxBannerAndroid;
            so.FindProperty("adjustConfigAndroid.AppToken").stringValue = k.adjustAppToken;
            so.FindProperty("adjustConfigAndroid.IapToken").stringValue = k.adjustIapToken;
            so.FindProperty("adjustConfigAndroid.Environment").enumValueIndex = ProductionIndex(so.FindProperty("adjustConfigAndroid.Environment"));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(setting);

            // 3. Firebase config
            File.Copy(GoogleServicesSrc, "Assets/google-services.json", true);

            // 4. Build scenes: PreloadScene (index 0) loads index 1 = the game
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(PreloadScene, true), new EditorBuildSettingsScene(GameScene, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[iKameSetup] done: MAX ids, Adjust {k.adjustAppToken} (Production), AdMob {k.admobAndroidAppId}, consent flow + {k.privacyPolicyUrl}, google-services.json, scenes = PreloadScene + Game");
        }

        static int ProductionIndex(SerializedProperty env)
        {
            int i = Array.FindIndex(env.enumNames, n => n.Equals("Production", StringComparison.OrdinalIgnoreCase));
            if (i < 0) throw new Exception("AdjustEnvironment has no 'Production' value");
            return i;
        }
    }
}
