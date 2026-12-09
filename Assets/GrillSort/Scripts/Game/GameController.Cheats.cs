using UnityEngine;

namespace GrillSort
{
    /// <summary>
    /// PC creative build (iKame, Workspace > "PC Build" tab, 2026-12-09): a Windows .exe for recording ads, not for release.
    /// F12 opens a cheat menu: music / SFX on/off, hide all UI, ads off, level select, game mode, unlock all, +1,000,000
    /// coins, +boosters, swap the customers live, custom background (hex colour, e.g. #00FF00 green screen,
    /// or a local .png/.jpg). The window is portrait, Alt+Enter toggles fullscreen, the mouse stays inside the window.
    ///
    /// Everything here compiles ONLY for desktop players and the Editor (UNITY_STANDALONE || UNITY_EDITOR): Android and
    /// iOS builds get the empty stubs at the bottom, and the panel stays an inactive object in their scene.
    /// The panel and the custom background are authored by GrillSortSetup.BuildCheatPanel, like every other popup.
    /// </summary>
    public sealed partial class GameController
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        enum BgMode { Game, Colour, Image }

        bool _cheatOpen, _uiHidden, _adsOff;
        int _faceOverride = -1;
        BgMode _bgMode = BgMode.Game;
        Color _bgColour = new Color32(0, 255, 0, 255);
        Texture2D _bgTex;
        Color _camColour;
        IAdsService _realAds;

        /// <summary>The ads service used while ads are off: every reward is granted at once, nothing is shown.</summary>
        sealed class NoAds : IAdsService
        {
            public void Init() { }
            public void ShowRewarded(string placement, System.Action<bool> done) => done?.Invoke(true);
            public void ShowInterstitial(string placement, System.Action done) => done?.Invoke();
        }

        static bool DesktopPlayer => !Application.isEditor;

        void InitCheats()
        {
            if (ui.cheatPanel == null) return;
            HidePopupNow(ui.cheatPanel);
            var cam = Camera.main;
            _camColour = cam != null ? cam.backgroundColor : Color.black;
            _realAds = Services.Ads;

            ui.cheatClose.onClick.AddListener(() => ShowCheats(false));
            ui.cheatMusic.onClick.AddListener(() => { float v = SaveData.MusicVol > 0f ? 0f : .4f; audioManager.SetMusicSlider(v); SaveData.MusicVol = v; RefreshCheats(); });
            ui.cheatSfx.onClick.AddListener(() => { float v = SaveData.SfxVol > 0f ? 0f : .4f; audioManager.SetSfxSlider(v); SaveData.SfxVol = v; RefreshCheats(); });
            ui.cheatHideUi.onClick.AddListener(() => { _uiHidden = !_uiHidden; ApplyUiVisibility(); RefreshCheats(); });
            ui.cheatAds.onClick.AddListener(() => { SetAdsOff(!_adsOff); RefreshCheats(); });
            ui.cheatLevelGo.onClick.AddListener(() =>
            {
                if (int.TryParse(ui.cheatLevelInput.text.Trim(), out int n) && n >= 1) CheatLoad(n);
                else Status("Type a level number (1 or more)");
            });
            ui.cheatLevelPrev.onClick.AddListener(() => CheatLoad(Mathf.Max(1, _levelNumber - 1)));
            ui.cheatLevelNext.onClick.AddListener(() => CheatLoad(_levelNumber + 1));
            ui.cheatMode.onClick.AddListener(() =>
            {
                if (demoBank == null || demoBank.levels.Count == 0) { Status("No 5-Tier Demo levels in this build"); return; }
                tierDemo = !tierDemo;
                CheatLoad(1);
            });
            ui.cheatUnlock.onClick.AddListener(() =>
            {
                IgnoreBoosterLocks = true;
                for (int i = 0; i < ui.boosters.Length; i++) SaveData.SetBoosterSeen(i);
                RefreshBoosters();
                Status("Unlocked: every booster on every level (any level / customer below)");
            });
            ui.cheatCoins.onClick.AddListener(() =>
            {
                SaveData.Coins += 1000000; _shownCoins = SaveData.Coins; ui.coinText.text = _shownCoins.ToString("N0");
                Status("+1,000,000 coins");
            });
            ui.cheatBoosters.onClick.AddListener(() =>
            {
                for (int i = 0; i < ui.boosters.Length; i++) SaveData.SetBooster(i, SaveData.Booster(i) + 10);
                RefreshBoosters();
                Status("+10 of every booster");
            });
            ui.cheatFacePrev.onClick.AddListener(() => StepFace(-1));
            ui.cheatFaceNext.onClick.AddListener(() => StepFace(1));
            ui.cheatBgGame.onClick.AddListener(() => { _bgMode = BgMode.Game; ApplyBackground(); RefreshCheats(); });
            ui.cheatBgColour.onClick.AddListener(() => { if (ReadHex()) { _bgMode = BgMode.Colour; ApplyBackground(); } RefreshCheats(); });
            ui.cheatHexApply.onClick.AddListener(() => { if (ReadHex()) { _bgMode = BgMode.Colour; ApplyBackground(); } RefreshCheats(); });
            ui.cheatBgImage.onClick.AddListener(() => { if (_bgTex != null || LoadBgFile()) { _bgMode = BgMode.Image; ApplyBackground(); } RefreshCheats(); });
            ui.cheatPathLoad.onClick.AddListener(() => { if (LoadBgFile()) { _bgMode = BgMode.Image; ApplyBackground(); } RefreshCheats(); });
            ui.cheatAutoPlay.onClick.AddListener(() => { ShowCheats(false); StartAutoPlayLevels(1); });
            ui.cheatRestart.onClick.AddListener(() => CheatLoad(_levelNumber));

            ui.cheatHexInput.text = "#00FF00";
            if (DesktopPlayer)
            {
                SetAdsOff(true);   // the creative .exe records without ads by default (toggle in the menu)
                FitWindow(false);
            }
        }

