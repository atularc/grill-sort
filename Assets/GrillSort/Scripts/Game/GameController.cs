using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GrillSort
{
    /// <summary>
    /// Runs the game on the scene the builder authored. Nothing is instantiated or loaded at runtime:
    /// it only toggles, re-skins and tweens objects that already exist in the Canvas.
    /// </summary>
    public sealed partial class GameController : MonoBehaviour
    {
        [Header("Data")]
        public GameArt art;
        public LevelBank bank;
        [Header("5-tier demo build (Aaron 2026-11-25)")]
        [Tooltip("Plays the 5 designed tier levels (Data/DemoLevelBank) as Level 1-5: Easy, Medium, Hard, Very Hard, Super Hard. Home and Daily Rewards are off; after level 5 it loops.")]
        public bool tierDemo = false;
        public LevelBank demoBank;
        bool DemoOn => tierDemo && demoBank != null && demoBank.levels.Count > 0;
        [Tooltip("Food size on trays of 5 only (1 = full tray width). User test 2026-11-26: food felt too big on trays of 5; trays of 4 stay full size and trays of 6 already shrink to fit. Changes live in Play mode.")]
        [Range(.7f, 1.1f)] public float foodSize = .88f;
        float FoodMulFor(int capacity) => capacity == 5 ? foodSize : 1f;
        public GameUi ui;
        public AudioManager audioManager;

        [Header("Rules")]
        [Tooltip("AnyWithAbove (default, client decision 2026-11-18): grab any piece, everything above comes along. TopGroup = classic Water Sort: the whole top run of the same food moves. SingleTop = only the top piece moves.")]
        public MoveRule moveRule = MoveRule.AnyWithAbove;
        [Tooltip("Cooking stages (2026-11-23): pieces are RAW while sorting; a finished tray flares up and the pieces turn GRILLED before they are served. Off = grilled food all the time (the client-approved look). OFF since the user's 2026-11-23 call: the food should look the same as before.")]
        public bool cookOnComplete = false;
        [Tooltip("Debug: play every serve flight at this time scale (e.g. 0.05) to look at it frame by frame. 0 = normal speed.")]
        public float serveSlowMotion = 0f;
        [Tooltip("Demo / review builds: only levels 1-10 can be played.")]
        public bool limitToTenLevels = false;
        [Tooltip("Free idle hint on levels <= 10 after this many seconds.")]
        public float idleHintSeconds = 6f;
        [Tooltip("Log every move / booster to the console (debugging).")]
        public bool verboseLog = false;

        public enum SelectStyle { Full, LiftOnly, LiftGrowShadow, HotGrill, FoodGlow, Spotlight }
        [Tooltip("How a picked-up piece looks. Full = lift+grow+float+floating shadow+hot grill. FoodGlow = warm glow under the piece (v5 mockup idea). Spotlight = other grills dim.")]
        public SelectStyle selectStyle = SelectStyle.Full;

        [Header("Testing")]
        [Tooltip("Start straight at Test Level instead of the saved level. Progress is not saved while this is on. Changing the number during Play mode loads that level right away.")]
        public bool useTestLevel = false;
        [Min(1)] public int testLevel = 1;
        int _loadedTestLevel = -1;

        public const float Lift = 70f;
        static readonly string[] BoosterPlacement = { "undo", "hint", "shuffle", "extra" };

        Board _board;
        LevelData _level;
        [Header("Loading screen")]
        [Tooltip("Show the loading screen between levels too (like the client's FishUp!), after Next on the win popup")]
        public bool loadingBetweenLevels = true;
        [Tooltip("Seconds the loading bar takes at game start")] public float loadingStartSeconds = 1.9f;
        [Tooltip("Seconds the loading bar takes between levels (shorter: our levels load instantly; set ~1.9 to match FishUp!)")]
        public float loadingBetweenSeconds = .7f;
        [Tooltip("Between levels the logo/mascot animations play this much faster (1 = same as the start screen)")]
        public float loadingBetweenSpeed = 2f;

        int _levelNumber, _moves, _served, _totalOrders, _skewers;
        int _nextAnimal;

        /// <summary>
        /// Mirror of the row on screen (tray stacks, orders, customer faces). The Board serves orders instantly; the view
        /// catches up one serve at a time (tray + customer leave, the rest slide left, the next tray slides in), so this
        /// keeps the faces with their trays while they slide.
        /// </summary>
        // hid: wrapped pieces (same length as stack); lockPlus1: food that unlocks this tray + 1 (0 = not locked)
        // serving: the tray is complete and waiting for / playing its serve; it stays in the row (and in the Board) until
        // the row slides, and no move may touch it
        struct VisTray { public int[] stack; public int target; public int face; public int who; public bool[] hid; public int lockPlus1; public int ice; public bool serving; }   // who: this customer's id (their mood + waiting time, GameController.Moods)
        readonly List<VisTray> _vis = new List<VisTray>();

        /// <summary>
        /// Completed trays waiting to be served, as row indexes, oldest first (Aaron 2026-11-27: "while a skewer is
        /// merging, players can't drag anymore"). A move only completes trays; <see cref="ServeRunner"/> plays the serves
        /// one by one while the player keeps playing. The Board drops a tray only at the moment its row slides (input is
        /// held for that ~0.35 s), so row index == Board index at every other moment.
        /// </summary>
        readonly List<int> _serveQueue = new List<int>();
        Coroutine _serveCo;
        /// <summary>Busy, or serves still to play: the Board is not settled (hints, boosters, stuck checks and autoplay wait).</summary>
        bool Settling => _busy || _serveCo != null;
        bool Serving(int g) => g >= 0 && g < _vis.Count && _vis[g].serving;
        int NextFace() => FaceOverride >= 0 ? FaceOverride % art.customers.Length : _nextAnimal++ % art.customers.Length;
        int _selected = -1, _selStart;
        bool _busy, _extraUsed, _won, _autoPlay;
        float _idle;
        /// <summary>True while the loading screen covers the game: the level intro, customers and tips wait for it.</summary>
        bool _loadingScreen;
        [Tooltip("Levels with the tutorial hand: it shows every move until the player makes it")]
        public int tutorialLevels = 2;
        Coroutine _hintCo, _tipCo, _toastCo;
        bool _tipSticky;   // the tutorial tip stays all level (demo / Hard tips don't)
        readonly Stack<(Board board, int moves)> _history = new Stack<(Board, int)>();
        int _shownCoins;
        int _activeCustomers;

        /// <summary>The loading screen or the home screen covers the game: the level intro, customers and tips wait.</summary>
        bool Covered => _loadingScreen || _homeUp;

        public int LevelNumber => _levelNumber;
        public bool Busy => Settling;
        public Board CurrentBoard => _board;

        // ------------------------------------------------------------------ setup
        [Tooltip("Show the game logo on the loading screen (user 2026-12-14: off for a while, back on the same day). Its size in the scene stays untouched.")]
        public bool showLoadingLogo = true;
        float _logoK = 1f;

        void Start()
        {
            Application.targetFrameRate = 60;
            ShowVersion();
            _logoK = ui.loadingLogo.localScale.x;   // the logo size set in the scene (user: 0.75); the animations scale relative to it
            ui.loadingLogo.gameObject.SetActive(showLoadingLogo);   // user 2026-12-14: "disable it for now" (its size stays as set)
            // iKame SDK: on phones its PreloadScene started the app, so ads go through it; Editor / PC keep the placeholder
            if (Sdk.Live) Services.Ads = new IKameAds();
            Services.Ads.Init();
            Sdk.SetLevelUnlock(SaveData.Level);
            Sdk.SetCoinBalance(SaveData.Coins);
            Haptics.Enabled = SaveData.Haptic;
            if (audioManager != null)
            {
                audioManager.Enabled = true;
                audioManager.MusicEnabled = true;
                audioManager.SetMusicSlider(SaveData.MusicVol);
                audioManager.SetSfxSlider(SaveData.SfxVol);
                audioManager.StartMusic(CurrentTrack());   // starts with the loading screen, fades in
            }

            for (int i = 0; i < ui.grills.Length; i++)
            {
                var gv = ui.grills[i];
                gv.index = i; gv.onTap = OnGrillTap;
                gv.onDragStart = OnDragStart; gv.onDragMove = OnDragMove; gv.onDragEnd = OnDragEnd;
            }
            ui.pauseButton.onClick.AddListener(() => { Click(); Sdk.UiClick("button_setting", "game_scene"); OpenPopup(ui.pausePopup, ui.pausePanel); RefreshPauseTexts(); });
            ui.pauseResume.onClick.AddListener(() => { Click(); ClosePopup(ui.pausePopup); });
            ui.pauseClose.onClick.AddListener(() => { Click(); ClosePopup(ui.pausePopup); });
            ui.pauseRestore.onClick.AddListener(() =>
            {
                Click();
                Services.Iap.Restore(ok => ShowMessage("Restore", ok ? "Your purchases are back!" : "There was nothing to restore."));
            });
            ui.pauseRestart.onClick.AddListener(() => { Click(); ClosePopup(ui.pausePopup); Sdk.UiClick("button_restart", "settings_popup"); LeaveLevel(true, null); });
            // v2.1 settings: on/off tiles (Skewer Jam). Off = volume 0; on = the default level back.
            ui.pauseSound.onClick.AddListener(() => ToggleSound("settings_popup"));
            ui.pauseMusic.onClick.AddListener(() => ToggleMusic("settings_popup"));
            ui.pauseHaptics.onClick.AddListener(() => ToggleVibration("settings_popup"));
            for (int i = 0; i < ui.boosters.Length; i++) { int k = i; ui.boosters[i].onClick.AddListener(() => UseBooster(k)); }
            // stuck popup (Continue? -> rescue with coins or an ad; X -> Give up page)
            ui.stuckBuy.onClick.AddListener(() =>
            {
                if (SaveData.Coins < StuckPriceFor) { Toast("Not enough coins"); Shake(ui.stuckBuy.transform); return; }
                Click();
                SaveData.Coins -= StuckPriceFor; _shownCoins = SaveData.Coins; ui.coinText.text = _shownCoins.ToString("N0");
                Sdk.Coins(-StuckPriceFor, "revive");
                Sdk.Revive(_levelNumber, LevelMode, false, "stuck", RescueType);
                ClosePopup(ui.stuckPopup); Rescue(StuckPriceFor);
            });
            ui.stuckAd.onClick.AddListener(() =>
            {
                Click(); ClosePopup(ui.stuckPopup);
                Sdk.UiClick("button_revive_ad", "stuck_popup");
                Services.Ads.ShowRewarded("stuck_rescue", ok =>
                {
                    if (!ok) { StuckLater(); return; }
                    _viewedAd = true;
                    Sdk.Revive(_levelNumber, LevelMode, true, "stuck", RescueType);
                    Rescue();
                });
            });
            ui.stuckUndo.onClick.AddListener(() => { Click(); ClosePopup(ui.stuckPopup); DoUndo(); _stuckShown = false; });
            ui.stuckClose.onClick.AddListener(() => { Click(); ShowStuckPage(false); });
            ui.stuckKeep.onClick.AddListener(() => { Click(); ShowStuckPage(true); });
            ui.stuckRetry.onClick.AddListener(() =>
            {
                Click(); ClosePopup(ui.stuckPopup);
                Sdk.UiClick("button_retry", "stuck_popup");
                LeaveLevel(false, "stuck");
            });
            ui.winNext.onClick.AddListener(() => { if (_won && !_claiming) Sdk.UiClick("button_claim", "win_popup"); CollectWin(1, ui.winNext.transform); });
            // "Claim xN": the pointer stops on press, the multiplier under it is what the ad pays
            ui.winDouble.onClick.AddListener(() =>
            {
                if (_claiming || !_won) return;
                _pointerRun = false;
                int m = _winMult;
                Sdk.UiClick("button_claim_x" + m, "win_popup");
                Services.Ads.ShowRewarded("win_double", ok => { if (ok) _viewedAd = true; CollectWin(ok ? m : 1, ui.winDouble.transform); });
            });
            ui.messageOk.onClick.AddListener(() => { Click(); ClosePopup(ui.messagePopup); });
            if (ui.updatePopup != null)
            {
                ui.updateLater.onClick.AddListener(() => { Click(); Sdk.UiClick("button_later", "update_popup"); ClosePopup(ui.updatePopup); });
                // the popup stays: coming back from the store without updating still leaves "Later"
                ui.updateNow.onClick.AddListener(() => { Click(); Sdk.UiClick("button_update", "update_popup"); Sdk.OpenStorePage(); });
            }
            InitMeta();
            InitV2();
            InitCheats();   // PC creative build only (F12); empty on phones

            foreach (var p in new[] { ui.winPopup, ui.pausePopup, ui.stuckPopup, ui.messagePopup }) HidePopupNow(p);
            if (ui.updatePopup != null) HidePopupNow(ui.updatePopup);
            foreach (var p in MetaPopups) HidePopupNow(p);
            ui.tip.alpha = 0f; ui.toast.alpha = 0f;
            _shownCoins = SaveData.Coins;
            ui.coinText.text = _shownCoins.ToString("N0");

            int start = SaveData.Level;
            if (useTestLevel) start = Mathf.Max(1, testLevel);
            else if (limitToTenLevels && start > 10) start = 1;
            // installed over a normal build, the saved level can be far past 5: the demo starts again at Level 1
            if (!useTestLevel && DemoOn && start > demoBank.levels.Count) start = 1;
            _loadedTestLevel = useTestLevel ? start : -1;
            ui.hand.gameObject.SetActive(false);
            _loadingScreen = ui.loading != null;
            if (UseHome(start)) ShowHomeNow();   // the loading screen lifts onto the home screen (the level waits behind it)
            else HideHomeNow();
            LoadLevel(start);   // set up behind the loading screen; the intro plays when it lifts
            if (_loadingScreen) { _appLoadT0 = Time.realtimeSinceStartup; Sdk.LoadingScreen(false); StartCoroutine(LoadingScreen()); }
            else audioManager.SetAmbience(art.sizzleLoop, true);
            // the real banner replaces the placeholder strip (its space stays reserved at the bottom)
            if (Sdk.Live)
            {
                // keep the brown banner band (Skewer Jam: the band is there with or without an ad); the SDK's banner sits on it.
                // Only our placeholder creative and its red x go (Remove Ads has no IAP yet).
                if (ui.bannerPlaceholder != null) ui.bannerPlaceholder.SetActive(false);
                if (ui.bannerRemove != null) ui.bannerRemove.gameObject.SetActive(false);
                ui.StartCoroutine(KeepBanner());
            }
            ui.StartCoroutine(CheckForceUpdate());
        }

        /// <summary>The version lines (loading screen, Settings) are written by the scene builder, so they went stale on every
        /// version bump (1.0.0.5 still said 1.0.0.4): always show this build's own version.</summary>
        void ShowVersion()
        {
            void Set(Transform t, string s) { if (t != null && t.TryGetComponent<TMP_Text>(out var x)) x.text = s; }
            Set(ui.loadingBg != null ? ui.loadingBg.transform.Find("Version") : null, "Version: " + Application.version);
            Set(ui.pausePanel != null ? ui.pausePanel.Find("Version") : null, "Version " + Application.version);
        }

        /// <summary>
        /// Force update (iKame QA "Force Update" check; Aaron 2026-12-11: Remote Config key min_version_code = a version
        /// code, skippable for now). Once per launch: waits for Remote Config (20 s at most, like the SDK), then, if this
        /// build's version code is lower, shows the update popup as soon as no loading screen or other popup is up.
        /// Runs on GameUi so LoadLevel's StopAllCoroutines can't end it.
        /// </summary>
        bool _updateChecked, _updateNeeded, _updateShown;

        IEnumerator CheckForceUpdate()
        {
            if (ui.updatePopup == null) { _updateChecked = true; yield break; }
            // the SDK's services come up with its PreloadScene; none in the Editor / on PC (gives up after 10 s)
            float t0 = Time.realtimeSinceStartup;
            while (!Sdk.Live && Time.realtimeSinceStartup - t0 < 10f) yield return null;
            int mine = Sdk.Live ? Sdk.VersionCode : -1;
            if (mine <= 0) { _updateChecked = true; yield break; }
            // the last fetch's value (the SDK keeps it) counts at once; otherwise wait for this launch's fetch, with no
            // time limit (the first launch shows the consent form before Firebase fetches)
            while (true)
            {
                bool fetched = Sdk.RemoteConfigReady;
                int min = Sdk.RemoteInt(Sdk.MinVersionKey, 0);
                if (min > mine) { _updateNeeded = true; Debug.Log($"[Update] min_version_code {min} > this build {mine}"); break; }
                if (fetched) break;
                yield return new WaitForSecondsRealtime(.25f);
            }
            _updateChecked = true;
            if (!_updateNeeded) yield break;
            // the loading screen normally shows it; Remote Config answered after the game started: next quiet moment
            while (_loadingScreen && _appLoadT0 >= 0f) yield return null;
            if (_updateShown) yield break;
            while (Covered || AnyPopupOpen()) yield return null;
            if (_updateShown) yield break;
            _updateShown = true;
            ShowUpdatePopup();
        }

        void ShowUpdatePopup() => OpenPopup(ui.updatePopup, ui.updatePanel);

        /// <summary>The Claim button's place in the scene (two-button layout); it moves to the middle when "Claim xN" is hidden.</summary>
        Vector2? _winNextHome, _stuckBuyHome;

        /// <summary>
        /// The SDK creates its banner only after AppLovin MAX has started (seconds after launch, after the consent popup on a
        /// first run) and silently ignores a ShowBanner before that. So ask again every 2 s until the banner really shows;
        /// it also comes back if it ever disappears. Runs on GameUi so LoadLevel's StopAllCoroutines can't end it.
        /// </summary>
        IEnumerator KeepBanner()
        {
            // no banner while a loading screen is up (Skewer Jam): hidden as soon as it shows, back as soon as it lifts
            var wait = new WaitForSecondsRealtime(.1f);
            float nextShow = 0f;
            while (true)
            {
                bool loading = ui.loading != null && ui.loading.gameObject.activeInHierarchy;
                if (loading || Sdk.AdsOff) { if (Sdk.BannerShowing) Sdk.HideBanner(); nextShow = 0f; }
                else if (!Sdk.BannerShowing && Time.realtimeSinceStartup >= nextShow)
                {
                    Sdk.ShowBanner();
                    nextShow = Time.realtimeSinceStartup + 2f;   // MAX ignores a ShowBanner before it has started: ask again in 2 s
                }
                yield return wait;
            }
        }

        /// <summary>When the app's first loading screen started (tracking plan: loading_screen end carries its duration); -1 after.</summary>
        float _appLoadT0 = -1f;

        // ------------------------------------------------------------------ iKame SDK level track state
        float _levelT0;
        bool _usedBooster, _viewedAd;
        string LevelMode => Sdk.Mode(_level != null ? _level.tier : null);
        int LevelSeconds => Mathf.RoundToInt(Time.realtimeSinceStartup - _levelT0);
        /// <summary>Progress in percent: orders served of the level's orders.</summary>
        int LevelProgress => _totalOrders > 0 ? Mathf.Clamp(Mathf.RoundToInt(100f * _served / _totalOrders), 0, 100) : 0;

        /// <summary>Lose / quit event, then the SDK's level interstitial (it decides by its rules), then the reload.</summary>
        void LeaveLevel(bool surrender, string reason)
        {
            Sdk.LevelLose(_levelNumber, LevelMode, LevelSeconds, LevelProgress, reason, surrender, _usedBooster, _viewedAd);
            int n = _levelNumber;
            Sdk.ShowLevelInterstitial(surrender ? IKame.EAdPlacementLevel.QuitLevel : IKame.EAdPlacementLevel.LoseLevel, () => LoadLevel(n));
        }

        /// <summary>A booster use is paid: one off the count, booster_out tracked.</summary>
        void ChargeBooster(int i)
        {
            SaveData.SetBooster(i, SaveData.Booster(i) - 1);
            RefreshBoosters();
            _usedBooster = true;
            Sdk.BoosterUse(BoosterPlacement[i]);
        }

        // ------------------------------------------------------------------ loading screen
        // Like the client's other game (2026-11-21): themed background, the logo drops in letter by letter, food hops onto
        // a skewer while the bar fills, then the skewer flies off, the letters pop away and the game shows.
        IEnumerator LoadingScreen() => LoadingScreen(loadingStartSeconds);

        /// <summary>
        /// Between levels (user 2026-11-21, like FishUp!): the loading screen fades in over the finished level, the next
        /// level is set up behind it, then the usual loading sequence plays and lifts. Runs on <see cref="GameUi"/>
        /// because LoadLevel stops every coroutine on this component.
        /// </summary>
        IEnumerator AfterLoading(float delay, System.Action then)
        {
            while (Covered) yield return null;
            yield return new WaitForSeconds(delay);
            then();
        }

        IEnumerator LoadingBetween(int next)
        {
            var L = ui.loading;
            L.gameObject.SetActive(true); L.alpha = 0f; L.blocksRaycasts = true;
            audioManager.SetAmbience(art.sizzleLoop, false);
            ui.loadingLogo.localScale = Vector3.zero; ui.loadingMascot.localScale = Vector3.zero;
            ui.loadingBarFill.gameObject.SetActive(false);
            yield return Tween.Fade(L, 1f, .3f);
            _loadingScreen = true;
            LoadLevel(next);   // behind the screen; the intro waits for _loadingScreen
            StartCoroutine(LoadingScreen(loadingBetweenSeconds, loadingBetweenSpeed));
        }

        IEnumerator LoadingScreen(float barSeconds, float speed = 1f)
        {
            var L = ui.loading;
            L.gameObject.SetActive(true); L.alpha = 1f; L.blocksRaycasts = true;
            var theme = art.ThemeForLevel(_levelNumber);
            ui.loadingBg.sprite = theme.loadingArt != null ? theme.loadingArt : art.loadingKeyArt;   // per theme / season, or the default scene
            var logo = ui.loadingLogo; var mascot = ui.loadingMascot;
            var mascotHome = mascot.anchoredPosition;
            logo.localScale = Vector3.zero;
            mascot.localScale = Vector3.zero;
            GrillView.SetAlpha(ui.loadingRays, 0f);
            ui.loadingBarFill.sizeDelta = new Vector2(0f, ui.loadingBarFill.sizeDelta.y);
            ui.loadingBarFill.gameObject.SetActive(false);
            var ambient = StartCoroutine(LoadingAmbient());

            // in: the logo drops in with a squash, the mascot pops up next to it
            yield return new WaitForSeconds(.15f / speed);
            // silent loading screen (user 2026-12-05): audioManager.Play(art.pop, .8f, .85f);
            StartCoroutine(Tween.Run(.5f / speed, k => GrillView.SetAlpha(ui.loadingRays, k * .22f)));
            if (HasLogoParts)
                yield return LogoBuild(speed);   // Foodie Fever-style build-up: backing, letters, words, foods
            else
            {
                StartCoroutine(Tween.Run(.55f / speed, k =>
                {
                    float s = Ease.OutBack(k, 2.2f);
                    float sq = Mathf.Sin(k * Mathf.PI * 2f) * .08f * (1f - k);   // squash and stretch as it lands
                    logo.localScale = new Vector3(s * (1f + sq), s * (1f - sq), 1f) * _logoK;
                }));
                yield return new WaitForSeconds(.45f / speed);
            }
            // silent loading screen (user 2026-12-05): audioManager.Play(art.pop, .7f, 1.25f);
            StartCoroutine(Tween.Run(.4f / speed, k => { float s = Ease.OutBack(k, 2.5f); mascot.localScale = new Vector3(s, s, 1f); }));
            yield return new WaitForSeconds(.4f / speed);
            var idle = StartCoroutine(LoadingIdle(logo, mascot, mascotHome));

            // the bar fills
            float dur = Mathf.Max(.3f, barSeconds);
            float t = 0f, minW = ui.loadingBarFill.sizeDelta.y;   // the fill's rounded ends need at least its height
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Ease.InOutCubic(Mathf.Clamp01(t / dur));
                ui.loadingBarFill.gameObject.SetActive(p > .02f);
                ui.loadingBarFill.sizeDelta = new Vector2(Mathf.Lerp(minW, ui.loadingBarMax, p), ui.loadingBarFill.sizeDelta.y);
                yield return null;
            }
            yield return new WaitForSeconds(.35f / speed);
            // force update (Google's in-app update guidance: check at launch, before play): the app's first loading
            // screen holds at 100% until Remote Config says (6 s at most), and the update popup opens over it. The
            // game starts only after "Later". No SDK (Editor / PC) = no wait.
            if (_appLoadT0 >= 0f)
            {
                float until = Time.realtimeSinceStartup + 6f;
                while (!_updateChecked && Sdk.Live && Time.realtimeSinceStartup < until) yield return null;
                if (_updateNeeded && !_updateShown)
                {
                    _updateShown = true;
                    ShowUpdatePopup();
                    while (IsOpen(ui.updatePopup)) yield return null;
                }
            }
            StopCoroutine(idle);

            // out: the mascot hops off screen, the logo pops away, then fade into the game
            // silent loading screen (user 2026-12-05): audioManager.Play(art.whoosh, .8f, .9f);
            StartCoroutine(MascotOff(mascot, mascotHome));
            StartCoroutine(Tween.Delay(.2f / speed, () => StartCoroutine(Tween.Run(.3f / speed, k =>
            {
                float s = k < .3f ? 1f + k * .4f : Mathf.Lerp(1.12f, 0f, (k - .3f) / .7f);
                logo.localScale = new Vector3(s, s, 1f) * _logoK;
            }))));
            yield return new WaitForSeconds(.55f / speed);
            if (_appLoadT0 >= 0f) ApplyBoosterMode();   // Remote Config has usually answered by now; nobody has played yet
            _loadingScreen = false;   // the level intro starts under the fade
            if (_appLoadT0 >= 0f) { Sdk.LoadingScreen(true, Mathf.RoundToInt(Time.realtimeSinceStartup - _appLoadT0)); _appLoadT0 = -1f; }
            audioManager.SetAmbience(art.sizzleLoop, true);   // soft grill sizzle under the music while playing
            yield return Tween.Fade(L, 0f, .35f / speed);
            StopCoroutine(ambient);
            L.blocksRaycasts = false;
            L.gameObject.SetActive(false);
            mascot.anchoredPosition = mascotHome; mascot.localRotation = Quaternion.identity;
            logo.localScale = new Vector3(_logoK, _logoK, 1f); logo.localRotation = Quaternion.identity;
            ResetLogoParts(1f);
        }

        // ---- the loading logo, built up piece by piece (user 2026-12-13, after Foodie Fever's: "this part animates
        // good, not ours"): the backing pops, SIZZLE jumps up letter by letter, the whole word wobbles, STREAK slams in
        // from big, the SORT foods drop onto the skewer one by one, then the logo gives one rubbery squash.
        bool HasLogoParts => ui.loadingLogoParts != null && ui.loadingLogoParts.Length > 0;
        Vector2[] _logoHome;

        void ResetLogoParts(float scale)
        {
            if (!HasLogoParts) return;
            if (_logoHome == null)
            {
                _logoHome = new Vector2[ui.loadingLogoParts.Length];
                for (int i = 0; i < _logoHome.Length; i++) _logoHome[i] = ui.loadingLogoParts[i].anchoredPosition;
            }
            for (int i = 0; i < _logoHome.Length; i++)
            {
                var rt = ui.loadingLogoParts[i];
                rt.anchoredPosition = _logoHome[i]; rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one * scale;
                var g = rt.GetComponent<Graphic>(); var c = g.color; c.a = 1f; g.color = c;
            }
        }

        IEnumerator LogoBuild(float speed)
        {
            var logo = ui.loadingLogo; var parts = ui.loadingLogoParts; var rows = ui.loadingLogoRows;
            ResetLogoParts(0f);
            float T(float x) => x / speed;
            // 1. the backing pops in with a squash
            StartCoroutine(Tween.Run(T(.38f), k =>
            {
                float s = Ease.OutBack(k, 2.2f);
                float sq = Mathf.Sin(k * Mathf.PI * 2f) * .07f * (1f - k);
                logo.localScale = new Vector3(s * (1f + sq), s * (1f - sq), 1f) * _logoK;
            }));
            int[] idx = new int[3];
            for (int i = 0; i < parts.Length; i++)
            {
                int row = rows[i], j = idx[row]++;
                var rt = parts[i]; var home = _logoHome[i];
                if (row == 0)
                {
                    // 2. SIZZLE: each letter jumps up off the plate, turning upright, with an overshoot
                    float tilt = (j % 2 == 0 ? -1f : 1f) * 14f;
                    StartCoroutine(Tween.Delay(T(.22f + .075f * j), () => StartCoroutine(Tween.Run(T(.34f), k =>
                    {
                        float s = Ease.OutBack(k, 2.8f);
                        rt.localScale = new Vector3(s, s, 1f);
                        rt.anchoredPosition = home + new Vector2(0f, -70f * (1f - Ease.OutCubic(k)));
                        rt.localRotation = Quaternion.Euler(0f, 0f, tilt * (1f - Ease.OutCubic(k)));
                    }))));
                }
                else if (row == 1)
                {
                    // 3. STREAK slams in from big, fading in fast
                    var g = rt.GetComponent<Graphic>();
                    StartCoroutine(Tween.Delay(T(.78f + .045f * j), () => StartCoroutine(Tween.Run(T(.3f), k =>
                    {
                        float s = Mathf.LerpUnclamped(2f, 1f, Ease.OutBack(k, 1.6f));
                        rt.localScale = new Vector3(s, s, 1f);
                        var c = g.color; c.a = Mathf.Clamp01(k * 3f); g.color = c;
                    }))));
                }
                else
                {
                    // 4. the foods drop onto the skewer with a bounce and a squash as they land
                    StartCoroutine(Tween.Delay(T(1.08f + .1f * j), () => StartCoroutine(Tween.Run(T(.42f), k =>
                    {
                        float drop = 1f - Ease.OutBack(Mathf.Clamp01(k / .7f), 2.4f);
                        rt.anchoredPosition = home + new Vector2(0f, 150f * drop);
                        float land = k < .55f ? 0f : Mathf.Sin((k - .55f) / .45f * Mathf.PI) * .12f;
                        float s = Mathf.Clamp01(k * 4f);
                        rt.localScale = new Vector3(s * (1f + land), s * (1f - land), 1f);
                    }))));
                }
            }
            // the whole SIZZLE word wobbles once its letters are in
            StartCoroutine(Tween.Delay(T(.95f), () => StartCoroutine(Tween.Run(T(.4f), k =>
            {
                logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 2f) * 3.5f * (1f - k));
            }))));
            yield return new WaitForSeconds(T(1.65f));
            // 5. one rubbery squash of the finished logo
            yield return Tween.Run(T(.28f), k =>
            {
                float sq = Mathf.Sin(k * Mathf.PI * 2f) * .05f * (1f - k);
                logo.localScale = new Vector3(1f + sq, 1f - sq, 1f) * _logoK;
            });
            ResetLogoParts(1f);
        }

        /// <summary>While loading: the logo breathes and sways a little, the mascot bounces and waves.</summary>
        IEnumerator LoadingIdle(RectTransform logo, RectTransform mascot, Vector2 mascotHome)
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float b = 1f + Mathf.Sin(t * 2.6f) * .025f;
                logo.localScale = new Vector3(b, b, 1f) * _logoK;
                logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 1.5f);
                if (HasLogoParts && _logoHome != null)
                    for (int i = 0; i < ui.loadingLogoParts.Length; i++)   // a slow wave runs through the letters / foods
                    {
                        float w = Mathf.Sin(t * 3.2f - _logoHome[i].x * .012f);
                        ui.loadingLogoParts[i].anchoredPosition = _logoHome[i] + new Vector2(0f, w * (ui.loadingLogoRows[i] == 2 ? 3f : 4.5f));
                    }
                float hop = Mathf.Abs(Mathf.Sin(t * 4.2f));
                mascot.anchoredPosition = mascotHome + new Vector2(0f, hop * 34f);
                float sq = (1f - hop) * .08f;   // squash on landing
                mascot.localScale = new Vector3(1f + sq, 1f - sq, 1f);
                mascot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 4.2f) * 5f);
                yield return null;
            }
        }

        /// <summary>The mascot crouches, then hops off to the right in two bounces.</summary>
        IEnumerator MascotOff(RectTransform m, Vector2 home)
        {
            yield return Tween.Run(.12f, k => m.localScale = new Vector3(1f + k * .12f, 1f - k * .14f, 1f));
            yield return Tween.Run(.55f, k =>
            {
                float x = k * 900f;
                float y = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 160f * (1f - k * .3f);
                m.anchoredPosition = home + new Vector2(x, y);
                m.localScale = Vector3.one;
                m.localRotation = Quaternion.Euler(0f, 0f, -k * 25f);
            }, Ease.InCubic);
        }

        /// <summary>
        /// The loading art may be cropped off one side more than the other (its pivot x, e.g. the street cart keeps its
        /// left side): the logo, the bar and the version line are anchored to the art, so they are moved back to the
        /// SCREEN's centre line here (anchors only; the tweens use anchoredPosition).
        /// </summary>
        void CenterLoadingUi()
        {
            var bg = ui.loadingBg.rectTransform;
            var par = bg.parent as RectTransform;
            float wb = bg.rect.width, w = par != null ? par.rect.width : wb;
            if (wb <= 1f) return;
            float ax = .5f + (bg.pivot.x - .5f) * Mathf.Max(0f, wb - w) / wb;
            void Fix(RectTransform rt)
            {
                if (rt == null || rt.parent != bg) return;
                rt.anchorMin = new Vector2(ax, rt.anchorMin.y); rt.anchorMax = new Vector2(ax, rt.anchorMax.y);
            }
            Fix(ui.loadingLogo);
            Fix(ui.loadingBarFill != null ? ui.loadingBarFill.parent as RectTransform : null);
            Fix(bg.Find("Version") as RectTransform);
        }

        /// <summary>Loading screen life: turning rays, steam and embers off the painted grill, twinkling sparkles.</summary>
        IEnumerator LoadingAmbient()
        {
            var st = ui.loadingSteam; var em = ui.loadingEmbers; var sp = ui.loadingSparkles;
            var stHome = new Vector2[st.Length]; var emHome = new Vector2[em.Length];
            for (int i = 0; i < st.Length; i++) stHome[i] = st[i].rectTransform.anchoredPosition;
            for (int i = 0; i < em.Length; i++) emHome[i] = em[i].rectTransform.anchoredPosition;
            var rays = ui.loadingRays.rectTransform;
            // snow (2026-12-13): each flake falls the full height of the art in 6-10 s with a slow sway, then starts over
            var sn = ui.loadingSnow ?? new Image[0];
            var snHome = new Vector2[sn.Length];
            for (int i = 0; i < sn.Length; i++) snHome[i] = sn[i].rectTransform.anchoredPosition;
            float artH = ui.loadingBg.rectTransform.rect.height;
            float t = 0f;
            var hero = ui.loadingHero;   // her own layer (2026-12-13): rises in from behind the table, then breathes
            Vector2 heroHome = hero != null ? hero.anchoredPosition : Vector2.zero;
            var leaves = ui.loadingLeaves ?? new RectTransform[0];   // palm leaves in a soft sea breeze (2026-12-14)
            var lights = ui.loadingLights ?? new Image[0];           // street cart bulbs (2026-12-14)
            while (true)
            {
                t += Time.deltaTime;
                CenterLoadingUi();
                for (int i = 0; i < leaves.Length; i++)
                {
                    float side = leaves[i].pivot.x < .5f ? 1f : -1f, ph = i * 1.9f;
                    // a slow gust + a quicker flutter; the fronds bend down / outward and back
                    float a = Mathf.Sin(t * 1.05f + ph) * 2.4f + Mathf.Sin(t * 2.6f + ph * 1.7f) * .8f;
                    if (leaves[i].name.Contains("_tree_"))
                    {
                        // street tree crowns run off the screen edge (user 2026-12-14: turning them showed the cut edge):
                        // they only stretch / squash from that edge, so it never leaves the border
                        leaves[i].localScale = new Vector3(1f + a * .011f, 1f - a * .004f, 1f);
                        continue;
                    }
                    leaves[i].localRotation = Quaternion.Euler(0f, 0f, -side * a);
                    float sq = Mathf.Sin(t * 1.6f + ph) * .012f;
                    leaves[i].localScale = new Vector3(1f + sq, 1f - sq * .6f, 1f);
                }
                if (hero != null)
                {
                    if (ui.loadingHeroRises)
                    {
                        float k = Ease.OutBack(Mathf.Clamp01(t / .55f));
                        hero.anchoredPosition = heroHome + new Vector2(0f, (1f - k) * -90f);
                    }
                    else   // the street vendor (2026-12-14): stays at the grill, sways a little while she works
                        hero.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 1.1f + Mathf.Sin(t * 3.1f) * .35f);
                    float br = Mathf.Sin(t * 2.4f) * .012f;
                    hero.localScale = new Vector3(1f - br * .5f, 1f + br, 1f);
                }
                for (int i = 0; i < lights.Length; i++)
                {
                    // string-light bulbs: a soft glow that breathes, each out of step, now and then a brighter flicker
                    float ph = t * (1.1f + (i % 4) * .23f) + i * 1.7f;
                    float a = .38f + Mathf.Sin(ph) * .22f + Mathf.Max(0f, Mathf.Sin(ph * 2.7f + i)) * .25f;
                    GrillView.SetAlpha(lights[i], a);
                    lights[i].rectTransform.localScale = Vector3.one * (.9f + a * .3f);
                }
                for (int i = 0; i < sn.Length; i++)
                {
                    float ph = (t / (6f + (i % 5)) + i * .173f) % 1f;
                    sn[i].rectTransform.anchoredPosition = snHome[i] + new Vector2(Mathf.Sin(t * .8f + i * 1.7f) * 24f, -ph * artH);
                    float fade = Mathf.Min(1f, Mathf.Min(ph, 1f - ph) * 6f);
                    GrillView.SetAlpha(sn[i], fade * (.55f + (i % 3) * .15f));
                }
                rays.localRotation = Quaternion.Euler(0f, 0f, -t * 10f);
                for (int i = 0; i < st.Length; i++)
                {
                    // a puff: rises slowly, drifts and curls, spreads out and thins away (2.6-3.4 s each, out of step)
                    float ph = (t / (2.6f + (i % 3) * .4f) + i * .37f) % 1f;
                    float curl = Mathf.Sin(ph * 5f + i * 2.1f) * 22f * ph + Mathf.Sin(t * .7f + i) * 10f;
                    st[i].rectTransform.anchoredPosition = stHome[i] + new Vector2(curl, ph * 330f);
                    float sc = .75f + ph * 1.35f;
                    st[i].rectTransform.localScale = new Vector3(sc * (1f + ph * .25f), sc, 1f);
                    st[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(ph * 3f + i) * 12f);
                    GrillView.SetAlpha(st[i], Mathf.Sin(Mathf.Sqrt(ph) * Mathf.PI) * .85f);
                }
                for (int i = 0; i < em.Length; i++)
                {
                    float ph = (t * (.35f + (i % 3) * .08f) + i * .137f) % 1f;
                    em[i].rectTransform.anchoredPosition = emHome[i] + new Vector2(Mathf.Sin((t * 1.7f + i) * 1.3f) * 22f, ph * 300f);
                    GrillView.SetAlpha(em[i], Mathf.Sin(ph * Mathf.PI) * .95f);
                }
                for (int i = 0; i < sp.Length; i++)
                {
                    float ph = (t * .7f + i * .19f) % 1f;
                    var rt = sp[i].rectTransform;
                    float a = ph < .5f ? Mathf.Sin(ph * 2f * Mathf.PI) : 0f;
                    rt.localScale = Vector3.one * (.5f + a * .6f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, t * 60f + i * 40f);
                    GrillView.SetAlpha(sp[i], Mathf.Max(0f, a));
                }
                yield return null;
            }
        }

        public void LoadLevel(int number)
        {
            StopAllCoroutines();
            _serveCo = null; _serveQueue.Clear();
            _hintCo = _tipCo = null;
            _selectCo = _selectGlowCo = null;
            _handCo = null; HideHand();
            _stuckCheckId++; _stuckShown = false; _deadMoves = -1;   // cancel a pending stuck check from the previous level
            if (!_loadingScreen && audioManager != null) audioManager.SetAmbience(art.sizzleLoop, true);   // e.g. Restart / no loading screen
            // a level load can come while the win / stuck popup is still animating in (StopAllCoroutines above cuts the
            // pop-ins short): close them now and put every popped element back to full size, so nothing stays stuck
            // half-open with a hidden "Next" button (2026-11-21)
            foreach (var pp in new[] { ui.winPopup, ui.stuckPopup }) HidePopupNow(pp);
            foreach (var t in new Transform[] { ui.winWord, ui.winBubble, ui.winMultBar, ui.winDouble.transform, ui.winNext.transform }) t.localScale = Vector3.one;
            _pointerRun = false; _claiming = false;
            // the coroutines that clear these were just stopped: a hint / shuffle still searching when the level changed
            // used to leave the flag on for good, and that booster did nothing for the rest of the session (2026-12-01)
            _hintSearching = false; _shuffling = false;
            foreach (var b in ui.boosters) b.transform.localScale = Vector3.one;   // a bounce cut short
            _levelNumber = Mathf.Max(1, number);
            if (DemoOn) _level = demoBank.levels[(_levelNumber - 1) % demoBank.levels.Count];
            else
            {
                _level = bank.Get(_levelNumber, moveRule);
                bank.Prefetch(_levelNumber + 1, moveRule); // past the baked levels: generate the next one in the background
            }
            _board = _level.ToBoard();
            _skewers = _board.SkewerCount;
            StartPlan();
            GrillView.SizeMul = FoodMulFor(_board.Capacity);
            GrillView.SetCapacity(_board.Capacity);
            _dragging = false;
            _moves = 0; _served = 0; _selected = -1; _busy = false; _extraUsed = false; _won = false; _idle = 0f;
            _history.Clear();
            _totalOrders = _board.OrdersLeft;   // row + queue
            _nextAnimal = (_levelNumber * 3) % art.customers.Length; // different faces from level to level
            _vis.Clear();
            _moods.Clear();
            int firstRow = 0;
            for (int s = 0; s < _skewers; s++)
            {
                int t0 = _board.Target(s);
                // the first customers don't all lose patience at the same moment: each one starts a few seconds later
                _vis.Add(new VisTray { stack = _board.Stack(s), target = t0, face = t0 >= 0 ? NextFace() : -1, who = t0 >= 0 ? NewCustomer(-patienceStagger * firstRow++) : 0, hid = _board.HiddenStack(s), lockPlus1 = _board.Lock(s) + 1, ice = _board.Ice(s) });
            }

            ApplyTheme();
            FillTopSign();

            for (int i = 0; i < ui.grills.Length; i++)
            {
                var g = ui.grills[i];
                bool on = i < _skewers;
                g.gameObject.SetActive(on);
                if (!on) continue;
                g.ResetFx();
                g.rect.localScale = Vector3.one;   // trays that left last level were shrunk to 0
                g.helper = _board.Target(i) < 0;   // free tray (Extra tray booster): no customer, steel frame
                g.cellFood = _board.Target(i) >= 0 ? art.foods[_board.Target(i)] : null;   // fixed spots sized for the order
                g.SetLit(false, art);
                g.Show(_board.Stack(i), art, cookOnComplete); g.SetFoils(_board.HiddenStack(i)); g.SetLock(_board.Lock(i), art); g.SetIce(_board.Ice(i));
                SetBadge(g, _vis[i].face);
            }
            ui.layout.ResetFit();   // a new level: fit the size to this level's row (it then stays put as trays leave)
            ui.layout.activeGrills = _skewers;
            ui.layout.Apply();
            foreach (var f in ui.flyers) f.gameObject.SetActive(false);

            foreach (var c in ui.customers) ClearPlate(c);   // before the new orders go on the plates
            _queueFace0 = -1;                                 // the queue appears without the step-up slide
            _queueShown = -1;                                 // ... and its count without a pop
            SetupCustomers();
            ui.levelText.text = $"Level {_levelNumber}";
            ShowTierTag();
            UpdateOrders(false);
            ApplyBoosterMode();
            RefreshBoosters();
            ShowTip();
            ShowHardCard();
            StartCoroutine(IntroAnim());
            StartCoroutine(UnlockCard(_levelNumber));
            CheatsAfterLoad();   // PC creative build: hidden UI / custom background stay on across levels
            // iKame SDK level track: a new attempt starts (Restart / Retry / Next all come through here)
            _levelT0 = Time.realtimeSinceStartup; _usedBooster = false; _viewedAd = false;
            Sdk.LevelStart(_levelNumber, LevelMode);
        }

        /// <summary>The hanging sign on tall screens (StageLayout.topBand) shows the foods this level serves.</summary>
        void FillTopSign()
        {
            if (ui.topSignFoods == null || ui.topSignFoods.Length == 0) return;
            var foods = new List<int>();
            void Add(int[] ids) { if (ids != null) foreach (int f in ids) if (f >= 0 && f < art.foods.Length && !foods.Contains(f)) foods.Add(f); }
            Add(_level.orders); Add(_level.queueOrders);
            for (int i = 0; i < ui.topSignFoods.Length; i++)
            {
                var img = ui.topSignFoods[i];
                if (img == null) continue;
                bool on = i < foods.Count;
                img.gameObject.SetActive(on);
                if (!on) continue;
                img.sprite = art.foods[foods[i]].grilled;
                // the icons share the sign's width, centred
                int n = Mathf.Min(foods.Count, ui.topSignFoods.Length);
                float step = Mathf.Min(TopSignFoodStep, TopSignFoodRow / Mathf.Max(1, n));
                img.rectTransform.anchoredPosition = new Vector2((i - (n - 1) * .5f) * step, img.rectTransform.anchoredPosition.y);
                img.rectTransform.localScale = Vector3.one * Mathf.Min(1f, step / TopSignFoodStep);
            }
        }
        const float TopSignFoodStep = 86f, TopSignFoodRow = 360f;   // the row stays >= ~45 px inside the chalkboard slate (447 wide)

        void ApplyTheme()
        {
            var theme = art.ThemeForLevel(_levelNumber);
            art.activeTheme = theme;   // the theme kit's trays (GrillView.SetLit -> GameArt.TraySprite)
            ui.background.sprite = theme.Back;
            ui.front.sprite = theme.front;
            ui.layout.counterTop = theme.counterTop;
            ui.layout.counterBottom = theme.counterBottom;
            if (ui.backgroundTop != null) ui.backgroundTop.sprite = theme.backgroundTop;
            ui.layout.topExtension = theme.backgroundTop != null && ui.backgroundTop != null
                ? theme.backgroundTop.rect.height * 1024f / theme.backgroundTop.rect.width : 0f;
            ui.layout.Apply();
            int idx = System.Array.IndexOf(art.themes, theme);
            if (idx != SaveData.LastTheme)
            {
                if (idx > SaveData.LastTheme && _levelNumber > 1)
                    StartCoroutine(AfterLoading(.6f, () => Toast($"New stall unlocked: {theme.displayName}!")));
                SaveData.LastTheme = idx;
            }
        }

        IEnumerator IntroAnim()
        {
            _busy = true;
            for (int i = 0; i < _skewers; i++)
            {
                var g = ui.grills[i];
                for (int s = 0; s < g.slots.Length; s++) g.slots[s].localScale = Vector3.zero;
            }
            while (Covered) yield return null;
            for (int i = 0; i < _skewers; i++)
            {
                var g = ui.grills[i];
                for (int s = 0; s < g.slots.Length; s++)
                {
                    var slot = g.slots[s];
                    StartCoroutine(DropIn(slot, GrillView.SlotY[s], (i * .05f) + s * .07f));
                }
            }
            yield return new WaitForSeconds(.25f + _skewers * .05f + .35f);
            _busy = false;
            if (_levelNumber <= 3) _idle = idleHintSeconds - 2.5f; // hand-holding: hint comes quickly
        }

        IEnumerator DropIn(RectTransform slot, float y, float delay)
        {
            yield return new WaitForSeconds(delay);
            slot.anchoredPosition = new Vector2(0f, y + 90f);
            slot.localScale = Vector3.one;
            yield return Tween.Move(slot, new Vector2(0f, y), .22f, Ease.InCubic);
            StartCoroutine(Tween.Bounce(slot, .12f, .25f));
        }

        // ------------------------------------------------------------------ customers / orders
        // one customer above each order tray (Sort Streak style): their order is sorted into the tray right below them
        void SetupCustomers()
        {
            BindCustomers();
            for (int i = 0; i < _activeCustomers; i++) StartCoroutine(Arrive(ui.customers[i], .15f + i * .12f));
        }

        /// <summary>Customer k stands above the k-th tray with an order (an Extra tray has none). Instant, no animation.</summary>
        void BindCustomers()
        {
            var trays = new List<int>();
            for (int s = 0; s < _vis.Count; s++) if (_vis[s].target >= 0) trays.Add(s);
            _activeCustomers = Mathf.Min(ui.customers.Length, trays.Count);
            var map = new int[ui.customers.Length];
            for (int i = 0; i < map.Length; i++) map[i] = i < trays.Count ? trays[i] : -1;
            ui.layout.customerTrays = map;
            ui.layout.activeCustomers = _activeCustomers;
            ui.layout.MarkDirty();
            ui.layout.Apply();
            // bubbles shrink when customers stand close, so neighbouring bubbles never touch (Aaron 2026-11-25)
            float bubbleScale = 1f;
            for (int i = 1; i < _activeCustomers; i++)
            {
                var a = ui.customers[i - 1].rect; var b = ui.customers[i].rect;
                // centre distance in the customer slot's own units (the slot itself is scaled by the layout)
                float d = Mathf.Abs(b.anchoredPosition.x - a.anchoredPosition.x) / Mathf.Max(.01f, b.localScale.x);
                bubbleScale = Mathf.Min(bubbleScale, (d - CustomerView.BubbleGap) / CustomerView.BubbleW);
            }
            bubbleScale = Mathf.Clamp(bubbleScale, .6f, 1f);
            foreach (var cv in ui.customers) cv.bubbleScale = bubbleScale;
            for (int i = 0; i < ui.customers.Length; i++)
            {
                var c = ui.customers[i];
                bool on = i < _activeCustomers;
                c.gameObject.SetActive(on);
                c.busy = false;
                c.tray = on ? map[i] : -1;
                if (!on) { c.food = -1; continue; }
                var t = _vis[c.tray];
                c.food = t.target;
                c.face = Mathf.Max(0, t.face) % art.customers.Length;
                c.who = t.who; c.anim = false;
                if (c.moodCo != null) { StopCoroutine(c.moodCo); c.moodCo = null; }
                if (c.emote != null) c.emote.gameObject.SetActive(false);
                SetMood(c, MoodOf(c).mood);   // re-binding after a serve keeps everyone's face (it used to reset to waiting)
                SetOrder(c);
                c.check.gameObject.SetActive(false);
                c.body.localScale = Vector3.one;
                c.body.anchoredPosition = new Vector2(0f, CustomerView.BodyY);
                c.bubble.gameObject.SetActive(true);   // the order lives in the chat bubble again (Aaron 2026-12-07)
                c.bubble.localScale = c.BubbleSize;
                GrillView.SetAlpha(c.orderGlow, 0f); c.orderCard.color = Color.white;   // a wrong-tray glow cut short by a restart
                c.plateK = 1f;
                c.group.alpha = 1f;
            }
            RefreshQueue();
        }

        /// <summary>v4 grid: a customer tray wears its customer's face (customers stand in one row, not over their trays).</summary>
        void SetBadge(GrillView g, int face)
        {
            if (g.badge == null) return;
            bool on = !g.helper && !ui.layout.oneRow;   // one row: the customer stands right over the tray, no badge
            g.badge.gameObject.SetActive(on);
            if (on) g.badgeFace.sprite = art.customers[Mathf.Max(0, face) % art.customers.Length];
        }

        /// <summary>Shows the row mirror on the grills (instant): stacks, steel frame for free trays, layout.</summary>
        void BindRow()
        {
            int n = _vis.Count;
            for (int i = 0; i < ui.grills.Length; i++)
            {
                var g = ui.grills[i];
                bool on = i < n;
                g.gameObject.SetActive(on);
                if (!on) continue;
                g.ResetFx();
                g.helper = _vis[i].target < 0;
                g.cellFood = _vis[i].target >= 0 ? art.foods[_vis[i].target] : null;   // fixed spots sized for the order
                g.SetLit(false, art);
                g.Show(_vis[i].stack, art, cookOnComplete);
                g.SetFoils(_vis[i].hid);
                g.SetLock(_vis[i].lockPlus1 - 1, art); g.SetIce(_vis[i].ice);
                g.rect.localScale = Vector3.one;
                SetBadge(g, _vis[i].face);
            }
            ui.layout.activeGrills = n;
            ui.layout.MarkDirty();
            ui.layout.Apply();
        }

        /// <summary>Rebuilds the mirror from the Board (after Undo / Shuffle / Extra tray), keeping faces where orders match.</summary>
        void SyncVisFromBoard()
        {
            var old = new List<VisTray>(_vis);
            _vis.Clear();
            for (int s = 0; s < _board.SkewerCount; s++)
            {
                int t = _board.Target(s);
                bool same = s < old.Count && old[s].target == t;
                int face = same ? old[s].face : (t >= 0 ? NextFace() : -1);
                int who = same ? old[s].who : (t >= 0 ? NewCustomer(0f) : 0);
                _vis.Add(new VisTray { stack = _board.Stack(s), target = t, face = face, who = who, hid = _board.HiddenStack(s), lockPlus1 = _board.Lock(s) + 1, ice = _board.Ice(s) });
            }
        }

        bool VisMatchesBoard()
        {
            if (_vis.Count != _board.SkewerCount) return false;
            for (int s = 0; s < _vis.Count; s++)
            {
                if (_vis[s].target != _board.Target(s) || _vis[s].stack.Length != _board.Count(s)) return false;
                for (int i = 0; i < _vis[s].stack.Length; i++) if (_vis[s].stack[i] != _board.Get(s, i)) return false;
            }
            return true;
        }

        /// <summary>The order bubble shows a small skewer with the pieces this customer wants (Aaron 2026-11-21).</summary>
        void SetOrder(CustomerView c)
        {
            var fa = art.foods[c.food];
            var o = c.order;
            o.gameObject.SetActive(true);
            o.Set(fa, _board.Pieces, GrillView.TrayW(fa));   // same layout the finished tray merges into
            o.SetTilt(CustomerView.OrderTilt);
            // the whole skewer (stick ends too) fits inside the bubble, centred (Aaron 2026-11-25: they overlapped)
            float k = o.FitBoxWithStick(CustomerView.OrderTilt, CustomerView.OrderFitW, CustomerView.OrderFitH, out var mid);
            o.rect.localScale = new Vector3(k, k, 1f);
            o.rect.anchoredPosition = new Vector2(0f, CustomerView.OrderBoxY) - mid * k;
            if (c.plateFood != null && !c.plateServed) c.plateFood.gameObject.SetActive(false);   // the plate waits empty
            if (c.plateRing != null) c.plateRing.gameObject.SetActive(false);
        }

        IEnumerator Arrive(CustomerView c, float delay)
        {
            c.busy = true;
            c.body.anchoredPosition = new Vector2(0f, CustomerView.SunkY);
            c.bubble.localScale = Vector3.zero;
            c.plateK = 0f;
            c.group.alpha = 1f;
            while (Covered) yield return null;
            yield return new WaitForSeconds(delay);
            yield return Tween.Move(c.body, new Vector2(0f, CustomerView.BodyY), .35f, t => Ease.OutBack(t, 1.2f));
            KickHead(c, 5f, 2.2f);   // the head settles after the hop up
            StartCoroutine(PopPlate(c));
            yield return Tween.Scale(c.bubble, c.BubbleSize, .3f, t => Ease.OutBack(t));
            c.busy = false;
        }

        IEnumerator Leave(CustomerView c)
        {
            c.busy = true;
            yield return new WaitForSeconds(.55f);
            StartCoroutine(Tween.Scale(c.bubble, Vector3.zero, .2f, Ease.InCubic));
            yield return Tween.Move(c.body, new Vector2(0f, CustomerView.SunkY), .3f, Ease.InCubic);
            c.food = -1;
            c.busy = false;
        }

        CustomerView CustomerForTray(int tray)
        {
            foreach (var c in ui.customers)
                if (c.gameObject.activeSelf && c.tray == tray) return c;
            return null;
        }

        void UpdateOrders(bool animate)
        {
            ui.ordersText.text = $"{_served}/{_totalOrders}";   // v2 HUD pill (Skewer Jam)
            // a serve punches the orders pill (2026-12-16 polish: the count going up is the level's main reward signal)
            if (animate && _served > 0) StartCoroutine(Tween.Bounce(ui.ordersText.transform.parent, .14f, .3f));
            float w = _totalOrders == 0 ? 0f : ui.ordersFillMax * _served / _totalOrders;
            float minW = ui.ordersFill.sizeDelta.y;   // a 9-sliced pill never narrower than it is tall (a round dot)
            var fill = ui.ordersFill;
            fill.gameObject.SetActive(_served > 0);
            float target = Mathf.Max(minW, w);
            if (animate && fill.gameObject.activeSelf)
            {
                float from = fill.sizeDelta.x;
                if (_served == 1) from = minW;
                StartCoroutine(Tween.Run(.4f, k => fill.sizeDelta = new Vector2(Mathf.Lerp(from, target, k), fill.sizeDelta.y), Ease.OutCubic));
            }
            else fill.sizeDelta = new Vector2(target, fill.sizeDelta.y);
        }

        // ------------------------------------------------------------------ input
        void Update()
        {
            UpdateCheats();   // F12 / Alt+Enter on the PC creative build; empty on phones
            if (Settling || _won || _dragging || AnyPopupOpen() || _autoPlay || Covered) { _idle = 0f; return; }
            if (DemoOn) { _idle = 0f; return; }   // the tier demo is for playing freely: no tutorial hand, no free idle hint (Hint button still works)
            _idle += Time.deltaTime;
            bool tutorial = _levelNumber <= tutorialLevels;
            float wait = tutorial ? .9f : idleHintSeconds;
            if (_levelNumber <= 10 && _idle >= wait && _hintCo == null && _selected < 0)
            {
                _idle = -4f; // don't spam
                if (!_hintSearching) StartCoroutine(IdleHint(tutorial ? 9999f : 3.6f));
            }
        }

        // fire: the coal glow layer flickers like real embers (slow breathing + fast flicker), the soft ember light behind
        // the grill follows it; smoke: light wisps rising from anywhere along each grill (Aaron 2026-11-18)
        void LateUpdate()
        {
            if (_board == null) return;
            CustomersLive();
            SyncPlates();
            float t = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < _board.SkewerCount && i < ui.grills.Length; i++)
            {
                var gv = ui.grills[i];
                // gentle (Aaron 2026-11-21): slow breathing, a little soft wobble, each grill on its own phase
                float slow = Mathf.PerlinNoise(t * .9f, i * 3.7f);
                float soft = Mathf.PerlinNoise(t * 2.4f, i * 1.3f + 20f);
                float heat = Mathf.Clamp01(slow * .8f + soft * .2f);
                if (gv.coalGlow != null)
                {
                    // the bed stays opaque (the sand would show through the coal gaps): it breathes in brightness, and
                    // two shimmer layers (different patches of the bed) pulse out of step on top, so the embers come
                    // alive patch by patch (user 2026-11-21: the first version only dimmed the whole bed)
                    float k = .8f + heat * .2f;   // brighter (user 2026-12-05: the fire must be visible all the time)
                    gv.coalGlow.color = new Color(k, k * (.9f + heat * .1f), k * (.84f + heat * .16f), 1f);
                    float a = Mathf.Clamp01(Mathf.PerlinNoise(t * 1.3f, i * 2.1f + 40f) * 1.6f - .35f);
                    float b = Mathf.Clamp01(Mathf.PerlinNoise(t * 1.1f + 9f, i * 1.7f + 70f) * 1.6f - .35f);
                    if (gv.coalHotA != null) GrillView.SetAlpha(gv.coalHotA, a);
                    if (gv.coalHotB != null) GrillView.SetAlpha(gv.coalHotB, b);
                }
                if (gv.ember != null && gv.coalGlow != null) GrillView.SetAlpha(gv.ember, .16f + heat * .26f);   // v2 trays: no ember light
                if (gv.smokes == null || gv.smokes.Length == 0) continue;
                if (gv.helper && gv.coalGlow == null) continue;   // v2 steel helper tray: no coals, smoke read as dirty blobs
                if (i >= _smokeTimers.Length) continue;
                _smokeTimers[i] -= dt;
                if (_smokeTimers[i] > 0f) continue;
                _smokeTimers[i] = Random.Range(.45f, 1.1f);
                foreach (var sm in gv.smokes)
                    if (!sm.gameObject.activeSelf) { StartCoroutine(SmokeWisp(sm)); break; }
            }
        }

        readonly float[] _smokeTimers = new float[16];

        IEnumerator SmokeWisp(Image s)
        {
            var rt = s.rectTransform;
            s.gameObject.SetActive(true);
            // start anywhere along the coal bed, rise a little, grow and fade: soft and light
            float x = Random.Range(-45f, 45f), y0 = Random.Range(-330f, 300f) * GrillView.VStretch;
            float drift = Random.Range(-35f, 35f), rise = Random.Range(110f, 170f);
            float dur = Random.Range(2.2f, 3f), peak = Random.Range(.09f, .14f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-20f, 20f));
            yield return Tween.Run(dur, k =>
            {
                rt.anchoredPosition = new Vector2(x + drift * k, y0 + k * rise);
                rt.localScale = Vector3.one * (.55f + k * .7f);
                s.color = new Color(1f, .98f, .95f, Mathf.Sin(k * Mathf.PI) * peak);
            });
            s.gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        // type a new Test Level in the Inspector during Play mode and it loads immediately
        void OnValidate()
        {
            // food size slider: re-layout the trays live
            if (Application.isPlaying && _board != null && !Mathf.Approximately(GrillView.SizeMul, FoodMulFor(_board.Capacity)))
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this == null || _board == null || Settling) return;
                    GrillView.SizeMul = FoodMulFor(_board.Capacity);
                    GrillView.SetCapacity(_board.Capacity);
                    foreach (var g in ui.grills) if (g != null) g.ApplyFit();
                    BindRow();
                };
            }
            if (!Application.isPlaying || _board == null || !useTestLevel) return;
            int n = Mathf.Max(1, testLevel);
            if (n == _loadedTestLevel) return;
            _loadedTestLevel = n;
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) LoadLevel(n); };
        }
