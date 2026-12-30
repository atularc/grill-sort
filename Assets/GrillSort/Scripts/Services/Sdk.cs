using System;
using IKame;
using IKame.Tracking;
using UnityEngine;

namespace GrillSort
{
    /// <summary>
    /// The game's only door to the iKame SDK v4.2.x (iKame Workspace, tab "SDK + Task"; "IKame SDK Documentation";
    /// tracking plan = the project_..._events json in the Drive "Tracking Files" folder). Gameplay calls these and never
    /// the SDK directly, so every call is written once, the way the doc shows it.
    /// <para>The SDK only runs when its PreloadScene started the app (phone builds). In the Editor (Game scene opened
    /// directly) and on the PC creative build there are no SDK services: <see cref="Live"/> is false and every call here
    /// does nothing, so the game plays exactly as before.</para>
    /// </summary>
    public static class Sdk
    {
        /// <summary>The SDK's services are registered (its PreloadScene ran).</summary>
        public static bool Live => IAdService.Exist;
        /// <summary>Cheat menu "No Ads": no interstitial, no banner, rewarded ads pay at once (iKame cheat spec).</summary>
        public static bool AdsOff;

        // ------------------------------------------------------------------ ads (doc: IAdService)
        /// <summary>
        /// Rewarded video. done(true) only when the reward was earned; done is called exactly once, from onClosed
        /// (doc: "resume the game there, not in onReceive"). Not ready: tracked as a missed opportunity, done(false).
        /// </summary>
        public static void ShowRewarded(string placement, Action<bool> done)
        {
            if (AdsOff || !Live) { done?.Invoke(AdsOff); return; }
            var ads = IAdService.Instance;
            if (!ads.IsRewardedVideoReady)
            {
                AdTrack.TrackEventAdOptMissing(placement, EAdFormat.RewardedVideo);
                done?.Invoke(false);
                return;
            }
            bool earned = false;
            ads.ShowRewardedVideo(placement, () => earned = true, () => done?.Invoke(earned));
        }

        /// <summary>
        /// Level interstitial (doc: time AND level rules from Remote Config "ikame_sdk_segment"; the SDK says no when a
        /// rule holds it back). done is always called once: at once when no ad shows, else when the ad closes.
        /// </summary>
        public static void ShowLevelInterstitial(EAdPlacementLevel placement, Action done)
        {
            if (AdsOff || !Live) { done?.Invoke(); return; }
            // IsInterstitialReady ignores level rules, so the return value of ShowInterstitial decides (doc)
            if (!IAdService.Instance.ShowInterstitial(placement, () => done?.Invoke())) done?.Invoke();
        }

        public static void ShowBanner() { if (!AdsOff && Live) IAdService.Instance.ShowBanner(); }
        public static void HideBanner() { if (Live) IAdService.Instance.HideBanner(); }
        public static bool BannerShowing => Live && IAdService.Instance.IsBannerShowing;

        // ------------------------------------------------------------------ force update (Aaron 2026-12-11)
        /// <summary>Remote Config key: the lowest version code that may play without the update prompt.</summary>
        public const string MinVersionKey = "min_version_code";

        /// <summary>Remote Config has finished its first fetch (false without the SDK).</summary>
        public static bool RemoteConfigReady => Live && IRemoteConfig.Exist && IRemoteConfig.Instance.IsDataFetched;

        /// <summary>An integer Remote Config value; <paramref name="fallback"/> without the SDK or if unset / not a number. Before the fetch: the last fetched value.</summary>
        public static int RemoteInt(string key, int fallback)
        {
            // before the fetch the SDK answers from its PlayerPrefs copy of the last fetch (or "" = fallback)
            if (!IRemoteConfig.Exist) return fallback;
            var s = IRemoteConfig.Instance.GetRemoteConfigData(key, "");
            return int.TryParse(s?.Trim(), out var v) ? v : fallback;
        }

        /// <summary>Remote Config key (2026-12-25): 1 / true = the four booster buttons; 0 / false / not set = no booster
        /// row (GameController.ApplyBoosterMode). The Settings button is there either way.</summary>
        public const string BoostersKey = "boosters_enabled";