        void SetAdsOff(bool off)
        {
            _adsOff = off;
            Services.Ads = off ? new NoAds() : _realAds;
            ApplyUiVisibility();
        }

        /// <summary>Every frame: F12 (or ` in the Editor, where F12 is the screenshot hotkey) and Alt+Enter.</summary>
        void UpdateCheats()
        {
            if (ui.cheatPanel == null) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                bool typing = _cheatOpen && (ui.cheatLevelInput.isFocused || ui.cheatHexInput.isFocused || ui.cheatPathInput.isFocused);
                if (kb.f12Key.wasPressedThisFrame || (Application.isEditor && !typing && kb.backquoteKey.wasPressedThisFrame)) ShowCheats(!_cheatOpen);
                bool alt = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
                if (DesktopPlayer && alt && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                    FitWindow(Screen.fullScreenMode == FullScreenMode.Windowed);
            }
            // the mouse can't leave the game window while it has focus
            if (DesktopPlayer)
            {
                var want = Application.isFocused ? CursorLockMode.Confined : CursorLockMode.None;
                if (Cursor.lockState != want) Cursor.lockState = want;
            }
        }

        /// <summary>Portrait 9:16 window (90% of the screen height), or fullscreen at the screen height (black bars at the sides).</summary>
        void FitWindow(bool fullscreen)
        {
            int sh = Display.main.systemHeight;
            int h = fullscreen ? sh : Mathf.Min(1920, Mathf.RoundToInt(sh * .9f));
            int w = Mathf.RoundToInt(h * 9f / 16f);
            Screen.SetResolution(w, h, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        void ShowCheats(bool on)
        {
            _cheatOpen = on;
            if (on)
            {
                ui.cheatPanel.gameObject.SetActive(true);
                ui.cheatPanel.alpha = 1f; ui.cheatPanel.blocksRaycasts = true; ui.cheatPanel.interactable = true;
                ui.cheatLevelInput.text = _levelNumber.ToString();
                Status("");
                RefreshCheats();
            }
            else HidePopupNow(ui.cheatPanel);
        }

        void CheatLoad(int n)
        {
            if (_autoPlay) { Status("Wait for the auto-play to finish"); return; }
            if (!useTestLevel) SaveData.Level = n;
            LoadLevel(n);
            ui.cheatLevelInput.text = n.ToString();
            RefreshCheats();
            Status($"Level {n}" + (DemoOn ? " (5-Tier Demo)" : ""));
        }

        /// <summary>Called at the end of every LoadLevel: the menu's choices stay on across levels.</summary>
        void CheatsAfterLoad()
        {
            if (ui.cheatPanel == null) return;
            ApplyUiVisibility();
            ApplyBackground();
            if (_cheatOpen) RefreshCheats();
        }

        void ApplyUiVisibility()
        {
            if (ui.layout != null && ui.layout.safeArea != null) ui.layout.safeArea.gameObject.SetActive(!_uiHidden);   // HUD, boosters, tips, toasts
            if (ui.banner != null) ui.banner.gameObject.SetActive(!_uiHidden && !_adsOff);
            if (ui.handLayer != null) ui.handLayer.gameObject.SetActive(!_uiHidden);
        }

        // ---- live swaps
        void StepFace(int d)
        {
            int n = art.customers.Length;
            _faceOverride = ((_faceOverride + 1 + d) % (n + 1) + (n + 1)) % (n + 1) - 1;   // -1 (mixed), 0 .. n-1
            // re-face every tray's customer, then the people on screen and the queue
            for (int s = 0; s < _vis.Count; s++)
            {
                if (_vis[s].face < 0) continue;
                var t = _vis[s]; t.face = NextFace(); _vis[s] = t;
            }
            foreach (var c in ui.customers)
            {
                if (!c.gameObject.activeSelf || c.tray < 0 || c.tray >= _vis.Count) continue;
                c.face = Mathf.Max(0, _vis[c.tray].face) % n;
                SetMood(c, MoodOf(c).mood);
            }
            for (int i = 0; i < _skewers && i < ui.grills.Length && i < _vis.Count; i++) SetBadge(ui.grills[i], _vis[i].face);
            RefreshQueue();
            RefreshCheats();
        }

        // ---- background
        bool ReadHex()
        {
            string s = ui.cheatHexInput.text.Trim();
            if (!s.StartsWith("#")) s = "#" + s;
            if (ColorUtility.TryParseHtmlString(s, out var c)) { c.a = 1f; _bgColour = c; return true; }
            Status("Not a colour: type a hex like #00FF00");
            return false;
        }

        bool LoadBgFile()
        {
            string p = ui.cheatPathInput.text.Trim().Trim('"');
            if (string.IsNullOrEmpty(p) || !System.IO.File.Exists(p)) { Status("File not found: paste the full path of a .png / .jpg"); return false; }
            try
            {
                var bytes = System.IO.File.ReadAllBytes(p);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes)) { Destroy(tex); Status("Could not read that image (use .png or .jpg)"); return false; }
                if (_bgTex != null) Destroy(_bgTex);
                _bgTex = tex;
                Status($"Loaded {System.IO.Path.GetFileName(p)} ({tex.width}x{tex.height})");
                return true;
            }
            catch (System.Exception e) { Status("Could not load: " + e.Message); return false; }
        }