#endif

        void OnGrillTap(int g, int slot)
        {
            if (_busy || _won || _dragging || AnyPopupOpen() || g >= _board.SkewerCount) return;
            _idle = 0f;
            StopHint();

            if (Serving(g)) { if (_selected >= 0) Deselect(); return; }   // that tray is being served: hands off
            if (_selected < 0)
            {
                if (_board.IsEmpty(g)) { StartCoroutine(Tween.Shake(ui.grills[g].rect, 8f, .2f)); return; }
                if (_board.IsLocked(g) || _board.Ice(g) > 0) { StartCoroutine(Tween.Shake(ui.grills[g].rect, 8f, .2f)); audioManager.Play(art.invalid, .6f); Toast(BlockedMsg(g)); return; }
                int start = _board.MoveStart(moveRule, g, moveRule == MoveRule.AnyWithAbove ? slot : -1);
                Select(g, start);
                return;
            }

            if (g == _selected) { Deselect(); return; }

            int idx = moveRule == MoveRule.AnyWithAbove ? _selStart : -1;
            if (_board.TryMakeMove(moveRule, _selected, idx, g, out var m))
            {
                StartCoroutine(DoMove(m));
            }
            else
            {
                audioManager.Play(art.invalid, .7f);
                Haptics.Light();
                StartCoroutine(Tween.Shake(ui.grills[g].rect));
                Annoy(g);
                Toast(WhyInvalid(_selected, idx, g));
                Deselect();
            }
        }

        // ---- selected look: piece lifts, grows and floats; its shadow drops away; the grill heats up (no outlines/halos on food)
        const float SelScale = 1.12f;
        static readonly Vector2 SelShadowOffset = new Vector2(16f, -48f);
        Coroutine _selectCo;
        Coroutine _selectGlowCo;

        void Select(int g, int start)
        {
            _selected = g; _selStart = start;
            var v = ui.grills[g];
            if (_selectCo != null) StopCoroutine(_selectCo);
            _selectCo = StartCoroutine(SelectFx(v, start, _board.Count(g)));
            if (selectStyle == SelectStyle.Full || selectStyle == SelectStyle.HotGrill)
            {
                v.SetLit(true, art);
                if (_selectGlowCo != null) StopCoroutine(_selectGlowCo);
                _selectGlowCo = StartCoroutine(Tween.Fade(v.glow, .5f, .18f));
            }
            if (selectStyle == SelectStyle.Spotlight) Spotlight(g, true);
            audioManager.Play(art.pick, PickVol, 1f + Random.Range(-.05f, .05f));
            Haptics.Light();
        }

        IEnumerator SelectFx(GrillView v, int start, int end)
        {
            float t = 0f;
            const float rise = .16f;
            while (true)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / rise);
                float e = Ease.OutBack(k, 2f);
                float idle = Mathf.Max(0f, t - rise);
                var st = selectStyle;
                bool fancy = st != SelectStyle.LiftOnly && st != SelectStyle.HotGrill;
                if (!fancy) idle = 0f;
                for (int i = start; i < end; i++)
                {
                    float bob = Mathf.Sin(idle * 4.5f + i * .7f) * 7f * Mathf.Clamp01(idle * 4f);
                    v.slots[i].anchoredPosition = new Vector2(0f, GrillView.SlotY[i] - Lift * .6f * e + bob);
                    v.slots[i].localScale = Vector3.one * (fancy ? Mathf.LerpUnclamped(1f, SelScale, e) : 1f);
                    v.slots[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(idle * 3.2f + i) * 2.5f * Mathf.Clamp01(idle * 4f));
                    var sh = v.foodShadows[i];
                    // shadow stays on the grill: counter the lift a bit so it reads as a float, and soften it
                    if (st == SelectStyle.FoodGlow)
                    {
                        sh.rectTransform.anchoredPosition = Vector2.Lerp(GrillView.ShadowOffset, Vector2.zero, k);
                        sh.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.2f, k);
                        sh.color = Color.Lerp(Color.white, new Color(1f, .78f, .3f, .95f), k);
                    }
                    else if (fancy)
                    {
                        sh.rectTransform.anchoredPosition = Vector2.Lerp(GrillView.ShadowOffset, SelShadowOffset, k) - new Vector2(0f, bob * .6f);
                        GrillView.SetAlpha(sh, Mathf.Lerp(1f, .7f, k));
                    }
                }
                yield return null;
            }
        }

        void StopSelectFx()
        {
            if (_selectCo != null) { StopCoroutine(_selectCo); _selectCo = null; }
        }

        void Spotlight(int selected, bool on)
        {
            var dim = new Color(.55f, .55f, .55f, 1f);
            for (int g = 0; g < _board.SkewerCount; g++)
            {
                var v = ui.grills[g];
                var c = on && g != selected ? dim : Color.white;
                v.grill.color = c; v.skewer.color = c;
                foreach (var f in v.foods) f.color = c;
            }
        }

        void UnheatGrill(GrillView v)
        {
            if (selectStyle == SelectStyle.Spotlight) Spotlight(-1, false);
            if (_selectGlowCo != null) StopCoroutine(_selectGlowCo);
            _selectGlowCo = StartCoroutine(Tween.Fade(v.glow, 0f, .18f));
            v.SetLit(false, art);
        }

        void Deselect()
        {
            if (_selected < 0) return;
            var v = ui.grills[_selected];
            StopSelectFx();
            for (int i = 0; i < v.slots.Length; i++) StartCoroutine(SettleSlot(v, i));
            UnheatGrill(v);
            _selected = -1;
        }

        IEnumerator SettleSlot(GrillView v, int i)
        {
            var rt = v.slots[i]; var sh = v.foodShadows[i];
            Vector2 p0 = rt.anchoredPosition, s0 = sh.rectTransform.anchoredPosition;
            float sc0 = rt.localScale.x, a0 = sh.color.a, ss0 = sh.rectTransform.localScale.x;
            Color c0 = sh.color;
            var r0 = rt.localRotation;
            yield return Tween.Run(.16f, k =>
            {
                rt.anchoredPosition = Vector2.LerpUnclamped(p0, new Vector2(0f, GrillView.SlotY[i]), k);
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(sc0, 1f, k);
                rt.localRotation = Quaternion.Slerp(r0, Quaternion.identity, k);
                sh.rectTransform.anchoredPosition = Vector2.Lerp(s0, GrillView.ShadowOffset, k);
                sh.rectTransform.localScale = Vector3.one * Mathf.Lerp(ss0, 1f, k);
                sh.color = Color.Lerp(c0, Color.white, k);
            }, Ease.OutCubic);
        }

        // ------------------------------------------------------------------ drag (Sort Streak style: drag any piece, the pieces above come along)
        bool _dragging;
        int _dragFrom, _dragStart, _dragCount, _dragHover = -1;
        Vector2 _dragGrab;

        Vector2 ScreenToFly(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.flyLayer, screen, null, out var p);
            return p;
        }

        void OnDragStart(int g, int slot, Vector2 screen)
        {
            if (_busy || _won || _dragging || AnyPopupOpen() || g >= _board.SkewerCount) return;
            _idle = 0f;
            StopHint();
            if (_selected >= 0) Deselect();
            if (Serving(g)) return;   // that tray is being served
            if (_board.IsEmpty(g)) { StartCoroutine(Tween.Shake(ui.grills[g].rect, 8f, .2f)); return; }
            if (_board.IsLocked(g) || _board.Ice(g) > 0) { StartCoroutine(Tween.Shake(ui.grills[g].rect, 8f, .2f)); audioManager.Play(art.invalid, .6f); Toast(BlockedMsg(g)); return; }
            int start = _board.MoveStart(moveRule, g, moveRule == MoveRule.AnyWithAbove ? Mathf.Min(slot, _board.Count(g) - 1) : -1);
            var v = ui.grills[g];
            _dragging = true; _dragFrom = g; _dragStart = start; _dragCount = _board.Count(g) - start; _dragHover = -1;
            // lift the block out of the tray into the fly layer (drawn above every grill)
            for (int k = 0; k < _dragCount; k++)
            {
                int si = start + k;
                PrepareFlyer(k, art.foods[_board.Get(g, si)], cookOnComplete);
                SetFlyerFoil(k, _board.IsHidden(g, si));
                var fl = ui.flyers[k];
                fl.anchoredPosition = (Vector2)ui.flyLayer.InverseTransformPoint(v.slots[si].position);
                fl.localScale = Vector3.one; fl.localRotation = Quaternion.identity;
                ui.flyerShadows[k].rectTransform.anchoredPosition = SelShadowOffset;
                fl.gameObject.SetActive(true);
                v.HideSlot(si);
            }
            _dragGrab = ScreenToFly(screen) - ui.flyers[0].anchoredPosition;
            _dragGrab.y -= 30f; // the grabbed piece sits just above the finger, the rest hangs below it
            v.SetLit(true, art);
            StartCoroutine(Tween.Fade(v.glow, .5f, .18f));
            audioManager.Play(art.pick, PickVol, 1f + Random.Range(-.05f, .05f));
            Haptics.Light();
            OnDragMove(screen);
        }

        void OnDragMove(Vector2 screen)
        {
            if (!_dragging) return;
            var p = ScreenToFly(screen) - _dragGrab;
            float t = Time.time;
            for (int k = 0; k < _dragCount; k++)
            {
                var fl = ui.flyers[k];
                float dy = GrillView.SlotY[_dragStart + k] - GrillView.SlotY[_dragStart];
                fl.anchoredPosition = p + new Vector2(Mathf.Sin(t * 9f + k) * 2f, dy);
                fl.localScale = Vector3.one * SelScale;
            }
            // light up the tray the block would land on
            int hover = DropTarget(screen);
            if (hover != _dragHover)
            {
                if (_dragHover >= 0) GrillView.SetAlpha(ui.grills[_dragHover].highlight, 0f);
                _dragHover = hover;
                if (hover >= 0 && hover != _dragFrom && _board.TryMakeMove(moveRule, _dragFrom, _dragStart, hover, out _))
                    GrillView.SetAlpha(ui.grills[hover].highlight, .45f);
            }
        }

        /// <summary>Tray under the finger (or the nearest tray by x when the finger is over the board), -1 if none.</summary>
        int DropTarget(Vector2 screen)
        {
            int best = -1; float bd = float.MaxValue;
            for (int g = 0; g < _board.SkewerCount; g++)
            {
                if (Serving(g)) continue;   // a tray being served is leaving: never a drop target
                var r = ui.grills[g].rect;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screen, null, out var local);
                // v4 grid: a tray counts when the finger is beside it or a little above / below it (rows are close)
                float dy = Mathf.Max(0f, Mathf.Abs(local.y) - r.rect.height * .5f);
                if (dy > 90f) continue;
                float d = Mathf.Abs(local.x) + dy * 2f;
                if (d < bd) { bd = d; best = g; }
            }
            return bd <= StageLayout.Spacing * .6f ? best : -1;
        }

        void OnDragEnd(Vector2 screen)
        {
            if (!_dragging) return;
            _dragging = false;
            if (_dragHover >= 0) GrillView.SetAlpha(ui.grills[_dragHover].highlight, 0f);
            int to = DropTarget(screen);
            var src = ui.grills[_dragFrom];
            UnheatGrill(src);
            if (to >= 0 && to != _dragFrom && _board.TryMakeMove(moveRule, _dragFrom, _dragStart, to, out var m))
            {
                StartCoroutine(DoMove(m, true));
                return;
            }
            if (to >= 0 && to != _dragFrom)
            {
                audioManager.Play(art.invalid, .7f);
                Haptics.Light();
                StartCoroutine(Tween.Shake(ui.grills[to].rect));
                Annoy(to);
                Toast(WhyInvalid(_dragFrom, _dragStart, to));
            }
            StartCoroutine(ReturnDrag(_dragFrom, _dragStart, _dragCount));
        }

        /// <summary>Same wording as Sort Streak's hints: wrong food at the bottom, or not enough room.</summary>
        string WhyInvalid(int from, int start, int to)
        {
            int s0 = _board.MoveStart(moveRule, from, start);
            int group = _board.Count(from) - s0;
            bool matches = _board.IsEmpty(to) || _board.Top(to) == _board.Get(from, s0);
            if (!matches) return "Drop it on the same food!";
            if (_board.IsLocked(to)) return BlockedMsg(to);
            if (_board.Capacity - _board.Count(to) < group) return "Not enough room on this tray!";
            if (!_board.IsEmpty(to) && _board.HasHidden(from, s0, group)) return "Wrapped food needs an empty tray!";
            return "Not here. Try another tray!";
        }

        /// <summary>Invalid drop: the block flies back to where it came from.</summary>
        IEnumerator ReturnDrag(int g, int start, int count)
        {
            _busy = true;
            var v = ui.grills[g];
            int flying = count;
            for (int k = 0; k < count; k++)
            {
                int food = _board.Get(g, start + k);
                StartCoroutine(FlyFrom(k, ui.flyers[k].anchoredPosition, ui.flyers[k].localScale.x, v, start + k, food, k * .03f, () => flying--));
            }
            while (flying > 0) yield return null;
            v.Show(_board.Stack(g), art, cookOnComplete); v.SetFoils(_board.HiddenStack(g)); v.SetLock(_board.Lock(g), art); v.SetIce(_board.Ice(g));
            _busy = false;
        }

        // ------------------------------------------------------------------ moves
        IEnumerator DoMove(Move m, bool fromDrag = false)
        {
            _busy = true;
            if (_levelNumber > tutorialLevels) HideTip(); // the player got it (tutorial levels keep their banner)
            var src = ui.grills[m.From]; var dst = ui.grills[m.To];
            if (!fromDrag) { StopSelectFx(); UnheatGrill(src); }
            _selected = -1;
            int dstBefore = _board.Count(m.To);
            int lifted = fromDrag ? _dragStart : m.Index;   // lowest piece that was picked up
            var moved = new int[m.Count];
            for (int k = 0; k < m.Count; k++) moved[k] = _board.Get(m.From, m.Index + k);
            var stay = new List<(int slot, int food)>();
            for (int i = lifted; i < m.Index; i++) stay.Add((i, _board.Get(m.From, i)));

            _history.Push((_board.Clone(), _moves));
            // how both trays look right after the move, before any order is served (the view shows this first)
            var preSrc = new int[m.Index];
            for (int i = 0; i < m.Index; i++) preSrc[i] = _board.Get(m.From, i);
            int dstN = _board.Count(m.To);
            var preDst = new int[dstN + m.Count];
            for (int i = 0; i < dstN; i++) preDst[i] = _board.Get(m.To, i);
            for (int k = 0; k < m.Count; k++) preDst[dstN + k] = moved[k];
            var hidSrc = new bool[m.Index];
            for (int i = 0; i < m.Index; i++) hidSrc[i] = _board.IsHidden(m.From, i);
            var hidDst = new bool[dstN + m.Count];
            for (int i = 0; i < dstN; i++) hidDst[i] = _board.IsHidden(m.To, i);
            for (int k = 0; k < m.Count; k++) hidDst[dstN + k] = _board.IsHidden(m.From, m.Index + k);
            bool revSrc = m.Index > 0 && hidSrc[m.Index - 1];
            if (revSrc) hidSrc[m.Index - 1] = false;
            bool revDst = hidDst.Length > 0 && hidDst[hidDst.Length - 1];
            if (revDst) hidDst[hidDst.Length - 1] = false;
            // the move only completes trays; they stay in the row (and the Board) until their serve slides the row
            _board.ApplyMove(m);
            var completed = new List<int>(2);
            if (_board.IsComplete(m.From)) completed.Add(m.From);   // source first (as Board.Apply serves)
            if (_board.IsComplete(m.To)) completed.Add(m.To);
            if (verboseLog) Debug.Log($"[Grill Sort] move {m} -> {_board} completed {completed.Count}");
            _moves++;

            int flying = 0;
            if (fromDrag)
            {
                // the dragged block is already in the fly layer: pieces that didn't fit (TopGroup) go home, the rest land
                for (int k = 0; k < stay.Count; k++)
                {
                    flying++;
                    StartCoroutine(FlyFrom(k, ui.flyers[k].anchoredPosition, ui.flyers[k].localScale.x, src, stay[k].slot, stay[k].food, 0f, () => flying--));
                }
                for (int k = 0; k < m.Count; k++)
                {
                    int f = stay.Count + k;
                    flying++;
                    StartCoroutine(FlyFrom(f, ui.flyers[f].anchoredPosition, ui.flyers[f].localScale.x, dst, dstBefore + k, moved[k], k * .04f, () => flying--));
                }
            }
            else
            {
                // pieces that stay lifted but did not move (TopGroup partial fit) drop back
                for (int i = 0; i < m.Index; i++)
                    if (src.slots[i].anchoredPosition.y != GrillView.SlotY[i] || src.slots[i].localScale.x != 1f)
                        StartCoroutine(SettleSlot(src, i));
                // fly the moved pieces, top first
                for (int k = m.Count - 1, f = 0; k >= 0; k--, f++)
                {
                    int si = m.Index + k, ti = dstBefore + k;
                    flying++;
                    StartCoroutine(FlyPiece(f, src, si, dst, ti, moved[k], f * .06f, () => flying--));
                }
            }
            while (flying > 0) yield return null;

            src.Show(preSrc, art, cookOnComplete);
            dst.Show(preDst, art, cookOnComplete);
            src.SetFoils(hidSrc); dst.SetFoils(hidDst);
            if (revSrc) StartCoroutine(RevealPop(src, m.Index - 1));
            if (revDst) StartCoroutine(RevealPop(dst, hidDst.Length - 1));
            SetVis(m.From, preSrc, hidSrc); SetVis(m.To, preDst, hidDst);
            if (completed.Count == 0) { Progress(m.To); if (WrongOrder(m.To)) RejectOrder(m.To); }

            // whatever the move completed is served in the background, one after the other (both ends can fill up in
            // one move): the player keeps dragging meanwhile (Aaron 2026-11-27)
            foreach (int s in completed)
            {
                var t = _vis[s]; t.serving = true; _vis[s] = t;
                _serveQueue.Add(s);
            }
            _busy = false;
            if (_serveQueue.Count > 0) { if (_serveCo == null) _serveCo = StartCoroutine(ServeRunner()); }
            else if (_serveCo == null) CheckStuck();   // (with serves running, the runner checks once they are done)
        }

        /// <summary>Plays the queued serves one by one; then the win, or a stuck check on the settled row.</summary>
        IEnumerator ServeRunner()
        {
            while (_serveQueue.Count > 0) yield return ServeOrder(_serveQueue[0]);
            _serveCo = null;
            if (_served >= _totalOrders) { yield return Win(); yield break; }
            while (_busy || _dragging) yield return null;   // a move still landing updates its own trays
            if (_serveCo != null || _serveQueue.Count > 0) yield break;   // that move completed a tray: a new runner owns the row
            if (!VisMatchesBoard()) { SyncVisFromBoard(); BindRow(); BindCustomers(); }
            CheckStuck();
        }

        /// <summary>Food pick / drop tap volumes (user 2026-12-05: with the quieter music the taps were "too high": .8/.85 -> -6 dB).</summary>
        const float PickVol = .4f, DropVol = .42f;
        float _lastDropSound = -1f, _nextDropSound;
        int _dropStep;

        IEnumerator DropSound(float delay, float pitch)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            audioManager.PlayVariant(art.drops, DropVol, pitch);
        }

        IEnumerator FlyPiece(int flyer, GrillView src, int si, GrillView dst, int ti, int food, float delay, System.Action done)
        {
            yield return new WaitForSeconds(delay);
            var p0 = (Vector2)ui.flyLayer.InverseTransformPoint(src.slots[si].position);
            float s0 = src.slots[si].localScale.x;
            PrepareFlyer(flyer, art.foods[food], cookOnComplete);
            SetFlyerFoil(flyer, src.foils != null && si < src.foils.Length && src.foils[si].gameObject.activeSelf);
            src.HideSlot(si);
            yield return FlyFrom(flyer, p0, s0, dst, ti, food, 0f, done);
        }

        /// <summary>Flies flyer <paramref name="flyer"/> from <paramref name="p0"/> (fly-layer space) into slot <paramref name="ti"/> of <paramref name="dst"/>.</summary>
        IEnumerator FlyFrom(int flyer, Vector2 p0, float s0, GrillView dst, int ti, int food, float delay, System.Action done)
        {
            var fl = ui.flyers[flyer];
            var fa = art.foods[food];
            fl.anchoredPosition = p0; fl.localScale = Vector3.one * s0; fl.gameObject.SetActive(true);
            if (delay > 0f) yield return new WaitForSeconds(delay);
            // the spot the piece will rest on (its slot + the equal-gap offset), so it doesn't jump when it lands
            var p2 = (Vector2)ui.flyLayer.InverseTransformPoint(dst.rect.TransformPoint(new Vector3(0f, dst.LandingY(ti, fa), 0f)));
            float dist = Vector2.Distance(p0, p2);
            var p1 = new Vector2((p0.x + p2.x) * .5f, Mathf.Max(p0.y, p2.y) + Mathf.Min(150f, dist * .4f));
            float d = Mathf.Clamp(.12f + dist / 2600f, .14f, .42f);
            yield return Tween.Run(d, k =>
            {
                float u = 1f - k;
                fl.anchoredPosition = u * u * p0 + 2f * u * k * p1 + k * k * p2;
                fl.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI) * (p2.x > p0.x ? -14f : 14f) * Mathf.Clamp01(dist / 200f));
                fl.localScale = Vector3.one * Mathf.Lerp(s0, 1f, k);
            }, Ease.InOutCubic);
            fl.localScale = Vector3.one;
            // a wrapped piece lands still wrapped: the foil moves from the flyer to the slot in the same frame
            // (user 2026-11-26: the food showed for a moment on landing)
            bool wrapped = ui.flyerFoils != null && flyer < ui.flyerFoils.Length && ui.flyerFoils[flyer].gameObject.activeSelf;
            fl.gameObject.SetActive(false);
            fl.localRotation = Quaternion.identity;
            dst.SetFood(ti, fa, cookOnComplete);
            dst.ResetSlot(ti);
            dst.SetWrapped(ti, wrapped);
            SetFlyerFoil(flyer, false);   // the flyer is free again (its food shows normally next time)
            StartCoroutine(Tween.Bounce(dst.slots[ti], .16f, .26f));
            // like Skewer Jam: every landing piece gives its own wooden tock, ~0.12 s apart and stepping up a little,
            // so a dragged stack lands as a satisfying "tock-tock-tock" cascade (user 2026-11-22)
            float at = Mathf.Max(Time.time, _nextDropSound);
            int step = Time.time - _lastDropSound < .6f ? _dropStep + 1 : 0;
            _dropStep = step; _lastDropSound = Time.time; _nextDropSound = at + .12f;
            StartCoroutine(DropSound(at - Time.time, 1f + Mathf.Min(step, 5) * .045f));
            Haptics.Light();
            done();
        }

        void PrepareFlyer(int i, GameArt.FoodArt fa, bool raw)
        {
            float w = GrillView.TrayW(fa);
            ui.flyerFoods[i].sprite = raw ? fa.raw : fa.grilled;
            ui.flyerFoods[i].rectTransform.sizeDelta = new Vector2(w, w);
            ui.flyerShadows[i].sprite = raw && fa.shadowRaw != null ? fa.shadowRaw : fa.shadow;
            ui.flyerShadows[i].rectTransform.sizeDelta = new Vector2(w, w) * GrillView.ShadowRatio;
            ui.flyerShadows[i].rectTransform.anchoredPosition = GrillView.ShadowOffset * 1.6f;
            ui.flyerFoods[i].color = Color.white; ui.flyerShadows[i].color = Color.white;
            SetFlyerFoil(i, false);
        }

        // ------------------------------------------------------------------ completion & serving
        void SetVis(int s, int[] stack) { var t = _vis[s]; t.stack = stack; _vis[s] = t; }
        void SetVis(int s, int[] stack, bool[] hid) { var t = _vis[s]; t.stack = stack; t.hid = hid; _vis[s] = t; }

        const string LockedMsg = "This tray is locked. Serve the food on its sign first!";

        /// <summary>Why tray s can't be used: food lock, countdown (iKame curve L20) or ice (L30, nothing can be taken out).</summary>
        string BlockedMsg(int s)
        {
            int n = Board.CountdownOf(_board.Lock(s));
            if (n > 0) return n == 1 ? "This tray opens after 1 more order!" : $"This tray opens after {n} more orders!";
            if (_board.IsLocked(s)) return LockedMsg;
            int ice = _board.Ice(s);
            if (ice > 0) return ice == 1 ? "Frozen! Serve 1 order to melt the ice." : $"Frozen! Serve {ice} orders to melt the ice.";
            return "Can't use this tray!";
        }

        /// <summary>
        /// A wrapped piece just became the bottom one: the foil puffs up and fades off while the food inside grows in
        /// from nothing with a little overshoot (Aaron 2026-11-27: "an animation to hide and reveal them").
        /// </summary>
        IEnumerator RevealPop(GrillView v, int i)
        {
            if (v.foils == null || i < 0 || i >= v.foils.Length) yield break;
            var f = v.foils[i];
            var food = v.foods[i].rectTransform; var sh = v.foodShadows[i];
            f.rectTransform.sizeDelta = GrillView.FoilSize;
            f.gameObject.SetActive(true);
            food.localScale = Vector3.zero; GrillView.SetAlpha(v.foods[i], 0f); GrillView.SetAlpha(sh, 0f);
            audioManager.Play(art.pop, .6f, 1.25f);
            Haptics.Light();
            yield return Tween.Run(.36f, k =>
            {
                f.rectTransform.localScale = Vector3.one * (1f + .45f * k);
                f.color = new Color(1f, 1f, 1f, 1f - Ease.OutCubic(k));
                float s = Ease.OutBack(Mathf.Clamp01((k - .1f) / .9f), 2.4f);
                food.localScale = Vector3.one * s;
                GrillView.SetAlpha(v.foods[i], Mathf.Clamp01(k * 3f));
                GrillView.SetAlpha(sh, Mathf.Clamp01((k - .3f) * 1.6f));
            });
            f.gameObject.SetActive(false);
            f.color = Color.white; f.rectTransform.localScale = Vector3.one;
            food.localScale = Vector3.one;
            GrillView.SetAlpha(v.foods[i], 1f); GrillView.SetAlpha(sh, 1f);
        }

        /// <summary>Serving <paramref name="food"/> opens every tray locked by it: the chains drop away.</summary>
        void UnlockFor(int food)
        {
            for (int j = 0; j < _vis.Count; j++)
            {
                if (_vis[j].lockPlus1 - 1 != food) continue;
                var t = _vis[j]; t.lockPlus1 = 0; _vis[j] = t;
                if (j < ui.grills.Length) StartCoroutine(UnlockAnim(ui.grills[j]));
            }
        }

        /// <summary>
        /// After a serve the Board has counted every countdown tray down and melted every frozen tray by one: show the new
        /// numbers, and open / thaw the trays that reached zero.
        /// </summary>
        void SyncCounters()
        {
            for (int j = 0; j < _vis.Count && j < _board.SkewerCount && j < ui.grills.Length; j++)
            {
                var t = _vis[j];
                int code = _board.Lock(j), was = t.lockPlus1 - 1;
                if (was <= -2 && code != was)
                {
                    t.lockPlus1 = code + 1;
                    if (code == -1) StartCoroutine(UnlockAnim(ui.grills[j]));
                    else { ui.grills[j].SetLock(code, art); StartCoroutine(Tween.Bounce(ui.grills[j].lockSign.rectTransform, .2f, .25f)); }
                }
                int ice = _board.Ice(j);
                if (t.ice > 0 && ice != t.ice)
                {
                    t.ice = ice;
                    if (ice == 0) StartCoroutine(MeltAnim(ui.grills[j]));
                    else { ui.grills[j].SetIce(ice); StartCoroutine(Tween.Bounce(ui.grills[j].iceSign.rectTransform, .2f, .25f)); }
                }
                _vis[j] = t;
            }
        }

        /// <summary>The ice on a frozen tray cracks and fades away.</summary>
        IEnumerator MeltAnim(GrillView v)
        {
            if (v.iceRoot == null || !v.iceRoot.gameObject.activeSelf) { v.SetIce(0); yield break; }
            audioManager.Play(art.whoosh, .5f, 1.15f);
            Haptics.Medium();
            StartCoroutine(Tween.Bounce(v.iceSign.rectTransform, .25f, .3f));
            yield return new WaitForSeconds(.2f);
            var gs = new Graphic[] { v.iceSheet, v.iceSign, v.iceIcon, v.iceCount };
            var a0 = new float[gs.Length];
            for (int i = 0; i < gs.Length; i++) a0[i] = gs[i].color.a;
            yield return Tween.Run(.4f, k =>
            {
                v.iceRoot.localScale = Vector3.one * (1f + .08f * k);
                for (int i = 0; i < gs.Length; i++) { var c = gs[i].color; c.a = a0[i] * (1f - k); gs[i].color = c; }
            });
            v.SetIce(0);
            audioManager.Play(art.pop, .5f, 1.3f);
        }

        IEnumerator UnlockAnim(GrillView v)
        {
            if (v.lockRoot == null || !v.lockRoot.gameObject.activeSelf) { v.SetLock(-1, art); yield break; }
            audioManager.Play(art.whoosh, .5f, .9f);
            Haptics.Medium();
            StartCoroutine(Tween.Bounce(v.lockSign.rectTransform, .25f, .3f));
            yield return new WaitForSeconds(.25f);
            var gs = new Graphic[] { v.lockChains, v.lockDim, v.lockSign, v.lockFood, v.lockIcon, v.lockCount };
            var a0 = new float[gs.Length];
            for (int i = 0; i < gs.Length; i++) a0[i] = gs[i].color.a;
            yield return Tween.Run(.45f, k =>
            {
                v.lockRoot.anchoredPosition = new Vector2(0f, -160f * k * k);
                for (int i = 0; i < gs.Length; i++) { var c = gs[i].color; c.a = a0[i] * (1f - k); gs[i].color = c; }
            });
            v.SetLock(-1, art);
            audioManager.Play(art.pop, .5f, 1.1f);
        }

        void SetFlyerFoil(int i, bool on)
        {
            if (ui.flyerFoils == null || i >= ui.flyerFoils.Length) return;
            var f = ui.flyerFoils[i];
            f.gameObject.SetActive(on);
            // a wrapped piece in flight is only its foil: the food and its shadow are not drawn (Aaron 2026-11-27)
            GrillView.SetAlpha(ui.flyerFoods[i], on ? 0f : 1f);
            GrillView.SetAlpha(ui.flyerShadows[i], on ? 0f : 1f);
            if (!on) return;
            f.rectTransform.sizeDelta = GrillView.FoilSize;
            f.rectTransform.localScale = Vector3.one; f.color = Color.white;
        }

        /// <summary>
        /// One order served (Sort Streak style): the finished tray glows, the pieces fly up to the customer on a small
        /// skewer, the customer cheers, then tray and customer leave, the trays after it slide one slot left and the
        /// next queued tray (new customer + mixed food) slides in from the right.
        /// </summary>
        IEnumerator ServeOrder(int g)
        {
            var v = ui.grills[g];
            int food = _vis[g].target;
            var fa = art.foods[food];
            // the tip / toast strip sits where "Perfect!" pops under the tray: it steps aside for the serve
            if (ui.tip.alpha > 0f) ui.tip.alpha = 0f;
            if (ui.toast.alpha > 0f) ui.toast.alpha = 0f;
            int pieces = _board.Pieces;
            // user 2026-12-09: a "?" still wrapped on the finished tray stayed wrapped through the whole cook show and only
            // showed its food when the skewer lifted off. Every wrap pops open first, then the show starts.
            bool unwrapped = false;
            var hid = _vis[g].hid;
            for (int i = 0; i < pieces && v.foils != null && i < v.foils.Length; i++)
            {
                if (!v.foils[i].gameObject.activeSelf) continue;
                if (hid != null && i < hid.Length) hid[i] = false;
                StartCoroutine(RevealPop(v, i));
                unwrapped = true;
            }
            if (unwrapped) yield return new WaitForSeconds(.4f);   // RevealPop takes .36 s
            audioManager.Play(art.sizzle, .3f);   // softer (user 2026-12-05: serve sounds were too loud)
            Haptics.Medium();
            // bring the finished tray to the front so its glow, sparkles, steam and "Perfect!" are not hidden behind the
            // trays to its right (user 2026-11-21); the fly layer stays on top of everything
            v.transform.SetAsLastSibling();
            ui.flyLayer.SetAsLastSibling();
            v.SetLit(true, art);
            StartCoroutine(Tween.Fade(v.glow, .9f, .25f));
            StartCoroutine(SteamLoop(v, 1.6f));
            StartCoroutine(Sparkles(v));
            if (v.cookFlames == null) StartCoroutine(PopWord(v.perfect));
            for (int i = 0; i < pieces; i++) StartCoroutine(Sizzle(v.slots[i], i * .05f));

            if (cookOnComplete) yield return CookTray(v, fa, pieces);
            else yield return CookShow(v, pieces);   // v2: flames, fan, gochujang glaze, "Sizzling!" (Satay Grill juice)

            // the customer standing above this tray ordered it
            var c = CustomerForTray(g);
            if (c != null)
            {
                yield return ServeSkewer(v, fa, pieces, c);
                yield return Cheer(c, false);
            }
            else for (int i = 0; i < pieces; i++) v.HideSlot(i);

            _served++;
            _history.Clear();
            UpdateOrders(true);
            // (the serve chime already played when the skewer landed)
            Haptics.Medium();
            // the level's last order: the tray and customer leave like every other serve (Aaron 2026-11-26: "on the last
            // grill, the disappearing part of the animation seems to be cut off"), and the grey helper trays left behind
            // slide back to the centre (Aaron 2026-11-27: "this step seems to be missing"). The layout keeps the level's
            // size (StageLayout.fitTrays), so the slide lands exactly where the re-bound row sits: no jump.
            yield return ShiftRow(g, c);
            if (_served >= _totalOrders) yield break;
            UnlockFor(food);
            SyncCounters();
            if (_tipSticky && _tipCo != null && !_won) StartCoroutine(Tween.Fade(ui.tip, 1f, .25f));   // the tutorial tip comes back
        }

        /// <summary>The served tray shrinks away and its customer sinks behind the counter.</summary>
        IEnumerator LeaveTray(int g, CustomerView leaving)
        {
            var gone = ui.grills[g];
            if (leaving != null)
            {
                StartCoroutine(Tween.Scale(leaving.bubble, Vector3.zero, .2f, Ease.InCubic));
                StartCoroutine(Tween.Move(leaving.body, new Vector2(0f, CustomerView.SunkY), .28f, Ease.InCubic));
                StartCoroutine(TakePlate(leaving));   // they take their food along (the full plate used to stay behind)
                // their heart used to hang in the empty air after they left: it floats up and fades as they go
                if (leaving.emote != null && leaving.emote.gameObject.activeSelf) StartCoroutine(EmoteDrift(leaving.emote));
            }
            StartCoroutine(Tween.Fade(gone.glow, 0f, .2f));
            yield return Tween.Run(.26f, k => { float sc = 1f - Ease.InCubic(k); gone.rect.localScale = new Vector3(sc, sc, 1f); });
            gone.gameObject.SetActive(false);
            yield return new WaitForSeconds(.04f);   // let the customer finish sinking (.28 s) before anything else moves
        }

        /// <summary>A leaving customer's emote rises a little and fades out (EmoteAnim's own hold then finds it gone).</summary>
        IEnumerator EmoteDrift(Image e)
        {
            var rt = e.rectTransform;
            float a = e.color.a; Vector3 s = rt.localScale;   // (EmoteAnim keeps moving it up; this grows and fades it)
            yield return Tween.Run(.3f, k =>
            {
                if (!e.gameObject.activeSelf) return;
                rt.localScale = s * (1f + .3f * Ease.OutCubic(k));
                GrillView.SetAlpha(e, a * (1f - k));
            });
            e.gameObject.SetActive(false);
        }

        /// <summary>Tray g and its customer leave; trays after it slide left; the next queued tray slides in from the right.</summary>
        IEnumerator ShiftRow(int g, CustomerView leaving)
        {
            // 1) the served tray shrinks away, its customer sinks behind the counter (the player may keep playing)
            yield return LeaveTray(g, leaving);
            ClearPlate(leaving);

            // 2) the row changes its tray numbers now: wait for a drag / landing move to finish, then hold input for the
            //    slide so no move can start against the old numbers
            while (_busy || _dragging) yield return null;
            if (_selected >= 0) Deselect();
            _busy = true;
            int nBefore = _vis.Count;
            var e = _board.ServeAt(g);
            _serveQueue.RemoveAt(0);
            for (int i = 0; i < _serveQueue.Count; i++) if (_serveQueue[i] > g) _serveQueue[i]--;
            bool arrived = e.Arrived;
            int queueIndex = arrived ? _board.QueueNext - 1 : -1;

            _vis.RemoveAt(g);
            if (arrived && queueIndex >= 0)
            {
                int t = _board.QueueTarget(queueIndex);
                var qh = _board.QueueHidden(queueIndex);
                if (qh.Length > 0) qh[qh.Length - 1] = false;   // the bottom piece is always visible
                _vis.Add(new VisTray { stack = _board.QueueStack(queueIndex), target = t, face = t >= 0 ? NextFace() : -1, who = t >= 0 ? NewCustomer(0f) : 0, hid = qh, lockPlus1 = _board.QueueLock(queueIndex) + 1, ice = _board.QueueIce(queueIndex) });
            }
            int nAfter = _vis.Count;

            // 2) everything else slides to its new place (and the row re-centres if it got shorter)
            // v4 grid: trays reflow through the grid (x and y); customers re-space in their row by rank
            var lay = ui.layout;
            var tweens = new List<(RectTransform rt, Vector2 from, Vector2 to)>();
            for (int j = 0; j < nBefore; j++)
            {
                if (j == g) continue;
                int nj = j > g ? j - 1 : j;
                var rt = ui.grills[j].rect;
                tweens.Add((rt, rt.anchoredPosition, lay.TrayPos(nj, nAfter)));
            }
            int mAfter = 0;
            foreach (var vt in _vis) if (vt.target >= 0) mAfter++;
            foreach (var c in ui.customers)
            {
                if (!c.gameObject.activeSelf || c == leaving || c.tray < 0) continue;
                int nj = c.tray > g ? c.tray - 1 : c.tray, rank = 0;
                for (int t = 0; t < nj && t < _vis.Count; t++) if (_vis[t].target >= 0) rank++;
                var p0 = c.rect.anchoredPosition;
                tweens.Add((c.rect, p0, new Vector2(lay.oneRow ? lay.CustomerXOverTray(nj, nAfter) : lay.CustomerX(rank, mAfter), p0.y)));
            }
            if (arrived) audioManager.Play(art.whoosh, .25f, .95f);
            yield return Tween.Run(.34f, k =>
            {
                float e2 = Ease.InOutCubic(k);
                foreach (var (rt, from, to) in tweens) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, e2);
            });

            // 3) the views follow the new row (same picture, now bound to the right trays); a tray still waiting for its
            //    serve hasn't started it, so its normal full look is right
            BindRow();
            BindCustomers();
            _busy = false;

            // 4) the new tray slides in from the right, its customer pops up behind the counter
            if (arrived)
            {
                int i = nAfter - 1;
                var rt = ui.grills[i].rect;
                float home = rt.anchoredPosition.x;
                rt.anchoredPosition = new Vector2(home + 900f, rt.anchoredPosition.y);
                CustomerView nc = null;
                foreach (var c in ui.customers) if (c.gameObject.activeSelf && c.tray == i) nc = c;
                if (nc != null) StartCoroutine(Arrive(nc, .12f));
                yield return Tween.Run(.42f, k => rt.anchoredPosition = new Vector2(Mathf.LerpUnclamped(home + 900f, home, Ease.OutBack(k, 1.1f)), rt.anchoredPosition.y));
                rt.anchoredPosition = new Vector2(home, rt.anchoredPosition.y);
                audioManager.Play(art.pop, .3f, 1.05f);
            }
        }

        /// <summary>
        /// Aaron 2026-11-25: "once a skewer is completed, it would look cleaner if it detached fully from the grill, then
        /// used that same skewer for the fly-up animation." The flying skewer (<see cref="GameUi.serveSkewer"/>) takes the
        /// exact pose of the tray's own long skewer and food, and the tray's skewer is hidden in the same frame, so the
        /// player sees the real skewer: it dips, pulls straight up until its tip clears the grill (the food slides
        /// together on the way and the stick shortens to the order skewer's layout), then flies in an arc to the
        /// customer, tilting and shrinking until it sits exactly on the order skewer in their bubble.
        /// </summary>
        IEnumerator ServeSkewer(GrillView v, GameArt.FoodArt fa, int pieces, CustomerView c)
        {
            var sk = ui.serveSkewer;
            var fly = ui.flyLayer;
            sk.Set(fa, pieces, GrillView.TrayW(fa));   // compact layout = the bubble's order skewer
            if (v.cookFlames != null && !cookOnComplete) sk.SetCook(1f, 1f);   // seared + sauced by the cook show

            // 1) hand-off: the flying skewer copies the tray's skewer and food exactly (tray-local units; scale s0 maps
            //    them to the fly layer), then the tray's own skewer and food are hidden in the same frame
            var ysA = new float[pieces]; var wA = new float[pieces];
            for (int i = 0; i < pieces; i++)
            {
                var f = v.foods[i].rectTransform;
                ysA[i] = v.rect.InverseTransformPoint(f.position).y;
                wA[i] = f.rect.width * f.lossyScale.x / v.rect.lossyScale.x;
            }
            var skr = v.skewer.rectTransform;
            float topA = skr.anchoredPosition.y + skr.rect.height * .5f, botA = skr.anchoredPosition.y - skr.rect.height * .5f;
            var ysB = new float[pieces]; var wB = new float[pieces];
            for (int i = 0; i < pieces; i++) { ysB[i] = sk.PieceY(i); wB[i] = sk.PieceWidth; }
            float topB = sk.CompactTop, botB = sk.CompactBottom;
            var ys = new float[pieces]; var ws = new float[pieces];
            void Morph(float t)
            {
                for (int i = 0; i < pieces; i++) { ys[i] = Mathf.LerpUnclamped(ysA[i], ysB[i], t); ws[i] = Mathf.Lerp(wA[i], wB[i], t); }
                sk.Pose(ys, ws, Mathf.LerpUnclamped(topA, topB, t), Mathf.LerpUnclamped(botA, botB, t));
            }

            Vector2 p0 = fly.InverseTransformPoint(v.rect.position);
            float s0 = v.rect.lossyScale.x / fly.lossyScale.x;
            sk.SetTilt(0f);
            Morph(0f);
            sk.rect.anchoredPosition = p0;
            sk.rect.localScale = new Vector3(s0, s0, 1f);
            sk.rect.SetAsLastSibling();
            sk.gameObject.SetActive(true);
            v.skewer.enabled = false;
            for (int i = 0; i < pieces; i++) v.HideSlot(i);
            HideCookWords(v);

            float oldTimeScale = Time.timeScale;
            if (serveSlowMotion > 0f) Time.timeScale = serveSlowMotion;

            // 2) a small dip (getting a grip), then the skewer comes out of the grill (the food slides together and the
            //    stick shortens on the way), then it flies to the customer and lands on the order skewer in their bubble
            float grillTop = v.grill.rectTransform.anchoredPosition.y + v.grill.rectTransform.rect.height * .5f;
            // v2: the skewer lands flat on the customer's plate on the counter (Satay Grill), sized to fit inside it
            bool toPlate = c.plateFood != null;
            var target = toPlate ? c.plate : c.order.rect;
            Vector2 p2 = fly.InverseTransformPoint(target.position);
            float s2 = target.lossyScale.x / fly.lossyScale.x;
            float tilt2 = CustomerView.OrderTilt;
            if (toPlate)
            {
                float len = Mathf.Max(1f, sk.CompactTop - sk.CompactBottom);
                s2 *= CustomerView.PlateSkewerLen / len;
                tilt2 = -90f;
                // the plate's centre, minus the skewer's own middle (it is rotated flat: local +y points to +x)
                Vector2 plateCentre = fly.InverseTransformPoint(c.plate.TransformPoint(new Vector3(0f, CustomerView.PlateY + 4f, 0f)));
                p2 = plateCentre - new Vector2((sk.CompactTop + sk.CompactBottom) * .5f * s2, 0f);
            }
            void Place(Vector2 p, float scale, float tilt)
            {
                sk.rect.anchoredPosition = p;
                sk.rect.localScale = new Vector3(scale, scale, 1f);
                sk.SetTilt(tilt);
            }
            Vector2 Bez(Vector2 a, Vector2 b, Vector2 cc, float k) { float u = 1f - k; return u * u * a + 2f * u * k * b + k * k * cc; }

            yield return Tween.Run(.07f, k => sk.rect.anchoredPosition = p0 + new Vector2(0f, -14f * s0 * Mathf.Sin(k * Mathf.PI * .5f)));
            audioManager.Play(art.pop, .45f, 1.1f);
            Haptics.Light();
            Vector2 pDip = sk.rect.anchoredPosition;

            // Aaron 2026-11-26 picked "Lift and Turn" from 4 options (straight lift, lift and turn, quick zip, side swing;
            // videos in Build/ServeStyles): it comes out while turning to lie flat (the bubble's angle) and shrinking, so
            // it clears the grill as a short horizontal skewer just above the grill (below the faces), then hops up into
            // the bubble. The straight lift covered the customer's face.
            float sMid = Mathf.Lerp(s0, s2, .45f);
            var pOut = p0 + new Vector2(0f, (grillTop + 40f) * s0);
            yield return Tween.Run(.34f, k =>
            {
                float e = Ease.OutCubic(k);
                Place(Vector2.LerpUnclamped(pDip, pOut, Ease.OutBack(k, 1.1f)), Mathf.Lerp(s0, sMid, e), Mathf.Lerp(0f, tilt2, e));
                Morph(e);
            });
            Morph(1f);
            var p1 = new Vector2((pOut.x + p2.x) * .5f, Mathf.Max(pOut.y, p2.y) + 90f);
            audioManager.Play(art.whoosh, .2f, 1.05f);
            yield return Tween.Run(.36f, k => Place(Bez(pOut, p1, p2, k), Mathf.Lerp(sMid, s2, k), tilt2), Ease.InOutCubic);
            Place(p2, s2, tilt2);
            if (serveSlowMotion > 0f) Time.timeScale = oldTimeScale;
            sk.gameObject.SetActive(false);
            audioManager.Play(art.serve, .6f);   // soft low swell (user pick 2026-12-05, option D pitched down); the old chime was hated
            if (toPlate) StartCoroutine(PlateLanded(c, fa, pieces, sk.PieceWidth));
            StartCoroutine(Tween.Bounce(c.bubble, .14f, .22f, c.bubbleScale));   // the order bubble reacts, then gets its check (Cheer)
        }

        IEnumerator Cheer(CustomerView c, bool leave = true)
        {
            c.anim = true;
            SetMood(c, Mood.Happy);
            ShowEmote(c, art.emoteHeart, 1.1f);
            c.check.gameObject.SetActive(true);
            c.check.rectTransform.localScale = Vector3.zero;
            StartCoroutine(Tween.Scale(c.check.rectTransform, Vector3.one, .35f, Ease.OutElastic));
            // no coin here: it clashed with the serve chime
            var b = c.body;
            yield return Tween.Run(.45f, k =>
            {
                float hop = Mathf.Sin(k * Mathf.PI * 2f) * 26f * (1f - k);
                b.anchoredPosition = new Vector2(0f, CustomerView.BodyY + Mathf.Abs(hop));
                float sq = Mathf.Sin(k * Mathf.PI * 4f) * .06f * (1f - k);
                b.localScale = new Vector3(1f + sq, 1f - sq, 1f);
            });
            b.localScale = Vector3.one;
            c.anim = false;
            if (leave) StartCoroutine(Leave(c));
        }

        IEnumerator SteamLoop(GrillView v, float duration)
        {
            float t = 0f;
            for (int i = 0; i < v.steam.Length; i++) v.steam[i].gameObject.SetActive(true);
            var basePos = new Vector2[v.steam.Length];
            for (int i = 0; i < v.steam.Length; i++) basePos[i] = v.steam[i].rectTransform.anchoredPosition;
            while (t < duration)
            {
                t += Time.deltaTime;
                for (int i = 0; i < v.steam.Length; i++)
                {
                    float ph = (t * .9f + i * .45f) % 1f;
                    var rt = v.steam[i].rectTransform;
                    rt.anchoredPosition = basePos[i] + new Vector2(Mathf.Sin((t + i) * 3f) * 10f, ph * 90f);
                    float fade = Mathf.Clamp01(1f - t / duration * .8f);
                    GrillView.SetAlpha(v.steam[i], Mathf.Sin(ph * Mathf.PI) * .85f * fade);
                    rt.localScale = Vector3.one * (.8f + ph * .4f);
                }
                yield return null;
            }
            for (int i = 0; i < v.steam.Length; i++) { v.steam[i].rectTransform.anchoredPosition = basePos[i]; v.steam[i].gameObject.SetActive(false); }
        }

        IEnumerator Sparkles(GrillView v)
        {
            for (int i = 0; i < v.sparkles.Length; i++)
            {
                StartCoroutine(OneSparkle(v.sparkles[i], i * .08f));
            }
            yield break;
        }

        IEnumerator OneSparkle(Image s, float delay)
        {
            yield return new WaitForSeconds(delay);
            s.gameObject.SetActive(true);
            var rt = s.rectTransform;
            yield return Tween.Run(.9f, k =>
            {
                float sc = k < .3f ? Ease.OutBack(k / .3f) : 1f - (k - .3f) / .7f * .6f;
                rt.localScale = Vector3.one * sc;
                rt.localRotation = Quaternion.Euler(0f, 0f, k * 90f);
                GrillView.SetAlpha(s, k < .6f ? 1f : (1f - k) / .4f);
            });
            s.gameObject.SetActive(false);
        }

        IEnumerator PopWord(Image w)
        {
            w.gameObject.SetActive(true);
            var rt = w.rectTransform;
            var basePos = rt.anchoredPosition;
            GrillView.SetAlpha(w, 1f);
            rt.localScale = Vector3.zero;
            yield return Tween.Scale(rt, Vector3.one, .35f, t => Ease.OutBack(t, 2.2f));
            yield return new WaitForSeconds(.45f);
            yield return Tween.Run(.35f, k => { rt.anchoredPosition = basePos + new Vector2(0f, k * 40f); GrillView.SetAlpha(w, 1f - k); });
            rt.anchoredPosition = basePos;
            w.gameObject.SetActive(false);
        }

        IEnumerator Sizzle(RectTransform slot, float delay)
        {
            yield return new WaitForSeconds(delay);
            yield return Tween.Run(.5f, k =>
            {
                float j = Mathf.Sin(k * Mathf.PI * 8f) * (1f - k);
                slot.localScale = new Vector3(1f + j * .05f, 1f - j * .05f, 1f);
                slot.localRotation = Quaternion.Euler(0f, 0f, j * 4f);
            });
            slot.localScale = Vector3.one; slot.localRotation = Quaternion.identity;
        }

        IEnumerator Puff(RectTransform slot)
        {
            yield return Tween.Run(.2f, k => slot.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * .12f));
        }

        // ------------------------------------------------------------------ win (FishUp!-style "Well Done!")
        /// <summary>Multipliers on the bar under the reward, left to right (the mascot pointer slides across them).</summary>
        public static readonly int[] WinMults = { 2, 3, 5, 3, 2 };
        [Tooltip("The x2-x5 bar and its ad button on the win screen when Remote Config has no \"win_ad_reward_enabled\" value. OFF: Aaron 2026-12-28.")]
        public bool winAdReward = false;
        /// <summary>The lone "Continue" button moves up into the space the hidden x2-x5 bar leaves.</summary>
        const float WinSoloLift = 110f;
        int _winMult = 2;
        bool _pointerRun, _claiming;

        IEnumerator Win()
        {
            _won = true;
            Sdk.LevelWin(_levelNumber, LevelMode, LevelSeconds, _usedBooster, _viewedAd);
            if (_levelNumber == tutorialLevels) Sdk.TutorialComplete();   // the hand-held levels are done (sent once)
            _busy = true;
            _claiming = false;
            audioManager.SetAmbience(art.sizzleLoop, false);
            // save progress the moment the level is beaten (not only when "Claim" is pressed), so closing the app on
            // the win screen doesn't replay a finished level
            if (!useTestLevel && !(limitToTenLevels && _levelNumber + 1 > 10) && !(DemoOn && _levelNumber + 1 > demoBank.levels.Count)
                && SaveData.Level <= _levelNumber)
                SaveData.Level = _levelNumber + 1;
            yield return new WaitForSeconds(.35f);   // was 1.1 s: just long enough to see the last customer cheer
            int par = Mathf.Max(1, _level.par);
            if (moveRule == MoveRule.SingleTop && _level.rule != MoveRule.SingleTop) par = par * 3 / 2; // single moves take longer
            int stars = _moves <= par + 2 ? 3 : _moves <= par * 3 / 2 + 2 ? 2 : 1;
            _winReward = (10 + stars * 5) * (_level.hard ? 2 : 1);   // Hard levels pay double (Sort Streak)
            ui.winCoins.text = _winReward.ToString();
            if (ui.winPileText != null) ui.winPileText.text = _winReward.ToString();
            UpdateWinTrack();
            ui.winCoinPillText.text = _shownCoins.ToString("N0");
            UpdateWinMult(0);

            // the x2-x5 bar and "Claim xN" (an ad): Remote Config decides (Aaron 2026-12-28: off for this version), then
            // only from the level iKame's segment config allows (SDK doc: x2 coin button)
            bool x2 = Sdk.RemoteBool(Sdk.WinAdRewardKey, winAdReward) && Sdk.X2CoinAdAllowed;
            ui.winDouble.gameObject.SetActive(x2);
            ui.winMultBar.gameObject.SetActive(x2);
            // one button left: it goes to the middle of the two slots (the scene's positions, manual tweaks included)
            var nextRt = (RectTransform)ui.winNext.transform; var dblRt = (RectTransform)ui.winDouble.transform;
            if (_winNextHome == null) _winNextHome = nextRt.anchoredPosition;
            nextRt.anchoredPosition = x2 ? _winNextHome.Value
                : new Vector2((_winNextHome.Value.x + dblRt.anchoredPosition.x) * .5f, _winNextHome.Value.y + WinSoloLift);
            var pops = new Transform[] { ui.winWord, ui.winBubble, ui.winMultBar, ui.winNext.transform, ui.winDouble.transform };
            foreach (var t in pops) t.localScale = Vector3.zero;
            foreach (var sp in ui.winSparkles) GrillView.SetAlpha(sp, 0f);
            foreach (var c in ui.winFlyCoins) c.gameObject.SetActive(false);
            GrillView.SetAlpha(ui.winRays, 0f);

            var P = ui.winPopup;
            P.gameObject.SetActive(true); P.alpha = 1f; P.blocksRaycasts = true; P.interactable = false;
            GrillView.SetAlpha(ui.winDim, 0f);
            StartCoroutine(Tween.Run(.3f, k => GrillView.SetAlpha(ui.winDim, k * .95f)));

            // 2) "Well Done!" drops in, the coin pouch appears with sparkles and rays
            audioManager.Play(art.win, .9f);
            Haptics.Heavy();
            var wHome = ui.winWord.anchoredPosition;
            StartCoroutine(Tween.Run(.45f, k =>
            {
                ui.winWord.anchoredPosition = Vector2.LerpUnclamped(wHome + new Vector2(0f, 160f), wHome, Ease.OutBack(k, 1.6f));
                float s = Mathf.Min(1f, k * 2f); ui.winWord.localScale = new Vector3(s, s, 1f);
            }));
            yield return new WaitForSeconds(.2f);
            ui.winBubble.localScale = Vector3.one; // no pop, no pulse: the pouch stays one size (user, 2026-12-26)
            StartCoroutine(Tween.Run(.5f, k => GrillView.SetAlpha(ui.winRays, k * .32f)));
            StartCoroutine(WinAmbient());
            audioManager.Play(art.coin, .6f);
            yield return new WaitForSeconds(.3f);

            // 3) the multiplier bar and the two claim buttons pop up; the pointer starts sliding
            StartCoroutine(Tween.Scale(ui.winMultBar, Vector3.one, .35f, t => Ease.OutBack(t)));
            yield return new WaitForSeconds(.12f);
            StartCoroutine(Tween.Scale(ui.winNext.transform, Vector3.one, .35f, t => Ease.OutBack(t)));
            yield return new WaitForSeconds(.08f);
            StartCoroutine(Tween.Scale(ui.winDouble.transform, Vector3.one, .35f, t => Ease.OutBack(t)));
            _pointerRun = x2;   // no bar = no sliding pointer (and none of its ticks)
            if (x2) StartCoroutine(WinPointer());
            yield return new WaitForSeconds(.3f);
            P.interactable = true;
            if (_autoPlay) { yield return new WaitForSeconds(.3f); CollectWin(1, ui.winNext.transform); }
        }

        /// <summary>The sausage slides back and forth along the bar; the "Claim xN" button follows the segment under it.</summary>
        IEnumerator WinPointer()
        {
            var bar = ui.winMultBar; var ptr = ui.winPointer;
            // v2 mult_bar.png: 788 px of uneven segments (X5 widest), see GrillSortSetup.WinSegs
            float[] segs = { .18f, .2f, .24f, .2f, .18f };
            float w = 788f, t = 0f;
            while (_pointerRun && ui.winPopup.gameObject.activeSelf)
            {
                t += Time.deltaTime;
                float x = Mathf.PingPong(t * 520f, w - 20f) - (w - 20f) * .5f;
                ptr.anchoredPosition = new Vector2(x, ptr.anchoredPosition.y);
                ptr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 14f) * 6f);
                float f = (x + w * .5f) / w, acc = 0f; int i = segs.Length - 1;
                for (int k = 0; k < segs.Length; k++) { acc += segs[k]; if (f < acc) { i = k; break; } }
                UpdateWinMult(i);
                yield return null;
            }
            ptr.localRotation = Quaternion.identity;
        }

        void UpdateWinMult(int segment)
        {
            int m = WinMults[segment];
            if (m == _winMult && ui.winDoubleLabel.text.EndsWith(m.ToString())) return;
            _winMult = m;
            ui.winDoubleLabel.text = $"Claim x{m}";
            ui.winDoubleAmount.text = (_winReward * m).ToString();
            if (_pointerRun) audioManager.Play(art.click, .25f, 1f + segment * .08f);
        }

        /// <summary>Rays turn and sparkles twinkle round the still coin pouch while the screen is open.</summary>
        IEnumerator WinAmbient()
        {
            var rays = ui.winRays.rectTransform;
            float t = 0f;
            while (ui.winPopup.gameObject.activeSelf)
            {
                t += Time.deltaTime;
                rays.localRotation = Quaternion.Euler(0f, 0f, -t * 14f);
                for (int i = 0; i < ui.winSparkles.Length; i++)
                {
                    float ph = (t * .8f + i * .17f) % 1f;
                    float a = ph < .5f ? Mathf.Sin(ph * 2f * Mathf.PI) : 0f;
                    var rt = ui.winSparkles[i].rectTransform;
                    rt.localScale = Vector3.one * (.5f + a * .6f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, t * 70f + i * 40f);
                    GrillView.SetAlpha(ui.winSparkles[i], a);
                }
                yield return null;
            }
        }

        int _winReward;

        void CollectWin(int mult, Transform from)
        {
            if (!_won || _claiming) return;
            _claiming = true;
            _pointerRun = false;
            ui.winPopup.interactable = false;
            Click();
            int reward = _winReward * mult;
            int before = _shownCoins;
            SaveData.Coins += reward;
            // hard currency: the level's own reward is a gift, the extra from "Claim xN" came from an ad (doc group_placement)
            Sdk.Coins(_winReward, "level_win", Sdk.GiftIn);
            if (mult > 1) Sdk.Coins(_winReward * (mult - 1), "win_multiplier", Sdk.AdsIn);
            _shownCoins = SaveData.Coins;
            ui.StartCoroutine(ClaimAndGo(from, before, SaveData.Coins));
        }

        /// <summary>Coins burst out of the pressed button and fly into the coin pill, which counts up; then the next level.</summary>
        IEnumerator ClaimAndGo(Transform from, int coinsFrom, int coinsTo)
        {
            if (!_autoPlay)
            {
                var coins = ui.winFlyCoins;
                var target = ui.winCoinPillIcon;
                int landed = 0;
                StartCoroutine(Tween.Bounce(from, .12f, .2f));
                for (int i = 0; i < coins.Length; i++) ui.StartCoroutine(FlyCoin(coins[i], from.position, target, i * .045f, () =>
                {
                    landed++;
                    ui.winCoinPillText.text = Mathf.RoundToInt(Mathf.Lerp(coinsFrom, coinsTo, landed / (float)coins.Length)).ToString("N0");
                    audioManager.Play(art.star, .45f, 1.1f + landed * .03f);
                    ui.StartCoroutine(Tween.Bounce(target, .18f, .15f));
                }));
                audioManager.Play(art.coin, .8f);
                while (landed < coins.Length) yield return null;
                yield return new WaitForSeconds(.35f);
            }
            ui.coinText.text = coinsTo.ToString("N0");
            ClosePopup(ui.winPopup);
            int next = _levelNumber + 1;
            if (DemoOn && next > demoBank.levels.Count)
            {
                SaveData.Level = 1;
                StartCoroutine(Tween.Delay(.3f, () =>
                {
                    LoadLevel(1);
                    ShowMessage("All Done!", "That's all 5 tiers: Easy, Medium, Hard, Very Hard and Super Hard.\nThanks for playing!");
                }));
                yield break;
            }
            if (limitToTenLevels && !useTestLevel && next > 10)
            {
                SaveData.Level = 1;
                StartCoroutine(Tween.Delay(.3f, () =>
                {
                    LoadLevel(1);
                    ShowMessage("All Done!", "Thanks for playing the first 10 levels.\nThe full game has many more.");
                }));
                yield break;
            }
            if (!useTestLevel) SaveData.Level = next;
            // iKame SDK: the level interstitial after a win (its time + level rules decide whether one shows); the next
            // level starts when it closes, or at once when none shows
            bool interDone = false;
            Sdk.ShowLevelInterstitial(IKame.EAdPlacementLevel.WinLevel, () => interDone = true);
            while (!interDone) yield return null;
            if (UseHome(next) && !_autoPlay) { ui.StartCoroutine(HomeBetween(next)); yield break; }
            if (loadingBetweenLevels && ui.loading != null && !_autoPlay) ui.StartCoroutine(LoadingBetween(next));
            else StartCoroutine(Tween.Delay(.3f, () => LoadLevel(next)));
        }

        IEnumerator FlyCoin(RectTransform c, Vector3 from, RectTransform target, float delay, System.Action landed)
        {
            yield return new WaitForSeconds(delay);
            c.gameObject.SetActive(true);
            var rnd = (Vector3)(Random.insideUnitCircle * 120f) * c.lossyScale.x;
            var burst = from + rnd + new Vector3(0f, 60f, 0f) * c.lossyScale.x;
            c.position = from; c.localScale = Vector3.one * .6f;
            yield return Tween.Run(.18f, k => { c.position = Vector3.Lerp(from, burst, Ease.OutCubic(k)); c.localScale = Vector3.one * Mathf.Lerp(.6f, 1.05f, k); });
            var p0 = c.position; var p2 = target.position;
            var p1 = (p0 + p2) * .5f + new Vector3(-160f, 0f, 0f) * c.lossyScale.x;
            yield return Tween.Run(.5f, k =>
            {
                float u = 1f - k;
                c.position = u * u * p0 + 2f * u * k * p1 + k * k * p2;
                c.localScale = Vector3.one * Mathf.Lerp(1.05f, .7f, k);
            }, Ease.InOutCubic);
            c.gameObject.SetActive(false);
            landed();
        }

        IEnumerator CountCoins()
        {
            int from = _shownCoins, to = SaveData.Coins;
            _shownCoins = to;
            yield return Tween.Run(.6f, k => ui.coinText.text = Mathf.RoundToInt(Mathf.Lerp(from, to, k)).ToString("N0"));
            StartCoroutine(Tween.Bounce(ui.coinIcon, .2f, .3f));
        }

        // ------------------------------------------------------------------ boosters
        void RefreshBoosters()
        {
            for (int i = 0; i < ui.boosterCounts.Length; i++)
            {
                int n = SaveData.Booster(i);
                ui.boosterCounts[i].text = n > 0 ? n.ToString() : Sdk.ItemAdAllowed ? "+" : "0";   // "+" = get one with an ad
            }
            RefreshBoosterLooks();
        }

        void UseBooster(int i)
        {
            if (!_boosters) return;
            if (Settling || _won || _dragging) return;   // boosters wait for running serves (Undo / Shuffle need a settled row)
            if (verboseLog) Debug.Log($"[Grill Sort] booster {BoosterName(i)} from {System.Environment.StackTrace}");
            Click();
            if (BoosterLocked(i)) { Toast($"{BoosterName(i)} unlocks at Level {BoosterUnlock[i]}"); Shake(ui.boosters[i].transform); return; }
            if (SaveData.Booster(i) <= 0)
            {
                // "Get with ad" only from the level iKame's segment config allows (SDK doc: item ad button)
                if (!Sdk.ItemAdAllowed) { Toast($"No {BoosterName(i)} left"); Shake(ui.boosters[i].transform); return; }
                Sdk.UiClick("button_booster_ad_" + BoosterPlacement[i], "game_scene");
                Services.Ads.ShowRewarded("booster_" + BoosterPlacement[i], ok =>
                {
                    if (!ok) return;
                    _viewedAd = true;
                    SaveData.SetBooster(i, SaveData.Booster(i) + 1);
                    Sdk.BoosterIn(BoosterPlacement[i], 1, "ads_reward", viaAds: true);
                    RefreshBoosters();
                    Toast("+1 " + BoosterName(i));
                });
                return;
            }
            Sdk.UiClick("button_booster_" + BoosterPlacement[i], "game_scene");
            bool used = i switch
            {
                0 => DoUndo(),
                1 => DoHint(),
                2 => DoShuffle(),
                _ => AddExtraSkewer(),
            };
            if (i == 1 && _hintSearching) StartCoroutine(Tween.Bounce(ui.boosters[i].transform, .15f, .3f));   // Hint charges itself when its move shows
            if (used)
            {
                ChargeBooster(i);
                StartCoroutine(Tween.Bounce(ui.boosters[i].transform, .15f, .3f));
            }
        }

        static string BoosterName(int i) => i switch { 0 => "Undo", 1 => "Hint", 2 => "Shuffle", _ => "Extra Tray" };

        bool DoUndo()
        {
            if (_history.Count == 0) { Toast("Nothing to undo"); return false; }
            StopHint();
            Deselect();
            var (b, mv) = _history.Pop();
            _board = b; _moves = mv;
            SyncVisFromBoard();
            RedrawAll(true);
            CheckStuck(false);   // back to a winnable board clears the warning; still dead = warn again
            return true;
        }

        bool _hintSearching;

        /// <summary>
        /// Hint booster: the search runs on a worker thread (it can take ~0.5 s on hard boards) and the booster is only
        /// charged when a move is shown. Only a PROVEN dead end opens the stuck popup; a search that merely ran out of
        /// budget says so instead (it used to open "Out of Moves!" on winnable boards, user 2026-11-23).
        /// Returns false: UseBooster must not charge it; HintWhenReady does.
        /// </summary>
        // ---- hints and autoplay follow one proven solution (2026-11-26: on the bigger demo boards the quick NextMove
        // search could flip a move back and forth). The plan maps each board on the solution path to its next move;
        // when the player leaves the path, a fresh full solve from there extends the plan.
        readonly Dictionary<string, Move> _plan = new Dictionary<string, Move>();
        static string PlanKey(Board b) => b.ToString() + "|" + b.QueueNext;

        static Dictionary<string, Move> BuildPlan(Board start, MoveRule rule, int exact = 300000, int fallback = 1500000)
        {
            var map = new Dictionary<string, Move>();
            var r = Solver.Solve(start.Clone(), rule, exact, fallback);
            if (!r.Solvable) return map;
            var b = start.Clone();
            foreach (var m in r.Moves)
            {
                map[PlanKey(b)] = m;
                if (!b.TryMakeMove(rule, m.From, m.Index, m.To, out var mm)) break;
                b.Apply(mm);
            }
            return map;
        }

        /// <summary>The next move of a proven solution from board <paramref name="b"/> (thread-safe).</summary>
        Move? SmartNext(Board b, MoveRule rule, out bool dead)
        {
            // Speed first (2026-12-01 play test: Hint took 4-8 s once the board left the saved solution, e.g. after Shuffle or
            // the player's own moves, because the first try was a 1.8M-node solve). Order now: plan lookups (instant), a
            // small plan solve (< ~0.5 s), the escalating hint search (worst ~1.3 s), and the big solve only as a last resort.
            dead = false;
            string k = PlanKey(b);
            lock (_plan) if (_plan.TryGetValue(k, out var m)) return m;
            // An empty tray without a customer that the plan doesn't know (the Extra tray): a win that leaves it alone is
            // still a win, so follow the plan as if it weren't there.
            var empties = new List<int>();
            for (int r = b.SkewerCount - 1; r >= 0; r--) if (b.Count(r) == 0 && b.Target(r) < 0) empties.Add(r);
            Move Shift(Move mv, int r) { if (mv.From >= r) mv.From++; if (mv.To >= r) mv.To++; return mv; }
            foreach (int r in empties)
                lock (_plan) if (_plan.TryGetValue(PlanKey(b.Without(r)), out var mv)) return Shift(mv, r);
            // small solves: the board as it is, then without an empty spare tray (far fewer positions)
            Move? Quick(Board x)
            {
                var part = BuildPlan(x, rule, 40000, 120000);
                if (!part.TryGetValue(PlanKey(x), out var q)) return null;
                lock (_plan) foreach (var kv in part) _plan[kv.Key] = kv.Value;
                return q;
            }
            foreach (int r in empties) { var q = Quick(b.Without(r)); if (q.HasValue) return Shift(q.Value, r); }
            var q0 = Quick(b);
            if (q0.HasValue) return q0;
            // the escalating hint search; keep its WHOLE line so the next hints follow the same route (one move at a time
            // from fresh searches sent the player back and forth on 10 of 50 levels in the play test)
            var line = Solver.Line(b, rule, out dead);
            if (line != null && line.Count > 0)
            {
                var map = new Dictionary<string, Move>();
                var x = b.Clone();
                foreach (var mv in line)
                {
                    map[PlanKey(x)] = mv;
                    if (!x.TryMakeMove(rule, mv.From, mv.Index, mv.To, out var applied)) break;
                    x.Apply(applied);
                }
                lock (_plan) foreach (var kv in map) _plan[kv.Key] = kv.Value;
                return line[0];
            }
            if (dead) return null;
            var fresh = BuildPlan(b, rule);   // last resort: the big solve
            if (fresh.TryGetValue(k, out var m2))
            {
                lock (_plan) foreach (var kv in fresh) _plan[kv.Key] = kv.Value;
                return m2;
            }
            return null;
        }

        void StartPlan()
        {
            lock (_plan) _plan.Clear();
            // a designed level carries its proven solution: the plan is ready at once (no search on the phone)
            if (_level.solution != null && _level.solution.Length > 0)
            {
                var b = _board.Clone();
                foreach (var v in _level.solution)
                {
                    var m = LevelData.Unpack(v);
                    lock (_plan) _plan[PlanKey(b)] = m;
                    if (!b.TryMakeMove(moveRule, m.From, m.Index, m.To, out var mm)) break;
                    b.Apply(mm);
                }
                return;
            }
            var snap = _board.Clone(); var rule = moveRule;
            System.Threading.Tasks.Task.Run(() =>
            {
                var map = BuildPlan(snap, rule);
                lock (_plan) foreach (var kv in map) _plan[kv.Key] = kv.Value;
            });
        }

        bool DoHint()
        {
            if (_hintSearching) return false;
            Deselect();
            StopHint();
            _hintSearching = true;
            var snapshot = _board.Clone();
            var rule = moveRule;
            var task = System.Threading.Tasks.Task.Run(() =>
            {
                var m = SmartNext(snapshot, rule, out bool dead);
                return (m, dead);
            });
            StartCoroutine(HintWhenReady(task, snapshot.ToString() + "|" + snapshot.QueueNext, _levelNumber));
            return false;
        }

        /// <summary>The free idle hint (levels up to 10): searched on a worker thread too, shown only if nothing changed.</summary>
        IEnumerator IdleHint(float duration)
        {
            _hintSearching = true;
            var snapshot = _board.Clone();
            string key = snapshot.ToString() + "|" + snapshot.QueueNext;
            int level = _levelNumber;
            var rule = moveRule;
            var task = System.Threading.Tasks.Task.Run(() => SmartNext(snapshot, rule, out _));
            while (!task.IsCompleted) yield return null;
            _hintSearching = false;
            if (task.IsFaulted || !task.Result.HasValue) yield break;
            if (level != _levelNumber || _won || Settling || _dragging || _selected >= 0 || _hintCo != null || AnyPopupOpen()) yield break;
            if (key != _board.ToString() + "|" + _board.QueueNext) yield break;
            _hintCo = StartCoroutine(HintAnim(task.Result.Value, duration));
        }

        IEnumerator HintWhenReady(System.Threading.Tasks.Task<(Move? m, bool dead)> task, string boardKey, int level)
        {
            Coroutine bob = null;
            for (float w = 0f; !task.IsCompleted; w += Time.unscaledDeltaTime)
            {
                if (bob == null && w > .25f) bob = StartCoroutine(BoosterWiggle(1));   // a slow search shows it is working
                yield return null;
            }
            if (bob != null) { StopCoroutine(bob); ui.boosters[1].transform.localScale = Vector3.one; }
            _hintSearching = false;
            if (task.IsFaulted) { Debug.LogException(task.Exception); yield break; }
            // the player moved / undid / changed level while it searched: that hint is for another board
            if (level != _levelNumber || _won || boardKey != _board.ToString() + "|" + _board.QueueNext) yield break;
            while (Settling || _dragging) yield return null;
            var (m, dead) = task.Result;
            if (m.HasValue)
            {
                ChargeBooster(1);
                StopHint();
                _hintCo = StartCoroutine(HintAnim(m.Value));
            }
            else if (dead) ShowStuck();
            else Toast("No good move from here. Try Undo!");
        }

        // Shuffle (fixed 2026-12-01, user: "the bottom buttons are stucking the game"): it used to try up to 40 boards with a
        // full solve each ON THE MAIN THREAD, and on 5-6 tray levels the small budget never proved one, so the game froze
        // ~6 s and then said "Couldn't shuffle". Now the search runs on a worker thread (input waits, ~0.1-1 s), each
        // candidate is proven winnable with the Hint search (A*, then the dive), and the booster is charged only when a
        // shuffle is applied (like Hint).
        bool _shuffling;
        const int ShuffleMaxMs = 3000;
        string NoShuffleText => _boosters ? "Shuffle can't help here. Try Undo!" : "That didn't work this time. Try Restart!";

        /// <param name="rescue">The stuck popup's rescue, not the booster: no booster is charged, and if no shuffle helps
        /// the <paramref name="paid"/> coins come back and the popup returns.</param>
        bool DoShuffle(bool rescue = false, int paid = 0)
        {
            if (_shuffling) return false;
            Deselect();
            StopHint();
            var src = _board.Clone();
            var rule = moveRule;
            uint seed = (uint)(System.DateTime.Now.Ticks & 0xffffffff);
            var task = System.Threading.Tasks.Task.Run(() => FindShuffle(src, rule, seed));
            StartCoroutine(ShuffleWhenReady(task, _levelNumber, rescue, paid));
            return false;
        }

        /// <summary>A shuffled copy of <paramref name="src"/> that is proven winnable, or null (thread-safe).</summary>
        static Board FindShuffle(Board src, MoveRule rule, uint seed)
        {
            var counts = new int[src.SkewerCount];
            var pieces = new List<int>();
            // locked trays keep their food; everything else is shuffled (and uncovered: a shuffle shows all wrapped food)
            bool Fixed(int s) => src.IsLocked(s) || src.Ice(s) > 0;   // locked and frozen trays keep their food
            for (int s = 0; s < src.SkewerCount; s++) { counts[s] = Fixed(s) ? 0 : src.Count(s); if (!Fixed(s)) pieces.AddRange(src.Stack(s)); }
            if (pieces.Count == 0) return null;
            var rng = new Mulberry32(seed);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int attempt = 0; attempt < 40 && clock.ElapsedMilliseconds < ShuffleMaxMs; attempt++)
            {
                rng.Shuffle(pieces);
                var nb = new Board(src.Capacity, src.Pieces);
                for (int qq = src.QueueNext; qq < src.QueueCount; qq++) nb.AddQueued(src.QueueStack(qq), src.QueueTarget(qq), src.QueueHidden(qq), src.QueueLock(qq), src.QueueIce(qq));
                int p = 0; bool bad = false;
                for (int s = 0; s < counts.Length; s++)
                {
                    if (Fixed(s)) nb.AddSkewer(src.Stack(s), src.Target(s), src.HiddenStack(s), src.Lock(s), src.Ice(s));
                    else nb.AddSkewer(pieces.GetRange(p, counts[s]), src.Target(s)); // trays keep their customers
                    p += counts[s];
                    if (nb.IsComplete(s)) bad = true;
                }
                if (bad || !nb.HasAnyMove(rule)) continue;
                // a move toward a found win = proven winnable (A* first, then the without-empty-tray and dive stages)
                if (Solver.NextMove(nb, rule, out _).HasValue) return nb;
            }
            return null;
        }

        IEnumerator ShuffleWhenReady(System.Threading.Tasks.Task<Board> task, int level, bool rescue, int paid)
        {
            _shuffling = true; _busy = true;   // no moves while the search runs (it is usually done in well under a second)
            var bounce = _boosters ? StartCoroutine(BoosterWiggle(2)) : null;
            while (!task.IsCompleted) yield return null;
            _shuffling = false;
            if (bounce != null) StopCoroutine(bounce);
            ui.boosters[2].transform.localScale = Vector3.one;
            if (level != _levelNumber) yield break;   // LoadLevel already reset everything
            _busy = false;
            if (_won) yield break;
            if (task.IsFaulted) Debug.LogException(task.Exception);
            var best = task.IsFaulted ? null : task.Result;
            if (best == null)
            {
                Toast(NoShuffleText);
                if (paid > 0)
                {
                    SaveData.Coins += paid; _shownCoins = SaveData.Coins; ui.coinText.text = _shownCoins.ToString("N0");
                    Sdk.Coins(paid, "revive_refund");
                }
                if (rescue) StuckLater();
                yield break;
            }
            _board = best;
            _history.Clear();
            SyncVisFromBoard();
            RedrawAll(true);
            CheckStuck(false);
            if (rescue) yield break;
            ChargeBooster(2);
            StartCoroutine(Tween.Bounce(ui.boosters[2].transform, .15f, .3f));
        }

        /// <summary>While Hint / Shuffle search: the booster bobs so the wait reads as "working", not stuck.</summary>
        IEnumerator BoosterWiggle(int i)
        {
            var t = ui.boosters[i].transform;
            while (true)
            {
                yield return Tween.Bounce(t, .1f, .25f);
                yield return new WaitForSeconds(.05f);
            }
        }

        // ------------------------------------------------------------------ stuck detection (user 2026-11-22, 2026-11-23)
        // After every move the solver checks in the background whether the board can still be won. The check is exact
        // (audited 2026-11-23 on all 50 baked levels: 4139 positions, never a false alarm, never a miss), but in ~80% of
        // dead ends food can STILL be moved, even onto a tray that then gets served, so popping "Out of Moves!" right
        // away was confusing (user 2026-11-23). Now:
        //  - nothing can move at all -> the "You're Stuck!" popup at once;
        //  - food can still move but the orders can't all be filled -> a warning toast + the Undo booster pulses; the
        //    popup only comes if the player makes StuckGraceMoves more moves without getting out of it.
        // The popup never opens mid-drag / mid-move.
        const int StuckPriceFor = 150;   // coins for the rescue (the client's games ask 190)
        const int StuckGraceMoves = 2;
        bool _stuckShown;
        int _stuckCheckId;
        int _deadMoves = -1;   // -1 = the board can be won; 0.. = moves made since the dead end was first spotted

        /// <param name="playerMove">false after Undo / a booster / the rescue: re-checks the board without counting it as
        /// one of the grace moves.</param>
        void CheckStuck(bool playerMove = true)
        {
            if (_won || _autoPlay) return;
            int id = ++_stuckCheckId;
            var snapshot = _board.Clone();
            var rule = moveRule;
            var task = System.Threading.Tasks.Task.Run(() => Solver.IsStuck(snapshot, rule));
            StartCoroutine(WaitStuck(task, id, playerMove));
        }

        IEnumerator WaitStuck(System.Threading.Tasks.Task<bool> task, int id, bool playerMove)
        {
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted || id != _stuckCheckId) yield break;   // a newer move superseded it
            if (!task.Result) { _deadMoves = -1; yield break; }       // still winnable (e.g. after Undo)
            yield return new WaitForSeconds(.45f);
            while (Settling || _dragging) yield return null;
            if (_won || id != _stuckCheckId || AnyPopupOpen()) yield break;
            bool firstSeen = _deadMoves < 0;
            if (firstSeen) _deadMoves = 0;
            else if (playerMove) _deadMoves++;
            if (_board.HasAnyMove(moveRule) && _deadMoves < StuckGraceMoves)
            {
                WarnDead(firstSeen);
                yield break;
            }
            ShowStuck();
        }

        /// <summary>Food can still move, but the orders can't all be filled any more: say so and point at Undo (boosters
        /// off: at Settings, where Restart is; the rescue popup comes after StuckGraceMoves either way).</summary>
        void WarnDead(bool first)
        {
            if (_boosters) Toast(first ? "Tricky spot! Undo a move to find a better way." : "Still tricky. Tap Undo to step back!", 3.5f);
            else Toast(first ? "Tricky spot! These orders can't all be served now." : "Still tricky. Restart from Settings for a fresh start!", 3.5f);
            audioManager.Play(art.invalid, .5f, .9f);
            StartCoroutine(Pulse(_boosters ? ui.boosters[0].transform : ui.pauseButton.transform));   // booster 0 = Undo
        }

        IEnumerator Pulse(Transform t)
        {
            for (int i = 0; i < 3; i++)
            {
                yield return Tween.Bounce(t, .18f, .3f);
                yield return new WaitForSeconds(.15f);
            }
        }

        void ShowStuck()
        {
            _stuckShown = true;
            StopHint();
            bool tray = !_extraUsed && _board.SkewerCount < ui.grills.Length;
            ui.stuckIcon.sprite = tray ? art.iconAddTray : art.iconShuffle;
            ui.stuckCaption.text = tray ? "Add 1 Tray and Continue" : "Shuffle the Grill and Continue";
            if (!_boosters)   // boosters off: the same rescue, but nothing names or shows a booster (user 2026-12-25)
            {
                ui.stuckIcon.sprite = ui.stuckGiveUp.Find("Icon").GetComponent<Image>().sprite;   // the heart of the Give Up page
                ui.stuckCaption.text = "Get a Second Chance!";
            }
            ui.stuckPrice.text = StuckPriceFor.ToString();
            bool revAd = Sdk.ReviveAdAllowed;
            ui.stuckAd.gameObject.SetActive(revAd);   // "Revive with ad" from the level iKame's segment config allows
            {   // one button left -> centre it between the two slots
                var buyRt=(RectTransform)ui.stuckBuy.transform; var adRt=(RectTransform)ui.stuckAd.transform;
                if (_stuckBuyHome == null) _stuckBuyHome = buyRt.anchoredPosition;
                buyRt.anchoredPosition = revAd ? _stuckBuyHome.Value
                    : new Vector2((_stuckBuyHome.Value.x + adRt.anchoredPosition.x) * .5f, _stuckBuyHome.Value.y);
            }
            if (ui.stuckReason != null)
                ui.stuckReason.text = _board.HasAnyMove(moveRule)
                    ? "These orders can't all be served now."
                    : "No food can move right now.";
            ShowStuckPage(true);
            AllWorried();
            audioManager.Play(art.fail, .8f);
            OpenPopup(ui.stuckPopup, ui.stuckPanel);
        }

        void ShowStuckPage(bool offer)
        {
            ui.stuckOffer.gameObject.SetActive(offer);
            ui.stuckGiveUp.gameObject.SetActive(!offer);
            ui.stuckTitle.text = offer ? "So Close!" : "Give Up?";
            FitPlaque(ui.stuckTitle);
            if (ui.stuckReason != null) ui.stuckReason.gameObject.SetActive(offer);
            var rt = offer ? ui.stuckOffer : ui.stuckGiveUp;
            rt.localScale = Vector3.one * .9f;
            ui.StartCoroutine(Tween.Scale(rt, Vector3.one, .2f, k => Ease.OutBack(k)));
        }

        /// <summary>What <see cref="Rescue"/> will do now (revive_type for the SDK revive event).</summary>
        string RescueType => !_extraUsed && _board.SkewerCount < ui.grills.Length ? "extra_tray" : "shuffle";

        /// <summary>The rescue: an extra tray while one is free, otherwise a shuffle (guaranteed solvable).</summary>
        void Rescue(int paid = 0)
        {
            _stuckShown = false;
            if (!_extraUsed && _board.SkewerCount < ui.grills.Length) { AddExtraSkewer(); CheckStuck(false); }
            // the shuffle answers later (worker thread). It used to count as failed right away, so the popup came back
            // 0.4 s after the player had paid, over a board that was fine again (found 2026-12-25)
            else DoShuffle(rescue: true, paid);
        }

        void StuckLater() => StartCoroutine(Tween.Delay(.4f, () => { if (!_won && !AnyPopupOpen()) ShowStuck(); }));

        void Shake(Transform t) => StartCoroutine(Tween.Shake((RectTransform)t, 14f, .3f));

        bool AddExtraSkewer()
        {
            if (_extraUsed) { Toast("Only one extra tray per level"); return false; }
            if (_board.SkewerCount >= ui.grills.Length) { Toast("No room for an extra tray here!"); return false; }   // max 6 trays on screen
            Deselect();
            _extraUsed = true;
            int g = _board.AddSkewer();
            _vis.Add(new VisTray { stack = new int[0], target = -1, face = -1, hid = new bool[0] });
            var v = ui.grills[g];
            v.gameObject.SetActive(true);
            v.ResetFx(); v.helper = true; v.cellFood = null; v.SetLit(false, art); v.Show(_board.Stack(g), art, cookOnComplete); v.SetFoils(_board.HiddenStack(g)); v.SetLock(-1, art); SetBadge(v, -1);
            ui.layout.activeGrills = _board.SkewerCount;
            ui.layout.Apply();
            v.rect.localScale = Vector3.zero;
            StartCoroutine(Tween.Scale(v.rect, Vector3.one, .4f, t => Ease.OutBack(t)));
            audioManager.Play(art.pop, .8f, .9f);
            CheckStuck(false);   // the extra space may open a way out
            return true;
        }

        void RedrawAll(bool pop)
        {
            for (int i = 0; i < _board.SkewerCount; i++)
            {
                var v = ui.grills[i];
                v.Show(_board.Stack(i), art, cookOnComplete); v.SetFoils(_board.HiddenStack(i)); v.SetLock(_board.Lock(i), art); v.SetIce(_board.Ice(i));
                if (!pop) continue;
                for (int s = 0; s < v.slots.Length; s++)
                {
                    v.slots[s].localScale = Vector3.one * .3f;
                    StartCoroutine(Tween.Scale(v.slots[s], Vector3.one, .3f + s * .03f, t => Ease.OutBack(t)));
                }
            }
            audioManager.Play(art.pick, PickVol * .75f, .9f);
        }

        // ------------------------------------------------------------------ hints & tips
        IEnumerator HintAnim(Move m, float duration = 3.6f)
        {
            var a = ui.grills[m.From]; var b = ui.grills[m.To];
            if (_handCo != null) StopCoroutine(_handCo);
            _handCo = StartCoroutine(HandLoop(m));
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = (Mathf.Sin(t * 6f) + 1f) * .5f;
                GrillView.SetAlpha(a.highlight, .2f + p * .5f);
                GrillView.SetAlpha(b.highlight, .2f + (1f - p) * .5f);
                for (int i = m.Index; i < _board.Count(m.From); i++)
                    a.slots[i].anchoredPosition = new Vector2(0f, GrillView.SlotY[i] - p * 22f);
                yield return null;
            }
            StopAllHandFx();
            ClearHintVisuals(m);
            _hintCo = null;
        }

        // ------------------------------------------------------------------ tutorial hand
        // The glove shows the move: it presses on the piece to grab, drags to the tray, releases, and repeats.
        Vector2 HandPoint(RectTransform target) => ui.handLayer.InverseTransformPoint(target.position);

        // Like the client's FishUp! tutorial: the soft 3D glove rests on the piece and presses it (two little bobs),
        // then, because our move is a drag, it carries a see-through copy of the piece to the tray and lets go.
        /// <summary>Tutorial glove size in canvas units (about one food piece wide plus the cuff, like the reference).</summary>
        public const float HandSize = 250f;   // about as big as the piece it taps, like the reference
        /// <summary>
        /// Glove facing: +1 = finger up-left (body to the lower right of the fingertip, like the reference), -1 = mirrored.
        /// Re-checked every frame from where the hand IS: it turns around (smoothly) only while its body would leave the
        /// right edge of the canvas, and turns back when there is room again, so it is never cut off on either side.
        /// </summary>
        float _handSx = 1f;
        void HandScale(float k)
        {
            float halfW2 = ui.handLayer.rect.width * .5f;
            float bodyRight = HandSize * (1f - ui.hand.pivot.x) - 6f;   // how far the glove reaches right of its fingertip
            float target = ui.hand.anchoredPosition.x + bodyRight > halfW2 - 6f ? -1f : 1f;
            _handSx = Mathf.MoveTowards(_handSx, target, Time.deltaTime * 14f);   // a quick turn, not a slow squash
            float sx = Mathf.Abs(_handSx) < .15f ? .15f * Mathf.Sign(target) : _handSx;   // never collapse to a line
            ui.hand.localScale = new Vector3(sx * k, k, 1f);
        }

        IEnumerator HandLoop(Move m)
        {
            var hand = ui.hand; var g = ui.handGroup; var ghost = ui.handGhost; var grt = ghost.rectTransform;
            hand.gameObject.SetActive(true);
            g.alpha = 0f;
            float halfW = ui.handLayer.rect.width * .5f;
            while (true)
            {
                var from = ui.grills[m.From]; var to = ui.grills[m.To];
                Vector2 p0 = HandPoint(from.slots[m.Index]);
                int land = Mathf.Min(_board.Count(m.To), GrillView.Capacity - 1);
                Vector2 p1 = HandPoint(to.slots[land]);
                var fa = art.foods[_board.Get(m.From, m.Index)];
                bool wrapped = _board.IsHidden(m.From, m.Index) && art.foilWrap != null;   // never give a "?" away
                ghost.sprite = wrapped ? art.foilWrap : cookOnComplete && fa.raw != null ? fa.raw : fa.grilled;
                float gs = from.slots[m.Index].lossyScale.x / ui.handLayer.lossyScale.x;
                float gw = GrillView.TrayW(fa);
                grt.sizeDelta = wrapped ? GrillView.FoilSize : new Vector2(gw, gw);
                // come in from the side the glove's body is on (it faces away from the nearest edge)
                float dir = p0.x + HandSize * (1f - ui.hand.pivot.x) > halfW - 12f ? -1f : 1f;
                _handSx = dir;
                var rest = p0 + new Vector2(dir * 80f, -80f);

                // come in onto the piece
                hand.anchoredPosition = rest; HandScale(1f);
                yield return Tween.Run(.3f, k => { g.alpha = k; hand.anchoredPosition = Vector2.Lerp(rest, p0, Ease.OutCubic(k)); });
                // press, press (like a tap)
                for (int i = 0; i < 2; i++)
                {
                    yield return Tween.Run(.14f, k => HandScale(Mathf.Lerp(1f, .86f, k)));
                    if (i == 1) StartCoroutine(HandRing(p0));
                    yield return Tween.Run(.14f, k => HandScale(Mathf.Lerp(.86f, i == 1 ? .9f : 1f, k)));
                }
                // pick up: the ghost lifts out of the slot
                grt.anchoredPosition = p0; grt.localScale = Vector3.one * gs;
                yield return Tween.Run(.15f, k => { GrillView.SetAlpha(ghost, k * .8f); grt.localScale = Vector3.one * gs * Mathf.Lerp(1f, 1.12f, k); });
                // drag to the tray
                yield return Tween.Run(.8f, k =>
                {
                    float e = Ease.InOutCubic(k);
                    var p = Vector2.Lerp(p0, p1, e) + new Vector2(0f, Mathf.Sin(e * Mathf.PI) * 70f);
                    hand.anchoredPosition = p; grt.anchoredPosition = p;
                    HandScale(.9f);   // keeps checking the edge while it moves (turns around near the right edge)
                });
                // let go
                StartCoroutine(HandRing(p1));
                yield return Tween.Run(.15f, k => { HandScale(Mathf.Lerp(.9f, 1f, k)); grt.localScale = Vector3.one * gs * Mathf.Lerp(1.12f, 1f, k); });
                yield return new WaitForSeconds(.3f);
                yield return Tween.Run(.25f, k => { g.alpha = 1f - k; GrillView.SetAlpha(ghost, (1f - k) * .8f); });
                yield return new WaitForSeconds(.35f);
            }
        }

        IEnumerator HandRing(Vector2 at)
        {
            var r = ui.handRing; var rt = r.rectTransform;
            rt.anchoredPosition = at;
            yield return Tween.Run(.4f, k =>
            {
                rt.localScale = Vector3.one * Mathf.Lerp(.3f, 1.3f, k);
                GrillView.SetAlpha(r, (1f - k) * .8f);
            });
            GrillView.SetAlpha(r, 0f);
        }

        Coroutine _handCo;

        /// <summary>Stops the hand loop (it runs as its own coroutine next to the hint) and hides the hand.</summary>
        void StopAllHandFx()
        {
            if (_handCo != null) { StopCoroutine(_handCo); _handCo = null; }
            HideHand();
        }

        void HideHand()
        {
            ui.hand.gameObject.SetActive(false);
            GrillView.SetAlpha(ui.handRing, 0f);
            GrillView.SetAlpha(ui.handGhost, 0f);
        }

        void StopHint()
        {
            if (_hintCo == null) return;
            StopCoroutine(_hintCo);
            _hintCo = null;
            StopAllHandFx();
            for (int g = 0; g < _board.SkewerCount; g++)
            {
                if (g == _selected) continue;
                var v = ui.grills[g];
                GrillView.SetAlpha(v.highlight, 0f);
                for (int i = 0; i < v.slots.Length; i++) v.slots[i].anchoredPosition = new Vector2(0f, GrillView.SlotY[i]);
            }
        }

        void ClearHintVisuals(Move m)
        {
            GrillView.SetAlpha(ui.grills[m.From].highlight, 0f);
            GrillView.SetAlpha(ui.grills[m.To].highlight, 0f);
            var a = ui.grills[m.From];
            for (int i = 0; i < a.slots.Length; i++) a.slots[i].anchoredPosition = new Vector2(0f, GrillView.SlotY[i]);
        }

        static readonly string[] Tips =
        {
            "Drag food to fill each tray!",
            "Drop food onto the same food!",
            "Fill each tray to match its order!",
            "Serve orders to bring in new ones!",
        };

        // tips (levels 1-3): shown once per level ever, in the message strip above the boosters, and gone after the
        // first move (or a few seconds) so they never sit on top of play
        /// <summary>The tier (demo) or "HARD" tag under the level pill: red on Hard levels, green otherwise (Sort Streak: Hard every 5th level).</summary>
        void ShowTierTag()
        {
            // user 2026-12-05: no "HARD" / "VERY HARD" label anywhere; a Hard level opens with the start card instead
            if (ui.tierTag != null) ui.tierTag.gameObject.SetActive(false);
        }

        /// <summary>Opening line for a demo tier / a Hard level (honest wording, no made-up player stats).</summary>
        string SpecialTip()
        {
            if (DemoOn && _level.tier == "Easy") return "Drag food to fill each customer's tray!";
            if (DemoOn && _level.tier == "Medium") return "Wrapped food shows what it is when it reaches the bottom!";
            if (!string.IsNullOrEmpty(_level.intro)) return _level.intro;   // a level that teaches something new
            return null;   // Hard levels: ShowHardCard (user 2026-12-05: never a "Very Hard, plan every move" warning)
        }

        void ShowTip()
        {
            if (_tipCo != null) StopCoroutine(_tipCo);
            ui.tip.alpha = 0f;
            string special = SpecialTip();
            _tipSticky = special == null && _levelNumber <= tutorialLevels && !DemoOn;
            if (special != null)
            {
                ui.tipText.text = special;
                FitMsg(ui.tip, ui.tipText);
                _tipCo = StartCoroutine(TipAnim());
                return;
            }
            if (_levelNumber > Tips.Length) return;
            string key = "tip_seen_" + _levelNumber;
            if (PlayerPrefs.GetInt(key, 0) == 1 && !useTestLevel) return;
            PlayerPrefs.SetInt(key, 1);
            ui.tipText.text = Tips[_levelNumber - 1];
            FitMsg(ui.tip, ui.tipText);
            _tipCo = StartCoroutine(TipAnim());
        }

        IEnumerator TipAnim()
        {
            while (Covered) yield return null;
            yield return new WaitForSeconds(.6f);
            var rt = (RectTransform)ui.tip.transform;
            rt.localScale = Vector3.one * .7f;
            StartCoroutine(Tween.Scale(rt, Vector3.one, .35f, t => Ease.OutBack(t)));
            yield return Tween.Fade(ui.tip, 1f, .3f);
            if (_tipSticky)
            {
                while (!_won) yield return null;   // tutorial levels: stays up the whole level (steps aside for serves)
                yield return Tween.Fade(ui.tip, 0f, .3f);
                _tipCo = null;
                yield break;
            }
            yield return new WaitForSeconds(4.5f);
            yield return Tween.Fade(ui.tip, 0f, .4f);
            _tipCo = null;
        }

        void HideTip()
        {
            if (_tipCo != null) { StopCoroutine(_tipCo); _tipCo = null; }
            if (ui.tip.alpha > 0f) StartCoroutine(Tween.Fade(ui.tip, 0f, .2f));
        }

        public void Toast(string msg) => Toast(msg, 1.3f);

        /// <summary>A message in the strip above the boosters, held for <paramref name="hold"/> seconds.</summary>
        public void Toast(string msg, float hold)
        {
            // one message at a time in the strip: a tutorial banner steps aside for the toast and comes back after it
            if (_tipSticky && _tipCo != null) StartCoroutine(TipAside());
            else HideTip();
            if (_toastCo != null) ui.StopCoroutine(_toastCo);
            ui.toastText.text = msg;
            FitMsg(ui.toast, ui.toastText);
            _toastCo = ui.StartCoroutine(ToastAnim(hold));
        }

        // message pill padding (user 2026-12-14: "spacing top / bottom / left / right and in between should be correct"):
        // the pill hugs its text with the same 24 px above / below and 44 px at the sides (rounded ends need more), one or
        // two lines, never wider than the strip; its bottom edge stays put so a 2-line pill grows UP, away from the boosters
        const float MsgPadX = 44f, MsgPadY = 24f, MsgMaxW = 860f, MsgMinW = 320f;
        /// <summary>No booster row (Remote Config): messages sit lower, in its empty place, clear of the trays.</summary>
        const float MsgDrop = 130f;
        readonly Dictionary<RectTransform, Vector2> _msgHome = new Dictionary<RectTransform, Vector2>();

        void FitMsg(CanvasGroup pill, TMP_Text text)
        {
            var root = (RectTransform)pill.transform;
            if (!_msgHome.TryGetValue(root, out var home)) _msgHome[root] = home = new Vector2(root.anchoredPosition.y, root.sizeDelta.y);
            text.enableAutoSizing = false;
            text.lineSpacing = -6f;   // the rounded font's tall line box left a wide gap between two lines
            var pref = text.GetPreferredValues(text.text, MsgMaxW - MsgPadX * 2f, 0f);
            float tw = Mathf.Min(pref.x, MsgMaxW - MsgPadX * 2f), th = pref.y;
            var size = new Vector2(Mathf.Max(MsgMinW, tw + MsgPadX * 2f), th + MsgPadY * 2f);
            root.sizeDelta = size;
            root.anchoredPosition = new Vector2(root.anchoredPosition.x, home.x - (_boosters ? 0f : MsgDrop) + (size.y - home.y) / 2f);
            foreach (RectTransform c in root)
                if (c != text.rectTransform) c.sizeDelta = size;           // Bg + Shadow
            text.rectTransform.sizeDelta = new Vector2(size.x - MsgPadX * 2f, th);
            text.rectTransform.anchoredPosition = Vector2.zero;
        }

        IEnumerator TipAside()
        {
            ui.tip.alpha = 0f;
            yield return new WaitForSeconds(1.75f);
            while (_toastCo != null) yield return null;
            if (!_won && _tipCo != null) yield return Tween.Fade(ui.tip, 1f, .25f);
        }

        IEnumerator ToastAnim(float hold)
        {
            var rt = (RectTransform)ui.toast.transform;
            rt.localScale = Vector3.one * .8f;
            ui.StartCoroutine(Tween.Scale(rt, Vector3.one, .25f, t => Ease.OutBack(t)));
            yield return Tween.Fade(ui.toast, 1f, .15f);
            yield return new WaitForSeconds(hold);
            yield return Tween.Fade(ui.toast, 0f, .25f);
            _toastCo = null;
        }

        // ------------------------------------------------------------------ popups
        bool AnyPopupOpen() => (ui.updatePopup != null && IsOpen(ui.updatePopup)) || IsOpen(ui.winPopup) || IsOpen(ui.pausePopup) || IsOpen(ui.stuckPopup) || IsOpen(ui.messagePopup) || MetaPopupOpen() || (ui.unlockPopup != null && IsOpen(ui.unlockPopup));
        static bool IsOpen(CanvasGroup p) => p.gameObject.activeSelf && p.blocksRaycasts;

        /// <summary>Every S08 popup window is drawn at 0.9 (user 2026-12-13, tried in the Inspector: "we can have this size").
        /// GrillSortSetup.Popup authors the same scale.</summary>
        public const float PopupScale = .9f;

        void OpenPopup(CanvasGroup p, RectTransform panel)
        {
            p.gameObject.SetActive(true);
            p.alpha = 0f; p.blocksRaycasts = true; p.interactable = true;
            ui.StartCoroutine(Tween.Fade(p, 1f, .2f));
            panel.localScale = Vector3.one * (.6f * PopupScale);
            ui.StartCoroutine(Tween.Scale(panel, Vector3.one * PopupScale, .35f, t => Ease.OutBack(t)));
        }

        void ClosePopup(CanvasGroup p)
        {
            if (!p.gameObject.activeSelf) return;
            p.blocksRaycasts = false; p.interactable = false;
            ui.StartCoroutine(CloseAnim(p));
        }

        IEnumerator CloseAnim(CanvasGroup p)
        {
            yield return Tween.Fade(p, 0f, .15f);
            p.gameObject.SetActive(false);
        }

        static void HidePopupNow(CanvasGroup p) { p.alpha = 0f; p.blocksRaycasts = false; p.interactable = false; p.gameObject.SetActive(false); }

        /// <summary>
        /// A popup title set at runtime: the plaque behind it (sibling "Header") gets the same rule as in the builder:
        /// 62.3% of the window, wider for long titles (title width at full size + 130), at most 88% of the window; past
        /// that the title's auto-size shrinks it (min 80).
        /// </summary>
        const float PlaqueW = 598f;

        /// <summary>Every popup keeps the Settings plaque (598 wide); a runtime title shrinks to fit it (TMP autosize).</summary>
        static void FitPlaque(TMPro.TMP_Text title)
        {
            var hdr = title.transform.parent.Find("Header") as RectTransform;
            if (hdr == null) return;
            hdr.sizeDelta = new Vector2(PlaqueW, hdr.sizeDelta.y);
            title.rectTransform.sizeDelta = new Vector2(PlaqueW - 37f, title.rectTransform.sizeDelta.y);
        }

        void ShowMessage(string title, string body)
        {
            ui.messageTitle.text = title;
            FitPlaque(ui.messageTitle);
            ui.messageBody.text = body;
            OpenPopup(ui.messagePopup, ui.messagePanel);   // the body sits in the Settings well (GrillSortSetup.BuildMessagePopup)
        }

        float _lastSliderTick;

        bool _contBuilt; Vector2 _contSize, _contPos;

        // sound / music / vibration: the Settings tiles
        void ToggleSound(string screen)
        {
            float v = SaveData.SfxVol > 0f ? 0f : .4f; audioManager.SetSfxSlider(v); SaveData.SfxVol = v; Click(); RefreshPauseTexts();
            Sdk.UiClick("button_sound", screen);
        }
        void ToggleMusic(string screen)
        {
            float v = SaveData.MusicVol > 0f ? 0f : .4f; audioManager.SetMusicSlider(v); SaveData.MusicVol = v; Click(); RefreshPauseTexts();
            Sdk.UiClick("button_music", screen);
        }
        void ToggleVibration(string screen)
        {
            SaveData.Haptic = !SaveData.Haptic; Haptics.Enabled = SaveData.Haptic; Haptics.Medium(); Click(); RefreshPauseTexts();
            Sdk.UiClick("button_vibration", screen);
        }

        void RefreshPauseTexts()
        {
            // S08 tiles: each tile keeps its own sprite and an "Off" child (greyed tile + slash) covers it when off
            void Tile(Image img, GameObject slash, bool on) { if (ui.toggleOnSprite != null) img.sprite = on ? ui.toggleOnSprite : ui.toggleOffSprite; slash.SetActive(!on); }
            Tile(ui.pauseSoundImage, ui.pauseSoundOff, SaveData.SfxVol > 0f);
            Tile(ui.pauseMusicImage, ui.pauseMusicOff, SaveData.MusicVol > 0f);
            Tile(ui.pauseHapticsImage, ui.pauseHapticsOff, SaveData.Haptic);
            // Restart only makes sense in a level. On Home it's hidden and Continue takes the whole row, the same width as
            // Restore Purchases (a lone half-width button on the right looked odd, user 2026-11-23).
            bool restart = !_homeUp;
            ui.pauseRestart.gameObject.SetActive(restart);
            // the row geometry comes from Restart (built at x = -(w + gap) / 2), so Continue can take the whole row
            var rs = (RectTransform)ui.pauseRestart.transform;
            var cont = (RectTransform)ui.pauseResume.transform;
            if (!_contBuilt) { _contBuilt = true; _contSize = cont.sizeDelta; _contPos = cont.anchoredPosition; }   // as the builder placed it
            float half = rs.sizeDelta.x, gap = -2f * rs.anchoredPosition.x - half, full = half * 2f + gap;
            cont.sizeDelta = restart ? _contSize : new Vector2(full, _contSize.y);
            cont.anchoredPosition = restart ? _contPos : new Vector2(0f, _contPos.y);
        }

        AudioClip CurrentTrack()
        {
            if (art.musicTracks == null || art.musicTracks.Length == 0) return art.music;
            var c = art.musicTracks[0];   // one track now (the per-track pick was only for choosing)
            return c != null ? c : art.music;
        }

        void Click() => audioManager.Play(art.click, .6f);

        // ------------------------------------------------------------------ debug / verification
        /// <summary>Plays the current level to the end with solver moves (used by the CLI verification).</summary>
        [ContextMenu("Auto Play Level")]
        public void StartAutoPlay() { StartAutoPlayLevels(1); }

        // runs on the UI component so LoadLevel's StopAllCoroutines doesn't end it
        public void StartAutoPlayLevels(int count) { ui.StartCoroutine(AutoPlay(count)); }

        public int AutoPlayedLevels { get; private set; }
        public string AutoPlayLog { get; private set; } = "";

        IEnumerator AutoPlay(int levels)
        {
            _autoPlay = true;
            if (_homeUp) HideHomeNow();
            for (int n = 0; n < levels; n++)
            {
                int lvl = _levelNumber;
                while (Settling) yield return null;
                int steps = 0;
                while (!_won && steps < 400)
                {
                    while (Settling || AnyPopupOpen()) { if (_won) break; yield return null; }
                    if (_won) break;
                    var mv = SmartNext(_board, moveRule, out _);
                    if (!mv.HasValue) { AutoPlayLog += $"L{lvl}: no move found\n"; _autoPlay = false; yield break; }
                    var m = mv.Value;
                    OnGrillTap(m.From, m.Index);
                    yield return new WaitForSeconds(.12f);
                    OnGrillTap(m.To, 0);
                    steps++;
                    yield return new WaitForSeconds(.1f);
                }
                AutoPlayLog += $"L{lvl}: solved in {_moves} moves (par {_level.par})\n";
                AutoPlayedLevels++;
                while (_levelNumber == lvl) yield return null;
                yield return new WaitForSeconds(1.2f);
            }
            _autoPlay = false;
        }
    }
}