        /// <summary>Remote Config key (2026-12-28): 1 / true = the win screen's x2-x5 bar and ad button; 0 / false / not set = only
        /// the normal coins and "Continue" (GameController.Win).</summary>
        public const string WinAdRewardKey = "win_ad_reward_enabled";

        /// <summary>A yes / no Remote Config value (1 / 0 or true / false); <paramref name="fallback"/> like <see cref="RemoteInt"/>.</summary>
        public static bool RemoteBool(string key, bool fallback)
        {
            if (!IRemoteConfig.Exist) return fallback;
            return ParseBool(IRemoteConfig.Instance.GetRemoteConfigData(key, ""), fallback);
        }

        public static bool ParseBool(string s, bool fallback)
        {
            s = s?.Trim();
            if (int.TryParse(s, out var v)) return v != 0;
            return bool.TryParse(s, out var b) ? b : fallback;
        }

        /// <summary>The installed build's version code (Android versionCode); -1 where it can't be read (Editor, PC).</summary>
        public static int VersionCode
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    using var ctx = UnityEngine.Android.AndroidApplication.currentContext;
                    using var pm = ctx.Call<AndroidJavaObject>("getPackageManager");
                    using var info = pm.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 0);
                    int code = info.Get<int>("versionCode");
                    if (code > 0) return code;
                }
                catch (Exception e) { Debug.LogWarning("[Sdk] versionCode: " + e.Message); }
                // our versions are 1.0.0.N with version code N (Store AAB menu bumps both)
                var parts = Application.version.Split('.');
                return int.TryParse(parts[parts.Length - 1], out var n) ? n : -1;
#else
                return -1;
#endif
            }
        }

        /// <summary>Opens the game's store page (Play Store app, else the web page).</summary>
        public static void OpenStorePage()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var uri = new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", "market://details?id=" + Application.identifier);
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW", uri);
                intent.Call<AndroidJavaObject>("addFlags", 0x10000000);   // FLAG_ACTIVITY_NEW_TASK
                UnityEngine.Android.AndroidApplication.currentActivity.Call("startActivity", intent);
                return;
            }
            catch (Exception) { }
