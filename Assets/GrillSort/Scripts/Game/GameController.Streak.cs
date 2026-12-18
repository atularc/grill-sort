using System.Collections;
using UnityEngine;

namespace GrillSort
{
    /// <summary>
    /// Session hooks (2026-12-16): the WIN STREAK (levels won in a row: a flame on the HUD, a growing coin bonus on the win
    /// screen, a warning before Restart ends it, the streak shown on the stuck popup so a rescue protects it), the SIZZLE
    /// COMBO (quick serves chain: a draining meter, bonus coins, hotter grills at "Sizzle Rush") and DDA (a player who
    /// keeps failing a level gets its easier board, then a free extra tray; a long streak gets the harder board on Normal
    /// levels). DDA is silent: no label, no message, Hard levels are always the real board on the first try.
    /// Everything is authored by GrillSortSetup; this only toggles, re-skins and tweens it.
    /// </summary>
    public sealed partial class GameController
    {
        // ------------------------------------------------------------------ settings
        [Header("Win streak / combo / DDA (2026-12-16)")]
        [Tooltip("The streak starts counting from this level (levels 1-2 are the tutorial).")]
        public int streakFromLevel = 3;
        [Tooltip("Win screen bonus per streak step, in percent of the level reward, and its cap.")]
        public int streakBonusStep = 10, streakBonusMax = 50;
        [Tooltip("Bonus coins per chained serve (x combo step) and the most a level can pay.")]
        public int comboCoinStep = 2, comboCoinMax = 40;
        [Tooltip("Combo step (0 = the first quick serve) from which the grills run hot (Sizzle Rush).")]
        public int rushFromCombo = 3;
        [Tooltip("Dynamic difficulty. Remote Config dda_on = 0 turns it off on phones.")]
        public bool ddaOn = true;
        [Tooltip("Failed tries on a level before its easier board is used (Remote Config dda_fails_easier).")]
        public int ddaFailsEasier = 2;
        [Tooltip("Failed tries before a free extra tray is given at the start (Remote Config dda_fails_assist).")]
        public int ddaFailsAssist = 3;
        [Tooltip("Win streak from which Normal levels use their harder board (Remote Config dda_streak_harder).")]
        public int ddaStreakHarder = 5;

        /// <summary>DDA board of this attempt: -1 easier, 0 main, +1 harder; and whether the free tray is given.</summary>
        int _ddaDir; bool _ddaAssist;
        int _comboCoins, _comboBest; float _rushHeat; Vector2? _comboHome;
        int _streakBefore, _bestBefore;   // the streak when this level's win screen opened (the chip counts up from it)

        bool StreakLevel(int n) => n >= streakFromLevel && !useTestLevel && !DemoOn;
        /// <summary>A Restart / Give up would end a streak worth warning about.</summary>
        bool StreakAtStake => StreakLevel(_levelNumber) && SaveData.Streak >= 2 && !_won && !_autoPlay;
        int StreakPct(int s) => Mathf.Min(streakBonusMax, s * streakBonusStep);

        void InitStreak()
        {
            if (ui.streakPopup == null) return;
            HidePopupNow(ui.streakPopup);
            ui.streakKeep.onClick.AddListener(() => { Click(); Sdk.UiClick("button_keep_streak", "streak_popup"); ClosePopup(ui.streakPopup); });
            ui.streakRestart.onClick.AddListener(() =>
            {
                Click(); Sdk.UiClick("button_restart", "streak_popup");
                ClosePopup(ui.streakPopup); LeaveLevel(true, null);
            });
        }

        /// <summary>Settings > Restart: warns first when a streak would end.</summary>
        void RestartPressed()
        {
            ClosePopup(ui.pausePopup);
            Sdk.UiClick("button_restart", "settings_popup");
            if (StreakAtStake && ui.streakPopup != null)
            {
                ui.streakBody.text = $"You'll lose your {SaveData.Streak}-win streak!";
                OpenPopup(ui.streakPopup, ui.streakPanel);
                return;
            }
            LeaveLevel(true, null);
        }