        void ApplyBackground()
        {
            if (ui.customBg == null) return;
            bool custom = _bgMode != BgMode.Game;
            ui.background.gameObject.SetActive(!custom);
            ui.customBg.gameObject.SetActive(custom);
            var cam = Camera.main;
            if (!custom) { if (cam != null) cam.backgroundColor = _camColour; return; }
            if (_bgMode == BgMode.Colour)
            {
                ui.customBg.texture = null;
                ui.customBg.color = _bgColour;
                ui.customBg.uvRect = new Rect(0, 0, 1, 1);
                if (cam != null) cam.backgroundColor = _bgColour;   // the bars outside the 9:16 view too
            }
            else
            {
                ui.customBg.texture = _bgTex;
                ui.customBg.color = Color.white;
                // cover-fit the picture to the screen
                float sa = Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f;
                float ia = _bgTex != null && _bgTex.height > 0 ? (float)_bgTex.width / _bgTex.height : sa;
                ui.customBg.uvRect = ia > sa ? new Rect((1f - sa / ia) / 2f, 0f, sa / ia, 1f) : new Rect(0f, (1f - ia / sa) / 2f, 1f, ia / sa);
                if (cam != null) cam.backgroundColor = Color.black;
            }
        }

        // ---- labels
        void Status(string s) { if (ui.cheatStatus != null) ui.cheatStatus.text = s; }

        static string OnOff(bool on) => on ? "ON" : "OFF";

        void RefreshCheats()
        {
            if (ui.cheatPanel == null) return;
            ui.cheatMusicText.text = "Music: " + OnOff(SaveData.MusicVol > 0f);
            ui.cheatSfxText.text = "SFX: " + OnOff(SaveData.SfxVol > 0f);
            ui.cheatHideUiText.text = "Hide UI: " + OnOff(_uiHidden);
            ui.cheatAdsText.text = "Ads: " + OnOff(!_adsOff);
            ui.cheatModeText.text = DemoOn ? "Mode: 5-Tier Demo (5 levels)" : "Mode: Normal (all levels)";
            ui.cheatFaceText.text = _faceOverride < 0 ? "Mixed (normal)" : $"Everyone: #{_faceOverride + 1} {Pretty(art.customers[_faceOverride].name)}";
            var on = new Color32(255, 176, 40, 255); var off = new Color32(70, 84, 120, 255);
            ui.cheatBgGameImg.color = _bgMode == BgMode.Game ? on : off;
            ui.cheatBgColourImg.color = _bgMode == BgMode.Colour ? on : off;
            ui.cheatBgImageImg.color = _bgMode == BgMode.Image ? on : off;
        }

        static string Pretty(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return "";
            var s = spriteName.Replace('_', ' ');
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        int FaceOverride => _faceOverride;
#else
        // phones: no cheat menu, nothing runs
        void InitCheats() { }
        void UpdateCheats() { }
        void CheatsAfterLoad() { }
        int FaceOverride => -1;
#endif
    }
}
