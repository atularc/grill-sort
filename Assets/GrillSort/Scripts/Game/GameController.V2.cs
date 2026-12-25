using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GrillSort
{
    /// <summary>
    /// Art direction v2 (2026-12-04, Docs/ArtDirection-v2.md): the Satay Grill-style cook show on a finished tray, the
    /// served skewer landing on the customer's plate with a NICE! sticker, boosters that unlock one by one (Skewer Jam's
    /// "Up next" track + "Booster Unlocked" card), and the banner ad strip. Everything is authored in the scene by
    /// GrillSortSetup; this only toggles, re-skins and tweens it.
    /// </summary>
    public sealed partial class GameController
    {
        /// <summary>Level each booster opens at (undo, hint, shuffle, extra tray). Undo is there from the start.</summary>
        public static readonly int[] BoosterUnlock = { 1, 5, 8, 3 };
        /// <summary>Order the boosters open in (for the win screen's "Up next" track).</summary>
        static readonly int[] UnlockOrder = { 0, 3, 1, 2 };
        /// <summary>Test hook (Booster Play Test): every booster usable on every level.</summary>
        public static bool IgnoreBoosterLocks;
        /// <summary>Test hook (Booster Play Test): boosters on whatever Remote Config says; null = the normal rule.</summary>
        public static bool? ForceBoosters;
        static readonly string[] BoosterDesc = { "Take back your last move", "Shows the next best move", "Mix up all the food", "Adds an empty tray" };

        [Header("Boosters")]
        [Tooltip("The four booster buttons (Undo, Hint, Shuffle, Extra tray) when Remote Config has no \"boosters_enabled\" value (key not set, no internet yet, Editor). OFF: Aaron 2026-12-25, \"please remove the boosters for this version\" (1.0.0.6). Off = the same four buttons become Sound, Music, Vibration and Restart, Pause is hidden and no \"Booster Unlocked\" card shows. Remote Config 1 / 0 wins over this. The \"So Close!\" rescue works either way.")]
        public bool boostersOn = false;
        /// <summary>What the screen shows now (the scene is built with the boosters on); see <see cref="ApplyBoosterMode"/>.</summary>
        bool _boosters = true;

        // ------------------------------------------------------------------ bottom bar without boosters
        const int BarSound = 0, BarMusic = 1, BarVibration = 2, BarRestart = 3;
        /// <summary>Distance between the four buttons, and their size (the art is 208 x 212 with a soft edge).</summary>
        const float BarStep = 230f, BarW = 166f, BarH = BarW * 212f / 208f;

        /// <summary>The booster row as the scene has it, kept the first time it is changed.</summary>
        Vector2[] _rowPos, _rowSize, _rowIconPos, _rowIconSize; Sprite[] _rowIcon; float _reasonY;

        /// <summary>
        /// Boosters or settings bar, from Remote Config (<see cref="Sdk.BoostersKey"/>, else <see cref="boostersOn"/>). Called
        /// when a level is set up and once more as the first loading screen lifts (Remote Config usually answers behind
        /// it), so the buttons never change while a level is being played. Only re-skins and moves objects that are
        /// already in the scene.
        /// </summary>
        void ApplyBoosterMode()
        {
            bool on = ForceBoosters ?? Sdk.RemoteBool(Sdk.BoostersKey, boostersOn);
            if (on == _boosters) return;
            _boosters = on;
            int n = ui.boosters.Length;
            var reason = ui.stuckReason.rectTransform; var undo = (RectTransform)ui.stuckUndo.transform;
            if (_rowPos == null)
            {
                _rowPos = new Vector2[n]; _rowSize = new Vector2[n]; _rowIconPos = new Vector2[n]; _rowIconSize = new Vector2[n]; _rowIcon = new Sprite[n];
                for (int i = 0; i < n; i++)
                {
                    var rt = (RectTransform)ui.boosters[i].transform; var ic = ui.boosterIcons[i];
                    _rowPos[i] = rt.anchoredPosition; _rowSize[i] = rt.sizeDelta;
                    _rowIcon[i] = ic.sprite; _rowIconPos[i] = ic.rectTransform.anchoredPosition; _rowIconSize[i] = ic.rectTransform.sizeDelta;
                }
                _reasonY = reason.anchoredPosition.y;
            }
            for (int i = 0; i < n; i++)
            {
                var rt = (RectTransform)ui.boosters[i].transform; var ic = ui.boosterIcons[i];
                rt.anchoredPosition = on ? _rowPos[i] : new Vector2((i - 1.5f) * BarStep, _rowPos[i].y);
                rt.sizeDelta = on ? _rowSize[i] : new Vector2(BarW, BarH);
                ic.sprite = on ? _rowIcon[i] : art.barSlash;                    // off: the "off" slash, sized as in Settings
                ic.rectTransform.sizeDelta = on ? _rowIconSize[i] : Vector2.one * BarW * .9f;
                ic.rectTransform.anchoredPosition = on ? _rowIconPos[i] : new Vector2(0f, 3f);
                if (on) continue;                                                // (RefreshBoosterLooks sets them when on)
                ui.boosterBadges[i].gameObject.SetActive(false);
                ui.boosterLocks[i].gameObject.SetActive(false);
            }
            ui.pauseButton.gameObject.SetActive(on);
            // "So Close!" popup: its small "Undo last move" link goes too; the reason line takes the middle of the band
            undo.gameObject.SetActive(on);
            reason.anchoredPosition = new Vector2(reason.anchoredPosition.x, on ? _reasonY : (_reasonY + undo.anchoredPosition.y) * .5f);
            RefreshBoosters();
        }

        /// <summary>On / off look of the bar, from the same saved values the Settings popup uses.</summary>
        void RefreshBar()
        {
            for (int i = 0; i < ui.boosters.Length; i++)
            {
                bool on = i switch { BarSound => SaveData.SfxVol > 0f, BarMusic => SaveData.MusicVol > 0f, BarVibration => SaveData.Haptic, _ => true };
                ui.boosterDiscs[i].sprite = on ? art.barIcons[i] : art.barIconsOff[i];
                ui.boosterIcons[i].gameObject.SetActive(!on);
            }
        }

        void BarTap(int i)
        {
            if (i == BarRestart) { AskRestart(); return; }
            if (i == BarSound) ToggleSound("game_scene");
            else if (i == BarMusic) ToggleMusic("game_scene");
            else ToggleVibration("game_scene");
            StartCoroutine(Tween.Bounce(ui.boosters[i].transform, .1f, .25f));
        }

        /// <summary>The Restart button sits right under the trays, so a wrong tap must not lose the level: it asks first, on
        /// the stuck popup's "You'll restart this level" page (Retry / Resume).</summary>
        bool _askRestart;
        void AskRestart()
        {
            if (_won || _dragging || AnyPopupOpen()) return;
            Click();
            Sdk.UiClick("button_restart", "game_scene");
            _askRestart = true;
            ShowStuckPage(false);
            ui.stuckTitle.text = "Restart?";
            FitPlaque(ui.stuckTitle);
            OpenPopup(ui.stuckPopup, ui.stuckPanel);
        }

        bool BoosterLocked(int i) => !IgnoreBoosterLocks && !_autoPlay && !DemoOn && _levelNumber < BoosterUnlock[i];

        void InitV2()
        {
            if (ui.unlockPopup != null)
            {
                HidePopupNow(ui.unlockPopup);
                ui.unlockClaim.onClick.AddListener(() => { Click(); ClosePopup(ui.unlockPopup); RefreshBoosters(); });
            }
            if (ui.bannerRemove != null)
                ui.bannerRemove.onClick.AddListener(() => { Click(); Toast("Remove Ads is coming soon!"); });
        }

        /// <summary>Discs, count badges and locks for the current level.</summary>
        void RefreshBoosterLooks()
        {
            if (ui.boosterDiscs == null || ui.boosterDiscs.Length == 0) return;
            if (!_boosters) { RefreshBar(); return; }
            for (int i = 0; i < ui.boosters.Length; i++)
            {
                bool locked = BoosterLocked(i);
                ui.boosterDiscs[i].sprite = locked ? ui.boosterDiscLocked : ui.boosterDiscOn;
                ui.boosterIcons[i].gameObject.SetActive(!locked);
                ui.boosterBadges[i].gameObject.SetActive(!locked);
                ui.boosterLocks[i].gameObject.SetActive(locked);
                if (locked) ui.boosterLockText[i].text = "Lv." + BoosterUnlock[i];
                int n = SaveData.Booster(i);
                ui.boosterBadges[i].sprite = n > 0 ? ui.badgeCount : ui.badgePlus;
                ui.boosterCounts[i].gameObject.SetActive(n > 0);
            }
        }

        /// <summary>The level a booster opens on shows its "Booster Unlocked" card once (after the intro).</summary>
        IEnumerator UnlockCard(int level)
        {
            int b = -1;
            for (int i = 0; i < BoosterUnlock.Length; i++)
                if (BoosterUnlock[i] == level && level > 1 && !SaveData.BoosterSeen(i)) b = i;
            if (b < 0 || _autoPlay || IgnoreBoosterLocks || DemoOn || ui.unlockPopup == null) yield break;
            while (Covered || Settling) yield return null;
            yield return new WaitForSeconds(.5f);
            if (!_boosters || _levelNumber != level || _won) yield break;   // (known for sure only once the loading screen is gone)
            SaveData.SetBoosterSeen(b);
            int had = SaveData.Booster(b);
            SaveData.SetBooster(b, Mathf.Max(had, 2));   // the card gives 2 free uses
            if (had < 2) Sdk.BoosterIn(BoosterPlacement[b], 2 - had, "unlock_gift");
            ui.unlockName.text = BoosterName(b);
            ui.unlockDesc.text = BoosterDesc[b];
            ui.unlockIcon.sprite = art.boosterIcons[b];
            OpenPopup(ui.unlockPopup, ui.unlockPanel);
            audioManager.Play(art.win, .5f, 1.1f);
        }

        [Tooltip("Win screen \"Up next\" booster track. Off: the user asked to remove it (2026-12-05).")]
        public bool winBoosterTrack = false;

        /// <summary>Win screen "Up next": the next booster to open, the wins done toward it, a check on the last one opened.</summary>
        void UpdateWinTrack()
        {
            if (ui.winTrack == null) return;
            if (!winBoosterTrack) { ui.winTrack.gameObject.SetActive(false); return; }
            int nextLevel = _levelNumber + 1, next = -1, prev = -1;
            foreach (int b in UnlockOrder)
            {
                if (BoosterUnlock[b] <= nextLevel) prev = b;
                else if (next < 0) next = b;
            }
            ui.winTrack.gameObject.SetActive(next >= 0 && !DemoOn);
            if (next < 0) return;
            int from = prev >= 0 ? BoosterUnlock[prev] : 1, to = BoosterUnlock[next];
            int done = Mathf.Clamp(nextLevel - from, 0, to - from), need = to - from;
            ui.winTrackText.text = $"{done}/{need}";
            ui.winTrackIcons[0].sprite = art.boosterIcons[prev >= 0 ? prev : 0];
            ui.winTrackIcons[1].sprite = art.boosterIcons[next];
            ui.winTrackCheck.gameObject.SetActive(prev >= 0);
            float target = ui.winTrackFillMax * done / Mathf.Max(1, need);
            float start = ui.winTrackFillMax * Mathf.Max(0, done - 1) / Mathf.Max(1, need);
            ui.winTrackFill.sizeDelta = new Vector2(start, ui.winTrackFill.sizeDelta.y);
            StartCoroutine(Tween.Delay(.6f, () => StartCoroutine(Tween.Run(.5f, k => ui.winTrackFill.sizeDelta = new Vector2(Mathf.Lerp(start, target, k), ui.winTrackFill.sizeDelta.y), Ease.OutCubic))));
        }

        // ------------------------------------------------------------------ cook show (Satay Grill juice)
        /// <summary>
        /// Cook show v4, copied beat for beat from the client's Satay Grill video (WhatsApp 2026-12-04, 3.4-5.9 s; user
        /// 2026-12-07: "the flames should be really great"), turned to our vertical skewer:
        ///  .00-1.20  FIRE. A small fan waves at the skewer's free end; on every stroke (3 in all) the coals flare: a glowing
        ///            line along the skewer and ~18 sharp flame tongues (half behind the food, half in front, each its own
        ///            height, lean and flicker) shoot up, then sink back to a low ragged band. Golden sparks drift up the
        ///            whole time, a thin white sizzle ring pops on a piece with each flare, and the pieces SEAR: dark
        ///            grill marks and a caramel rim fade in (FoodArt.sear).
        ///  1.20-2.00 SAUCE. The bottle flips upside down over the top piece, runs down the skewer with a thin stream falling
        ///            straight onto each piece, which pops and gets dark glossy sauce blobs (FoodArt.sauce). "Glazed!".
        ///  1.90      "Sizzling!" as the skewer lifts off (ServeSkewer); the served skewer keeps the sear and sauce.
        /// </summary>
        IEnumerator CookShow(GrillView v, int pieces)
        {
            if (v.cookFlames == null || v.cookBase == null) { yield return new WaitForSeconds(.55f); yield break; }
            float topY = GrillView.SlotY[0], bottom = GrillView.SlotY[Mathf.Max(0, pieces - 1)];
            float foodH = GrillView.FoodScale * 120f;
            const float dur = 2.0f, fireEnd = 1.2f, strokeHz = 2.5f, sauceIn = 1.15f, sauceOut = 1.95f;

            // flames, per piece (the reference: every shrimp has its own fire licking up under it): CookFrontPer tongues
            // spread across the piece's lower edge, drawn over its lower half, and CookBackPer taller ones behind it,
            // flaring out at its sides. Each has its own height, lean, burst timing and flicker.
            int nf = v.cookFlames.Length, nBack = GrillView.MaxSlots * GrillView.CookBackPer;
            var fx = new float[nf]; var fy = new float[nf]; var fh = new float[nf]; var fl = new float[nf]; var fp = new float[nf];
            var fOn = new bool[nf];
            for (int k = 0; k < nf; k++)
            {
                bool back = k < nBack;
                int slot = back ? k / GrillView.CookBackPer : (k - nBack) / GrillView.CookFrontPer;
                int j = back ? k % GrillView.CookBackPer : (k - nBack) % GrillView.CookFrontPer;
                fOn[k] = slot < pieces;
                var f = v.cookFlames[k];
                f.gameObject.SetActive(fOn[k]);
                if (!fOn[k]) continue;
                float py = GrillView.SlotY[slot];
                if (back)
                {
                    float side = j == 0 ? -1f : 1f;
                    fx[k] = side * Random.Range(44f, 60f);
                    fy[k] = py - foodH * Random.Range(.45f, .6f);
                    fh[k] = Random.Range(.8f, 1.05f);
                    fl[k] = side * Random.Range(6f, 16f);              // flaring outward
                }
                else
                {
                    float u = (j + .5f) / GrillView.CookFrontPer;
                    fx[k] = Mathf.Lerp(-50f, 50f, u) + Random.Range(-7f, 7f);
                    fy[k] = py - foodH * Random.Range(.6f, .7f);   // at the piece's bottom edge: the food stays readable
                    float mid = 1f - Mathf.Abs(u - .5f) * 1.1f;      // taller in the middle, like a real flare
                    fh[k] = Random.Range(.4f, .56f) * (.75f + .35f * mid);
                    fl[k] = (u - .5f) * Random.Range(10f, 22f);
                    f.transform.SetAsLastSibling();
                }
                fp[k] = Random.Range(0f, .1f);
                f.rectTransform.anchoredPosition = new Vector2(fx[k], fy[k]);
                f.rectTransform.localScale = new Vector3(1f, 0f, 1f);
            }
            var bse = v.cookBase; var brt = bse.rectTransform;
            bse.gameObject.SetActive(true);
            brt.anchoredPosition = new Vector2(0f, (topY + bottom) * .5f - foodH * .2f);
            brt.sizeDelta = new Vector2(220f, (topY - bottom) + foodH * 2.2f);
            // sparks
            var sp = v.cookEmbers ?? new Image[0];
            var sx = new float[sp.Length]; var sy = new float[sp.Length]; var st = new float[sp.Length]; var sl = new float[sp.Length]; var ss = new float[sp.Length];
            void Spawn(int k)
            {
                sx[k] = Random.Range(-80f, 80f); sy[k] = Mathf.Lerp(bottom - foodH * .6f, topY, Random.value);
                st[k] = 0f; sl[k] = Random.Range(.6f, 1.1f); ss[k] = Random.Range(.45f, 1.1f);
            }
            for (int k = 0; k < sp.Length; k++) { Spawn(k); st[k] = -Random.Range(0f, .6f); sp[k].gameObject.SetActive(true); sp[k].transform.SetAsLastSibling(); sp[k].rectTransform.localScale = Vector3.zero; }
            var rings = v.cookRings ?? new Image[0];
            var ringT = new float[rings.Length]; for (int k = 0; k < rings.Length; k++) { ringT[k] = 99f; rings[k].gameObject.SetActive(false); }
            int nextRing = 0, lastStroke = -1;
            // fan at the skewer's free (bottom) end, right side
            var fan = v.cookFan.rectTransform;
            v.cookFan.gameObject.SetActive(true);
            v.cookFan.transform.SetAsLastSibling();
            fan.sizeDelta = new Vector2(96f, 96f * 236f / 192f);
            fan.anchoredPosition = new Vector2(84f, bottom - foodH * .75f);
            var bottle = v.cookBottle.rectTransform;
            v.cookBottle.gameObject.SetActive(false);
            v.cookSauce.gameObject.SetActive(false);
            for (int i = 0; i < pieces; i++) v.SetCook(i, 0f, 0f);
            audioManager.Play(art.sizzle, .35f, 1.1f);   // softer (user 2026-12-05)
            Haptics.Light();

            bool[] sauced = new bool[pieces];
            bool glazedWord = false, sizzleWord = false;
            float t = 0f;
            while (t < dur)
            {
                float dt = Time.deltaTime;
                t += dt;
                // fire envelope and the fan strokes (a flare on each forward stroke)
                float env = Mathf.Clamp01(t / .1f) * (1f - Ease.InCubic(Mathf.Clamp01((t - (fireEnd - .25f)) / .25f)));
                float ph = t * strokeHz;
                float stroke = Mathf.Sin(ph * Mathf.PI * 2f);
                fan.localRotation = Quaternion.Euler(0f, 0f, 18f + stroke * 30f);
                GrillView.SetAlpha(v.cookFan, Mathf.Clamp01(t / .1f) * Mathf.Clamp01((fireEnd + .05f - t) / .15f));
                int strokeIdx = Mathf.FloorToInt(ph + .25f);
                if (strokeIdx != lastStroke && t < fireEnd - .2f)
                {   // a flare: sizzle ring on a piece, a little haptic, a soft whoosh of the coals
                    lastStroke = strokeIdx;
                    if (rings.Length > 0)
                    {
                        int r = nextRing++ % rings.Length; ringT[r] = 0f;
                        rings[r].gameObject.SetActive(true); rings[r].transform.SetAsLastSibling();
                        int piece = Random.Range(0, pieces);
                        rings[r].rectTransform.anchoredPosition = new Vector2(Random.Range(-12f, 12f), GrillView.SlotY[piece]);
                    }
                    if (strokeIdx > 0) Haptics.Light();
                }
                for (int k = 0; k < nf; k++)
                {
                    if (!fOn[k]) continue;
                    // each flame bursts on the stroke (sharp rise, slower fall) a little after its neighbours
                    float sp01 = Mathf.Repeat(ph + .25f - fp[k] * strokeHz, 1f);
                    float burst = sp01 < .18f ? Ease.OutBack(sp01 / .18f, 1.4f) : Mathf.Exp(-(sp01 - .18f) * 4.2f);
                    float flick = 1f + (Mathf.PerlinNoise(t * 11f, k * 1.7f) - .5f) * .5f;
                    float h = env * fh[k] * (.42f + .75f * burst) * flick;
                    float w = .85f + (Mathf.PerlinNoise(t * 8f + 5f, k) - .5f) * .3f;
                    var r = v.cookFlames[k].rectTransform;
                    r.localScale = new Vector3(w * Mathf.Lerp(.6f, 1f, Mathf.Clamp01(h * 1.4f)), Mathf.Max(0f, h), 1f);
                    r.localRotation = Quaternion.Euler(0f, 0f, fl[k] + (Mathf.PerlinNoise(t * 6f, k * 3f) - .5f) * 8f - stroke * 4f);
                    GrillView.SetAlpha(v.cookFlames[k], Mathf.Clamp01(h * 3f));
                }
                float flare = Mathf.Max(0f, stroke);
                GrillView.SetAlpha(bse, env * (.38f + .3f * flare));
                // the pieces sear as the fire works (dark marks + caramel rim)
                float sear = Ease.InOutCubic(Mathf.Clamp01((t - .15f) / .95f));
                for (int i = 0; i < pieces; i++) v.SetCook(i, sear, sauced[i] ? 1f : 0f);
                // sparks drift up and twinkle out, re-spawning while the grill is hot
                for (int k = 0; k < sp.Length; k++)
                {
                    st[k] += dt;
                    float u = st[k] / sl[k];
                    if (u >= 1f && t < fireEnd + .3f) { Spawn(k); u = 0f; }
                    bool on = u > 0f && u < 1f;
                    float a = on ? Mathf.Sin(u * Mathf.PI) * (.6f + .4f * Mathf.PerlinNoise(t * 20f, k)) : 0f;
                    var rt = sp[k].rectTransform;
                    rt.localScale = Vector3.one * (on ? ss[k] * (1f - u * .4f) : 0f);
                    rt.anchoredPosition = new Vector2(sx[k] + Mathf.Sin((t + k) * 4f) * 10f, sy[k] + u * 170f);
                    GrillView.SetAlpha(sp[k], a);
                }
                for (int k = 0; k < rings.Length; k++)
                {
                    if (ringT[k] > 1f) continue;
                    ringT[k] += dt / .38f;
                    float u = Mathf.Clamp01(ringT[k]);
                    rings[k].rectTransform.localScale = Vector3.one * Mathf.Lerp(.35f, 1.15f, Ease.OutCubic(u));
                    GrillView.SetAlpha(rings[k], (1f - u) * .9f);
                    if (u >= 1f) rings[k].gameObject.SetActive(false);
                }
                // sauce: the bottle flips in over the top piece, runs down the skewer, flips away
                bool bottleOn = t > sauceIn && t < sauceOut;
                v.cookBottle.gameObject.SetActive(bottleOn);
                if (bottleOn)
                {
                    v.cookBottle.transform.SetAsLastSibling();
                    float k01 = Mathf.InverseLerp(sauceIn + .15f, sauceOut - .15f, t);
                    float py = Mathf.Lerp(topY, bottom, Ease.InOutCubic(k01));
                    float enter = 1f - Ease.OutCubic(Mathf.Clamp01((t - sauceIn) / .15f));
                    float leave = Ease.InCubic(Mathf.Clamp01((t - (sauceOut - .15f)) / .15f));
                    var nozzle = new Vector2(26f + 150f * (enter + leave), py + 64f + 50f * enter);
                    bottle.anchoredPosition = nozzle;
                    bottle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(155f, 20f, Mathf.Max(enter, leave)) + Mathf.Sin(t * 34f) * 3f);
                    bool pouring = enter < .05f && leave < .05f;
                    v.cookSauce.gameObject.SetActive(pouring);
                    if (pouring)
                    {   // a thin stream falling straight down onto the piece
                        v.cookSauce.transform.SetSiblingIndex(v.cookBottle.transform.GetSiblingIndex());
                        var srt = v.cookSauce.rectTransform;
                        srt.anchoredPosition = nozzle;
                        srt.localRotation = Quaternion.identity;
                        srt.sizeDelta = new Vector2(9f + Mathf.Sin(t * 45f), 52f);
                        for (int i = 0; i < pieces; i++)
                            if (!sauced[i] && py <= GrillView.SlotY[i] + 14f)
                            {
                                sauced[i] = true;
                                StartCoroutine(SaucePiece(v, i));
                                audioManager.Play(art.pop, .2f, 1.15f + i * .06f);
                            }
                    }
                }
                else v.cookSauce.gameObject.SetActive(false);
                if (!glazedWord && t > 1.72f)
                {
                    glazedWord = true;
                    v.glazedWord.rectTransform.anchoredPosition = new Vector2(64f, bottom - foodH * .1f);
                    StartCoroutine(PopText(v.glazedWord, .35f));
                }
                if (!sizzleWord && t > 1.9f) { sizzleWord = true; StartCoroutine(PopText(v.sizzleWord, .35f)); Haptics.Medium(); }
                yield return null;
            }
            for (int i = 0; i < pieces; i++) v.SetCook(i, 1f, 1f);
            foreach (var f in v.cookFlames) f.gameObject.SetActive(false);
            foreach (var e in sp) e.gameObject.SetActive(false);
            foreach (var r in rings) r.gameObject.SetActive(false);
            bse.gameObject.SetActive(false);
            v.cookFan.gameObject.SetActive(false);
            v.cookBottle.gameObject.SetActive(false);
            v.cookSauce.gameObject.SetActive(false);
        }

        /// <summary>The stream reaches a piece: it squashes, the sauce blobs splash on (FoodArt.sauce), a glint.</summary>
        IEnumerator SaucePiece(GrillView v, int i)
        {
            var rt = v.slots[i];
            int sp = v.sparkles != null && v.sparkles.Length > 0 ? i % v.sparkles.Length : -1;
            if (sp >= 0)
            {
                var s = v.sparkles[sp];
                s.gameObject.SetActive(true);
                s.transform.SetAsLastSibling();
                s.rectTransform.anchoredPosition = new Vector2(-30f + (i % 2) * 58f, GrillView.SlotY[i] + 22f);
            }
            yield return Tween.Run(.2f, k =>
            {
                float sq = Mathf.Sin(k * Mathf.PI) * .1f;
                rt.localScale = new Vector3(1f + sq, 1f - sq * .6f, 1f);
                if (sp >= 0) { float g = Mathf.Sin(k * Mathf.PI); v.sparkles[sp].rectTransform.localScale = new Vector3(g, g, 1f); v.sparkles[sp].rectTransform.localEulerAngles = new Vector3(0f, 0f, k * 90f); }
            });
            rt.localScale = Vector3.one;
            if (sp >= 0) v.sparkles[sp].gameObject.SetActive(false);
        }

        IEnumerator PopText(TMPro.TextMeshProUGUI w, float hold)
        {
            if (w == null) yield break;
            w.gameObject.SetActive(true);
            w.transform.SetAsLastSibling();   // over the food slots
            var rt = w.rectTransform;
            var basePos = rt.anchoredPosition;
            w.alpha = 1f;
            rt.localScale = Vector3.zero;
            yield return Tween.Scale(rt, Vector3.one, .3f, k => Ease.OutBack(k, 2.2f));
            yield return new WaitForSeconds(hold);
            yield return Tween.Run(.3f, k => { rt.anchoredPosition = basePos + new Vector2(0f, k * 40f); w.alpha = 1f - k; });
            rt.anchoredPosition = basePos;
            w.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ queue
        int _queueFace0 = -1;
        /// <summary>Last count on the waiting pill (-1 = a level just loaded, no pop).</summary>
        int _queueShown = -1;

        /// <summary>
        /// v2.1: the order queue on screen. The pill counts the orders still waiting (not yet in the row); the next two
        /// customers stand at the left with their food in a mini bubble: the faces they will really have when they step
        /// up (NextFace hands faces out in order). Figures only show where the row leaves room, so nobody stands behind a
        /// front customer (5-tray levels: pill only).
        /// </summary>
        void RefreshQueue()
        {
            if (ui.waitingPill == null || _board == null) return;
            var foods = new List<int>();
            for (int q = _board.QueueNext; q < _board.QueueCount; q++) if (_board.QueueTarget(q) >= 0) foods.Add(_board.QueueTarget(q));
            ui.waitingPill.SetActive(foods.Count > 0);
            // the count ticking down gets a small pop (2026-12-16 polish: the queue shrinking is progress the player
            // should feel, not a silent number change)
            if (_queueShown >= 0 && foods.Count < _queueShown && foods.Count > 0)
                StartCoroutine(Tween.Bounce(ui.waitingPill.transform, .16f, .28f));
            _queueShown = foods.Count;
            ui.waitingText.text = foods.Count.ToString();
            float minX = float.MaxValue;
            foreach (var c in ui.customers) if (c.gameObject.activeSelf) minX = Mathf.Min(minX, c.rect.anchoredPosition.x);
            int face0 = _nextAnimal % art.customers.Length;
            bool moved = _queueFace0 >= 0 && face0 != _queueFace0;
            _queueFace0 = face0;
            for (int k = 0; k < ui.queueFigures.Length; k++)
            {
                var fig = ui.queueFigures[k];
                // in the free space left of the first customer: the next in line 150 left of them, then 62 apart (smaller
                // faces since 2026-12-05); a figure shows only if its face and bubble are fully on screen (x >= -480 in
                // the 1080-wide customers layer)
                float x = (minX == float.MaxValue ? -200f : minX) - 165f - 62f * k;
                bool on = k < foods.Count && x >= -480f;
                fig.gameObject.SetActive(on);
                if (!on) continue;
                ui.queueBodies[k].sprite = art.customers[(FaceOverride >= 0 ? FaceOverride : _nextAnimal + k) % art.customers.Length];
                ui.queueFoods[k].sprite = art.foods[foods[k]].grilled;
                if (moved)
                {   // the line shuffles forward: slide in from the left, the bubble pops
                    fig.anchoredPosition = new Vector2(x - 70f, 0f);
                    StartCoroutine(Tween.Move(fig, new Vector2(x, 0f), .35f, t => Ease.OutBack(t, 1.1f)));
                    var b = ui.queueBubbles[k]; b.localScale = Vector3.zero;
                    StartCoroutine(Tween.Delay(.2f, () => StartCoroutine(Tween.Scale(b, Vector3.one, .25f, t => Ease.OutBack(t)))));
                }
                else fig.anchoredPosition = new Vector2(x, 0f);
            }
        }

        // ------------------------------------------------------------------ plates
        /// <summary>Plates live in the counter overlay: they follow their customer slot's place and scale.</summary>
        void SyncPlates()
        {
            foreach (var c in ui.customers)
            {
                if (c.plate == null) continue;
                bool on = c.gameObject.activeSelf;
                if (c.plate.gameObject.activeSelf != on) c.plate.gameObject.SetActive(on);
                if (!on) continue;
                c.plate.anchoredPosition = new Vector2(c.rect.anchoredPosition.x, 0f);
                float ps = StageLayout.PlateScale * c.plateK; c.plate.localScale = new Vector3(ps, ps, 1f);
            }
        }

        /// <summary>Lays a skewer flat on the customer's plate (order ghost and served food share this layout).</summary>
        static float LayPlate(CustomerView c, GameArt.FoodArt fa, int pieces, float pieceW)
        {
            var pf = c.plateFood;
            pf.gameObject.SetActive(true);
            pf.Set(fa, pieces, pieceW);
            pf.SetTilt(-90f);
            float len = Mathf.Max(1f, pf.CompactTop - pf.CompactBottom);
            float k = CustomerView.PlateSkewerLen / len;
            pf.rect.localScale = new Vector3(k, k, 1f);
            pf.rect.anchoredPosition = new Vector2(0f, CustomerView.PlateY + 4f) - new Vector2((pf.CompactTop + pf.CompactBottom) * .5f * k, 0f);
            return k;
        }

        // Aaron 2026-12-07: "the dish sits on a plate from the start instead of showing as an order in a chat bubble, so
        // the part where it flies up doesn't feel logical". The order is in the chat bubble over the head again; the
        // plate in front of the customer starts EMPTY, the finished skewer flies onto it, the bubble gets its check and
        // the customer leaves with the plate.

        /// <summary>The (empty) plate pops onto the counter as its customer steps up.</summary>
        IEnumerator PopPlate(CustomerView c)
        {
            c.plateK = 0f;
            yield return Tween.Run(.28f, t => c.plateK = Ease.OutBack(t, 1.6f));
            c.plateK = 1f;
        }

        /// <summary>The customer takes their plate along: it shrinks away while they sink behind the counter.</summary>
        IEnumerator TakePlate(CustomerView c)
        {
            float k0 = c.plateK;
            yield return Tween.Run(.22f, t => c.plateK = k0 * (1f - Ease.InCubic(t)));
            c.plateK = 0f;
        }

        /// <summary>The cook-show words leave with the skewer (they used to hang over the empty tray after it flew off).</summary>
        void HideCookWords(GrillView v)
        {
            foreach (var w in new[] { v.glazedWord })   // "Sizzling!" pops as the skewer lifts (Satay Grill): it may stay
            {
                if (w == null || !w.gameObject.activeSelf) continue;
                var rt = w.rectTransform;
                StartCoroutine(Tween.Run(.12f, k => rt.localScale = Vector3.one * (1f - k), null));
                StartCoroutine(Tween.Delay(.12f, () => { if (w != null) w.gameObject.SetActive(false); }));
            }
        }

        /// <summary>The served skewer now lies on the plate: show the plate's copy, squash it, pop NICE! + stars and +coins.</summary>
        IEnumerator PlateLanded(CustomerView c, GameArt.FoodArt fa, int pieces, float pieceW)
        {
            if (c.plateFood == null) yield break;
            var pf = c.plateFood;
            c.plateServed = true;
            if (c.plateFoodGroup != null) c.plateFoodGroup.alpha = 1f;
            if (c.plateRing != null) c.plateRing.gameObject.SetActive(false);
            float k = LayPlate(c, fa, pieces, pieceW);
            pf.SetCook(1f, 1f);   // the served skewer keeps its sear and sauce
            StartCoroutine(Tween.Run(.22f, u =>
            {
                float sq = Mathf.Sin(u * Mathf.PI) * .14f;
                pf.rect.localScale = new Vector3(k * (1f + sq), k * (1f - sq), 1f);
            }));
            Praise(c);
            yield return null;
        }

        // ------------------------------------------------------------------ praise
        /// <summary>
        /// Praise ladder (user 2026-12-05: "like Sort Streak, but not a copy"). A serve within <see cref="ComboWindow"/> s of
        /// the last one climbs a step; a slow serve starts again at Yummy! / Tasty!. Each word has its own warm gradient and is
        /// spoken by a calm voice (GameArt.praiseVoice, same order).
        /// </summary>
        /// <summary>Our own words (user 2026-12-05: not Sort Streak's): two per ladder step, used in turn, index = step * 2 + alt.</summary>
        public static readonly string[] PraiseWords =
        {
            "Yummy!", "Tasty!", "Juicy!", "So Good!", "Delicious!", "Finger Licking!", "Sizzling!", "Hot Stuff!",
            "Smokin'!", "Sensational!", "Five Stars!", "Spectacular!", "On Fire!", "Red Hot!", "Grill Master!", "Top Chef!",
        };
        const int PraiseSteps = 8;
        readonly int[] _praiseAlt = new int[PraiseSteps];
        static readonly Color32[] PraiseTop =
        {
            new Color32(255, 240, 130, 255), new Color32(255, 222, 120, 255), new Color32(255, 190, 210, 255), new Color32(255, 226, 96, 255),
            new Color32(248, 176, 255, 255), new Color32(255, 200, 160, 255), new Color32(170, 218, 255, 255), new Color32(255, 244, 150, 255),
        };
        static readonly Color32[] PraiseBottom =
        {
            new Color32(255, 168, 30, 255), new Color32(255, 118, 36, 255), new Color32(236, 64, 112, 255), new Color32(240, 78, 28, 255),
            new Color32(186, 66, 222, 255), new Color32(234, 88, 58, 255), new Color32(78, 112, 238, 255), new Color32(232, 62, 40, 255),
        };
        /// <summary>Spoken praise / "Good luck!". OFF (user 2026-12-05: the synthetic voice "is so bad"): back on only with a
        /// real voice (actor or a top TTS), dropped into GameArt.praiseVoice.</summary>
        [Tooltip("Speak the praise words and 'Good luck!'. Off until a real voice recording exists.")]
        public bool praiseVoiceOn = false;
        const float ComboWindow = 8f;
        int _praiseLevel = -1, _combo, _servesThisLevel; float _lastServeAt;

        void Praise(CustomerView c)
        {
            if (c.praise == null || c.praiseText == null) return;
            if (_praiseLevel != _levelNumber) { _praiseLevel = _levelNumber; _combo = 0; _servesThisLevel = 0; _lastServeAt = -99f; }
            bool quick = Time.time - _lastServeAt < ComboWindow;
            _lastServeAt = Time.time;
            _combo = quick ? _combo + 1 : 0;
            int tier = quick ? Mathf.Min(_combo, PraiseSteps - 1) : 0;   // a slow serve starts the ladder again
            _servesThisLevel++;
            int word = tier * 2 + (_praiseAlt[tier]++ & 1);               // the two words of a step take turns

            var t = c.praiseText;
            t.text = PraiseWords[word];
            t.colorGradient = new TMPro.VertexGradient(PraiseTop[tier], PraiseTop[tier], PraiseBottom[tier], PraiseBottom[tier]);
            // keep the whole word on screen (edge columns): shift it toward the middle
            float k = Mathf.Max(.01f, c.plate.localScale.x);
            float half = t.GetPreferredValues(t.text).x * .5f * k + 24f;
            float px = c.plate.anchoredPosition.x, limit = 540f - half;
            float dx = Mathf.Clamp(px, -limit, limit) - px;
            c.plate.SetAsLastSibling();
            c.praise.gameObject.SetActive(true);
            StartCoroutine(PraiseAnim(c, new Vector2(dx / k, CustomerView.PraiseY)));
            if (praiseVoiceOn && art.praiseVoice != null && word < art.praiseVoice.Length && art.praiseVoice[word] != null)
                audioManager.Play(art.praiseVoice[word], .95f, 1f);
            if (c.plus != null) c.plus.gameObject.SetActive(false);   // no "+10": those coins were never paid (the level reward is)
        }

        /// <summary>The word pops up over the plate, drifts up and fades; sparkles twinkle out from it.</summary>
        IEnumerator PraiseAnim(CustomerView c, Vector2 home)
        {
            var rt = c.praise; var cg = c.praiseText;
            var sp = c.praiseStars ?? new UnityEngine.UI.Image[0];
            for (int i = 0; i < sp.Length; i++) sp[i].rectTransform.localScale = Vector3.zero;
            const float dur = 1.35f;
            yield return Tween.Run(dur, u =>
            {
                float pop = u < .22f ? Ease.OutBack(u / .22f, 2.2f) : 1f;
                rt.localScale = new Vector3(pop, pop, 1f);
                rt.anchoredPosition = home + new Vector2(0f, Ease.OutCubic(u) * 40f);
                cg.alpha = u < .72f ? 1f : 1f - (u - .72f) / .28f;
                for (int i = 0; i < sp.Length; i++)
                {
                    var p = CustomerView.PraiseSparkles[i];
                    float st = .08f + i * .05f, v = Mathf.Clamp01((u - st) / .6f);
                    float s = Mathf.Sin(v * Mathf.PI);
                    var srt = sp[i].rectTransform;
                    srt.localScale = new Vector3(s, s, 1f);
                    srt.anchoredPosition = new Vector2(p.x, p.y) * (1f + v * .35f);
                    srt.localEulerAngles = new Vector3(0f, 0f, v * 90f);
                }
            });
            rt.gameObject.SetActive(false);
            cg.alpha = 1f;
        }

        /// <summary>Coins shown on the plate per served order (the level reward is still paid on the win screen).</summary>
        const int ServeCoins = 10;

        /// <summary>The customer leaves with their food: plate cleared, sticker gone.</summary>
        void ClearPlate(CustomerView c)
        {
            if (c == null || c.plate == null) return;
            if (c.plateFood != null) c.plateFood.gameObject.SetActive(false);
            if (c.plateRing != null) c.plateRing.gameObject.SetActive(false);
            c.plateServed = false;   // plateK stays as it is: the leaving plate stays hidden until BindCustomers re-binds the slot
            if (c.praise != null) c.praise.gameObject.SetActive(false);
            if (c.plus != null) c.plus.gameObject.SetActive(false);
        }
    }
}