        // ------------------------------------------------------------------ fail / win bookkeeping
        /// <summary>Restart / Retry: one failed try on this level (only if a move was made) and the streak ends.</summary>
        void StreakOnLeave(string reason)
        {
            if (_autoPlay || useTestLevel || _won) return;
            if (_moves > 0)
            {
                if (SaveData.FailLevel == _levelNumber) SaveData.FailCount++;
                else { SaveData.FailLevel = _levelNumber; SaveData.FailCount = 1; }
            }
            int s = SaveData.Streak;
            if (s > 0)
            {
                SaveData.Streak = 0;
                SaveData.StreakLost = s;
                Sdk.Event("win_streak", ("action", "break"), ("length", s), ("level", _levelNumber), ("reason", reason ?? "restart"));
            }
        }

        /// <summary>The level is beaten: streak +1, fails cleared; returns the reward with the streak and combo bonus.</summary>
        int StreakOnWin(int baseReward, bool fresh)
        {
            _streakBefore = SaveData.Streak; _bestBefore = SaveData.BestStreak;
            if (_autoPlay || !StreakLevel(_levelNumber)) return baseReward;
            if (SaveData.FailLevel == _levelNumber) SaveData.FailCount = 0;
            if (fresh)
            {
                int s = SaveData.Streak + 1;
                SaveData.Streak = s;
                SaveData.StreakLost = 0;
                if (s > SaveData.BestStreak) SaveData.BestStreak = s;
            }
            int streak = SaveData.Streak;
            int reward = baseReward + Mathf.RoundToInt(baseReward * StreakPct(streak) / 100f) + _comboCoins;
            Sdk.Event("win_streak", ("action", "win"), ("length", streak), ("best", SaveData.BestStreak), ("level", _levelNumber),
                ("combo_best", _comboBest + 1), ("combo_coins", _comboCoins), ("dda", _ddaDir));
            return reward;
        }

        // ------------------------------------------------------------------ DDA
        /// <summary>Called by LoadLevel with the bank's board: the board this attempt plays.</summary>
        LevelData DdaPick(LevelData main)
        {
            _ddaDir = 0; _ddaAssist = false;
            if (main == null || useTestLevel || DemoOn || _levelNumber < streakFromLevel) return main;
            if (!ddaOn || Sdk.RemoteInt("dda_on", 1) == 0) return main;
            int fails = SaveData.FailsOn(_levelNumber);
            int easierAt = Mathf.Max(1, Sdk.RemoteInt("dda_fails_easier", ddaFailsEasier));
            int assistAt = Mathf.Max(1, Sdk.RemoteInt("dda_fails_assist", ddaFailsAssist));
            int harderAt = Mathf.Max(2, Sdk.RemoteInt("dda_streak_harder", ddaStreakHarder));
            LevelData pick = main;
            if (fails >= easierAt)
            {
                var v = bank.Variant(_levelNumber, -1, moveRule);
                if (v != null) { pick = v; _ddaDir = -1; }
            }
            else if (fails == 0 && SaveData.Streak >= harderAt && !main.hard && main.tier == "Normal")
            {
                // a reward for a good run, not a wall: at most 25 points of bot win rate harder than the main board
                // (a few baked "harder" boards came out far harder, e.g. L8 81% -> 21%; those are never used)
                var v = bank.Variant(_levelNumber, +1, moveRule);
                if (v != null && (main.botWin < 0f || v.botWin >= main.botWin - .25f)) { pick = v; _ddaDir = 1; }
            }
            _ddaAssist = fails >= assistAt;
            Sdk.Event("dda_level", ("level", _levelNumber), ("variant", _ddaDir < 0 ? "easier" : _ddaDir > 0 ? "harder" : "normal"),
                ("fails", fails), ("streak", SaveData.Streak), ("assist", _ddaAssist));
            if (verboseLog) Debug.Log($"[DDA] L{_levelNumber}: fails {fails}, streak {SaveData.Streak} -> {(_ddaDir < 0 ? "easier" : _ddaDir > 0 ? "harder" : "main")} board{(_ddaAssist ? " + free tray" : "")}");
            return pick;
        }