#endif
            Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);
        }

        // Ad buttons appear from the level the segment config allows (doc: "Reward ad buttons (revive, item, x2 coin)").
        // Without the SDK (Editor / PC) they always show, as before.
        public static bool ReviveAdAllowed => !Live || UserProperty.GetLevelUnlock() >= SegmentConfigProvider.GetLevelReviveAds();
        public static bool ItemAdAllowed => !Live || UserProperty.GetLevelUnlock() >= SegmentConfigProvider.GetLevelItemAds();
        public static bool X2CoinAdAllowed => !Live || UserProperty.GetLevelUnlock() >= SegmentConfigProvider.GetLevelx2Coin();

        // ------------------------------------------------------------------ level track (doc 2. Level Track)
        /// <summary>Difficulty mode, snake_case (doc: easy, normal, hard, super_hard). iKame's curve "Very Hard" = Super Hard.</summary>
        public static string Mode(string tier) => tier switch
        {
            "Easy" => "easy", "Normal" => "normal", "Hard" => "hard", "Very Hard" => "super_hard", _ => null,
        };

        static LevelTrackScript WithMode(LevelTrackScript e, string mode) => mode != null ? e.SetMode(mode) : e;

        public static void LevelStart(int level, string mode)
        {
            if (!Live) return;
            WithMode(LevelTrack.CreateStartLevelEvent(level), mode).Track();
        }

        public static void LevelWin(int level, string mode, int seconds, bool usedBooster, bool viewedAds)
        {
            if (!Live) return;
            WithMode(LevelTrack.CreateWinLevelEvent(level), mode).SetDuration(seconds)
                .SetIsUseBooster(usedBooster).SetIsViewAds(viewedAds).Track();
        }

        /// <summary>Lost (gave up on the stuck popup) or, with surrender, quit with Restart.</summary>
        public static void LevelLose(int level, string mode, int seconds, int progress, string reason, bool surrender, bool usedBooster, bool viewedAds)
        {
            if (!Live) return;
            var e = WithMode(LevelTrack.CreateLoseLevelEvent(level), mode).SetDuration(seconds).SetProgress(progress)
                .SetIsUseBooster(usedBooster).SetIsViewAds(viewedAds);
            if (surrender) e = e.SetActionName(LevelTrackScript.ACTION_NAME._surrender);
            if (reason != null) e = e.SetLoseReason(reason);
            e.Track();
        }

        public static void Revive(int level, string mode, bool viewAds, string reason, string type)
        {
            if (!Live) return;
            WithMode(LevelTrack.CreateReviveEvent(level, viewAds), mode).SetReviveReason(reason).SetReviveType(type).Track();
        }

        // ------------------------------------------------------------------ boosters (doc 5. Booster Track)
        public static void BoosterIn(string booster, int count, string placement, bool viaAds = false)
        {
            if (!Live) return;
            var e = BoosterTrack.CreateBoosterInEvent(booster, count, placement);
            if (viaAds) e = e.SetViewAds(true);
            e.Track();
        }

        public static void BoosterUse(string booster)
        {
            if (!Live) return;
            BoosterTrack.CreateUseBoosterEvent(booster, "ingame").Track();
        }

        // ------------------------------------------------------------------ currency (doc 3. Hard Currency Track, 9. User Property)
        // group_placement values exactly as the doc lists them
        public const string AdsIn = "Ads IN", EventIn = "Event IN", IapIn = "IAP IN", GiftIn = "Gift IN";

        /// <summary>Coins in (value &gt; 0, with a group) or out (value &lt; 0).</summary>
        public static void Coins(int value, string placement, string group = null)
        {
            if (!Live || value == 0) return;
            HardCurrencyTrack.CreateHardCurrencyEvent(value, "coin", placement, group).Track();
        }

        /// <summary>Doc: "trigger this event whenever the hard currency variable changes" (value = the balance).</summary>
        public static void SetCoinBalance(int balance) { if (Live) UserProperty.SetHardCurrency(balance); }

        /// <summary>Doc: "call whenever a new level is unlocked; value = the highest unlocked level" (level ad rules read it).</summary>
        public static void SetLevelUnlock(int level) { if (Live) UserProperty.SetLevelUnlock(level); }

        // ------------------------------------------------------------------ UI / AppLovin (doc 8, 11)
        public static void UiClick(string button, string placement)
        {
            if (!Live) return;
            UITrack.CreateClickButtonEvent(button).SetPlacement(placement).Track();
        }

        /// <summary>Doc: "The player finishes the tutorial (call once)".</summary>
        public static void TutorialComplete()
        {
            if (!Live || PlayerPrefs.GetInt("ikame_tutorial_done", 0) == 1) return;
            PlayerPrefs.SetInt("ikame_tutorial_done", 1);
            AppLovinTrack.TutorialComplete();
        }

        // ------------------------------------------------------------------ loading screen (tracking plan: loading_screen)
        /// <summary>Tracking plan event "loading_screen": action_name start / end (+ duration, seconds). The SDK has no
        /// helper for it, so it goes through the SDK's Firebase tracking service.</summary>
        public static void LoadingScreen(bool end, int seconds = 0)
        {
            if (!Live || AntiCheat.IsCheater || !IFirebaseTracking.Exist) return;
            var p = end
                ? new[] { new Firebase.Analytics.Parameter("action_name", "end"), new Firebase.Analytics.Parameter("duration", seconds) }
                : new[] { new Firebase.Analytics.Parameter("action_name", "start") };
            IFirebaseTracking.Instance.LogEvent("loading_screen", p);
        }
    }

    /// <summary>Rewarded / interstitial through the SDK; the game's IAdsService (used by boosters, rescue, x2) points here.</summary>
    public sealed class IKameAds : IAdsService
    {
        public void Init() { }   // the SDK starts its ads itself (PreloadScene)
        public void ShowRewarded(string placement, Action<bool> done) => Sdk.ShowRewarded(placement, done);
        public void ShowInterstitial(string placement, Action done) => Sdk.ShowLevelInterstitial(EAdPlacementLevel.WinLevel, done);
    }
}