        /// <summary>After several failed tries: a free extra tray once the level is on screen (said kindly, never "too hard").</summary>
        IEnumerator DdaAssist()
        {
            if (!_ddaAssist) yield break;
            yield return new WaitForSeconds(.6f);
            while (Covered || AnyPopupOpen() || _busy || (ui.hardCard != null && ui.hardCard.alpha > 0f)) yield return null;
            yield return new WaitForSeconds(.8f);
            if (_won || _moves > 0) yield break;
            if (!_extraUsed && _board.SkewerCount < ui.grills.Length)
            {
                if (AddExtraSkewer()) Toast("Here's a free extra tray!", 2f);
                yield break;
            }
            // the row is full (max 6 trays): a free Hint instead (Undo while Hint is still locked), once per level
            if (PlayerPrefs.GetInt("gs.ddaGift", 0) == _levelNumber) yield break;
            PlayerPrefs.SetInt("gs.ddaGift", _levelNumber); PlayerPrefs.Save();
            int b = BoosterLocked(1) ? 0 : 1;
            SaveData.SetBooster(b, SaveData.Booster(b) + 1);
            Sdk.BoosterIn(BoosterPlacement[b], 1, "dda_gift");
            RefreshBoosters();
            Toast(b == 1 ? "Here's a free hint!" : "Here's a free undo!", 2f);
            for (int i = 0; i < 2; i++) { yield return Tween.Bounce(ui.boosters[b].transform, .2f, .3f); yield return new WaitForSeconds(.12f); }
        }

        // ------------------------------------------------------------------ level start
        /// <summary>End of LoadLevel: HUD streak pill, the kind word after a lost streak, combo reset, DDA assist.</summary>
        void StreakOnLoad()
        {
            _comboCoins = 0; _comboBest = 0; _rushHeat = 0f;
            if (ui.comboMeter != null) ui.comboMeter.gameObject.SetActive(false);
            if (ui.winBonusRow != null) ui.winBonusRow.gameObject.SetActive(false);
            if (ui.streakPill != null)
            {
                int s = SaveData.Streak, lost = SaveData.StreakLost;
                bool show = StreakLevel(_levelNumber) && (s > 0 || lost > 0);
                ui.streakPill.gameObject.SetActive(show);
                ui.streakPill.localScale = Vector3.one;
                ui.streakFlame.sprite = ui.flameOn;
                ui.streakFlame.rectTransform.localScale = Vector3.one;
                ui.streakText.text = (s > 0 ? s : lost).ToString();
                if (show && s == 0 && lost > 0) StartCoroutine(StreakFizzle(lost));
            }
            StartCoroutine(DdaAssist());
        }

        /// <summary>A streak ended: the flame goes out gently, a kind word, the pill leaves.</summary>
        IEnumerator StreakFizzle(int lost)
        {
            SaveData.StreakLost = 0;   // said once
            while (Covered || AnyPopupOpen()) yield return null;
            yield return new WaitForSeconds(.5f);
            var f = ui.streakFlame.rectTransform;
            yield return Tween.Run(.35f, k => f.localScale = new Vector3(1f - k * .25f, 1f - k * .45f, 1f));
            ui.streakFlame.sprite = ui.flameOut;
            audioManager.Play(art.whoosh != null ? art.whoosh : art.pop, .45f, .7f);
            yield return Tween.Run(.25f, k => f.localScale = new Vector3(.75f + k * .25f, .55f + k * .45f, 1f));
            if (lost >= 3) Toast($"Great run of {lost}! Let's start a new one.", 2.2f);
            yield return new WaitForSeconds(1.4f);
            yield return Tween.Scale(ui.streakPill, Vector3.zero, .25f, k => k * k);
            ui.streakPill.gameObject.SetActive(false);
            ui.streakPill.localScale = Vector3.one;
            ui.streakFlame.sprite = ui.flameOn;
        }

        // ------------------------------------------------------------------ combo (called by Praise after each serve)
        void OnComboServe(bool quick)
        {
            if (!quick || _combo < 1) return;
            _comboBest = Mathf.Max(_comboBest, _combo);
            if (!_autoPlay) _comboCoins = Mathf.Min(comboCoinMax, _comboCoins + comboCoinStep * _combo);
            if (ui.comboMeter == null) return;
            bool rush = _combo >= rushFromCombo;
            ui.comboText.text = rush ? "Sizzle Rush!" : $"Combo x{_combo + 1}";
            if (!ui.comboMeter.gameObject.activeSelf)
            {
                // tall phones: under the streak pill (the top band leaves room); 16:9 / tablets: that spot covers the right
                // order bubble, so it sits left of the streak pill, under the orders bar's right end
                var rt = (RectTransform)ui.comboMeter.transform;
                if (_comboHome == null) _comboHome = rt.anchoredPosition;
                bool band = ui.layout != null && ui.layout.topBand != null && ui.layout.topBand.gameObject.activeSelf;
                rt.anchoredPosition = band ? _comboHome.Value : new Vector2(-330f, -178f);
                ui.comboMeter.gameObject.SetActive(true);
                ui.comboMeter.alpha = 1f;
                ui.comboMeter.transform.localScale = Vector3.zero;
                StartCoroutine(Tween.Scale(ui.comboMeter.transform, Vector3.one, .3f, k => Ease.OutBack(k, 2f)));
            }
            else StartCoroutine(Tween.Bounce(ui.comboMeter.transform, rush ? .22f : .15f, .25f));
            if (rush && _combo == rushFromCombo) { Haptics.Medium(); audioManager.Play(art.star, .6f, 1.25f); }
        }

        /// <summary>Every frame (LateUpdate): the combo bar drains, the meter fades out when the window closes; the HUD flame
        /// flickers; the rush heat eases in and out.</summary>
        void StreakTick()
        {
            float left = 0f;
            bool live = _praiseLevel == _levelNumber && _combo >= 1 && !_won;
            if (live) left = 1f - (Time.time - _lastServeAt) / ComboWindow;
            if (ui.comboMeter != null && ui.comboMeter.gameObject.activeSelf)
            {
                if (left <= 0f)
                {
                    ui.comboMeter.alpha -= Time.deltaTime * 4f;
                    if (ui.comboMeter.alpha <= 0f) ui.comboMeter.gameObject.SetActive(false);
                }
                else
                {
                    ui.comboMeter.alpha = 1f;
                    ui.comboFill.sizeDelta = new Vector2(Mathf.Max(8f, ui.comboFillMax * left), ui.comboFill.sizeDelta.y);
                    float w = 1f + Mathf.Sin(Time.time * 11f) * .06f * (_combo >= rushFromCombo ? 1.6f : 1f);
                    ui.comboFlame.rectTransform.localScale = new Vector3(2f - w, w, 1f);
                }
            }
            float heatTo = live && _combo >= rushFromCombo ? Mathf.Clamp01(left * 1.5f) : 0f;
            _rushHeat = Mathf.MoveTowards(_rushHeat, heatTo, Time.deltaTime * 2.5f);
            if (ui.streakPill != null && ui.streakPill.gameObject.activeSelf && ui.streakFlame.sprite == ui.flameOn)
            {
                float t = Time.time;
                float w = 1f + (Mathf.PerlinNoise(t * 3.1f, 0f) - .5f) * .14f;
                ui.streakFlame.rectTransform.localScale = new Vector3(1f + (1f - w) * .5f, w, 1f);
            }
        }

        // ------------------------------------------------------------------ stuck popup
        /// <summary>The offer page shows the streak a rescue keeps; the give-up page says it will end.</summary>
        void StreakOnStuck(bool offerPage)
        {
            bool stake = StreakAtStake;
            if (ui.stuckStreak != null)
            {
                ui.stuckStreak.gameObject.SetActive(stake && offerPage);
                if (stake) ui.stuckStreakText.text = SaveData.Streak.ToString();
                if (stake && offerPage)
                {
                    ui.stuckStreak.localScale = Vector3.zero;
                    StartCoroutine(Tween.Scale(ui.stuckStreak, Vector3.one, .35f, k => Ease.OutBack(k, 2.2f)));
                }
            }
            if (ui.stuckQuitCaption != null && !offerPage)
            {
                ui.stuckQuitCaption.text = stake ? $"You'll lose your {SaveData.Streak}-win streak!" : "You'll restart this level";
                ui.stuckQuitIcon.sprite = stake ? ui.flameOn : ui.heartSprite;
            }
        }

        // ------------------------------------------------------------------ win screen
        /// <summary>The streak / combo chips pop in under the title once the coins are up; the streak counts up by one.</summary>
        IEnumerator WinBonusAnim()
        {
            if (ui.winBonusRow == null || _autoPlay) yield break;
            int s = SaveData.Streak;
            bool showStreak = StreakLevel(_levelNumber) && s > 0, showCombo = _comboCoins > 0;
            if (!showStreak && !showCombo) yield break;
            bool newBest = s > _bestBefore && s >= 3;
            ui.winStreakChip.gameObject.SetActive(showStreak);
            ui.winComboChip.gameObject.SetActive(showCombo);
            ui.winStreakBest.gameObject.SetActive(false);
            string Line(int n) => $"{n} Win Streak <color=#FFD84A>+{StreakPct(n)}%</color>";
            ui.winStreakText.text = Line(s > _streakBefore ? _streakBefore : s);
            ui.winComboText.text = $"Combo <color=#FFD84A>+{_comboCoins}</color>";
            // chip widths from their text, side by side, centred
            float ws = 0f, wc = 0f, gap = 24f;
            if (showStreak) { ws = ui.winStreakText.GetPreferredValues(Line(s)).x + 170f; ui.winStreakChip.sizeDelta = new Vector2(ws, ui.winStreakChip.sizeDelta.y); }
            if (showCombo) { wc = ui.winComboText.GetPreferredValues(ui.winComboText.text).x + 140f; ui.winComboChip.sizeDelta = new Vector2(wc, ui.winComboChip.sizeDelta.y); }
            float total = ws + wc + (showStreak && showCombo ? gap : 0f), x = -total * .5f;
            if (showStreak)
            {
                ui.winStreakChip.anchoredPosition = new Vector2(x + ws * .5f, 0f);
                ui.winStreakFlame.rectTransform.anchoredPosition = new Vector2(-ws * .5f + 58f, 10f);
                ui.winStreakText.rectTransform.anchoredPosition = new Vector2(48f, 2f);
                ui.winStreakText.rectTransform.sizeDelta = new Vector2(ws - 110f, 70f);
                ui.winStreakBest.anchoredPosition = new Vector2(ws * .5f - 60f, 50f);
                x += ws + gap;
            }
            if (showCombo)
            {
                ui.winComboChip.anchoredPosition = new Vector2(x + wc * .5f, 0f);
                ui.winComboText.rectTransform.anchoredPosition = new Vector2(30f, 2f);
                ui.winComboText.rectTransform.sizeDelta = new Vector2(wc - 90f, 70f);
                var coin = ui.winComboChip.Find("Coin") as RectTransform;
                if (coin != null) coin.anchoredPosition = new Vector2(-wc * .5f + 50f, 2f);
            }
            ui.winBonusRow.gameObject.SetActive(true);
            foreach (var c in new[] { ui.winStreakChip, ui.winComboChip }) c.localScale = Vector3.zero;
            if (showStreak)
            {
                StartCoroutine(Tween.Scale(ui.winStreakChip, Vector3.one, .35f, k => Ease.OutBack(k, 2f)));
                audioManager.Play(art.pop, .6f, 1.1f);
                yield return new WaitForSeconds(.3f);
                if (s > _streakBefore)
                {
                    ui.winStreakText.text = Line(s);
                    StartCoroutine(Tween.Bounce(ui.winStreakFlame.transform, .35f, .35f));
                    StartCoroutine(Tween.Bounce(ui.winStreakText.transform, .18f, .3f));
                    audioManager.Play(art.star, .6f, 1f + Mathf.Min(s, 10) * .04f);
                    Haptics.Light();
                }
                if (newBest)
                {
                    yield return new WaitForSeconds(.15f);
                    ui.winStreakBest.gameObject.SetActive(true);
                    ui.winStreakBest.localScale = Vector3.zero;
                    StartCoroutine(Tween.Scale(ui.winStreakBest, Vector3.one, .3f, k => Ease.OutBack(k, 2.6f)));
                }
            }
            if (showCombo)
            {
                yield return new WaitForSeconds(.12f);
                StartCoroutine(Tween.Scale(ui.winComboChip, Vector3.one, .35f, k => Ease.OutBack(k, 2f)));
                audioManager.Play(art.coin, .5f, 1.15f);
            }
        }
    }
}
