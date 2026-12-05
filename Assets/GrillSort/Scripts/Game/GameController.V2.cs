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
        static readonly string[] BoosterDesc = { "Take back your last move", "Shows the next best move", "Mix up all the food", "Adds an empty tray" };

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
            if (_levelNumber != level || _won) yield break;
            SaveData.SetBoosterSeen(b);
            SaveData.SetBooster(b, Mathf.Max(SaveData.Booster(b), 2));   // the card gives 2 free uses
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
        /// A finished tray: flames burst up behind every piece and flicker, the bamboo fan waves at the side, the
        /// gochujang bottle sweeps down the skewer (each piece pops as the glaze hits it, "Glazed!"), then "Sizzling!".
        /// ~1.05 s; the flames fade as the skewer lifts off.
        /// </summary>
        IEnumerator CookShow(GrillView v, int pieces)
        {
            if (v.cookFlames == null) { yield return new WaitForSeconds(.55f); yield break; }
            float bottom = GrillView.SlotY[Mathf.Max(0, pieces - 1)], topY = GrillView.SlotY[0];
            for (int i = 0; i < pieces && i < v.cookFlames.Length; i++)
            {
                var f = v.cookFlames[i];
                f.gameObject.SetActive(true);
                f.rectTransform.anchoredPosition = new Vector2(0f, GrillView.SlotY[i] - 30f);
                f.rectTransform.localScale = new Vector3(1f, 0f, 1f);
                GrillView.SetAlpha(f, 1f);
            }
            v.cookFan.gameObject.SetActive(true);
            v.cookFan.rectTransform.anchoredPosition = new Vector2(112f, (topY + bottom) * .5f - 60f);
            v.cookBottle.gameObject.SetActive(false);
            audioManager.Play(art.sizzle, .35f, 1.1f);   // softer (user 2026-12-05)
            Haptics.Light();
            const float dur = 1.05f;
            bool[] glazed = new bool[pieces];
            bool glazedWord = false, sizzleWord = false;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                // flames: burst up (back-out), then flicker; fade in the last .2 s
                float up = Ease.OutBack(Mathf.Clamp01(t / .22f), 1.6f);
                float fade = Mathf.Clamp01((dur - t) / .2f);
                for (int i = 0; i < pieces && i < v.cookFlames.Length; i++)
                {
                    float fl = 1f + (Mathf.PerlinNoise(t * 9f, i * 2.3f) - .5f) * .35f;
                    v.cookFlames[i].rectTransform.localScale = new Vector3(1f + (fl - 1f) * .3f, up * fl, 1f);
                    GrillView.SetAlpha(v.cookFlames[i], fade);
                }
                // fan waves at the side
                v.cookFan.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f + Mathf.Sin(t * 22f) * 18f);
                GrillView.SetAlpha(v.cookFan, Mathf.Clamp01(t / .12f) * fade);
                // the bottle sweeps top -> bottom between .22 and .72 s, glazing each piece it passes
                float sw = Mathf.InverseLerp(.22f, .72f, t);
                bool bottleOn = t > .18f && t < .82f;
                v.cookBottle.gameObject.SetActive(bottleOn);
                if (bottleOn)
                {
                    float by = Mathf.Lerp(topY + 70f, bottom - 20f, Ease.InOutCubic(sw));
                    float enter = Mathf.Clamp01((t - .18f) / .1f), leave = Mathf.Clamp01((t - .72f) / .1f);
                    v.cookBottle.rectTransform.anchoredPosition = new Vector2(76f + 120f * (1f - enter) + 120f * leave, by + 40f);
                    for (int i = 0; i < pieces; i++)
                        if (!glazed[i] && by <= GrillView.SlotY[i] + 10f)
                        {
                            glazed[i] = true;
                            StartCoroutine(Puff(v.slots[i]));
                            audioManager.Play(art.pop, .25f, 1.2f + i * .06f);
                        }
                }
                if (!glazedWord && t > .5f) { glazedWord = true; StartCoroutine(PopText(v.glazedWord, .5f)); }
                if (!sizzleWord && t > .72f) { sizzleWord = true; StartCoroutine(PopText(v.sizzleWord, .7f)); Haptics.Medium(); }
                yield return null;
            }
            foreach (var f in v.cookFlames) f.gameObject.SetActive(false);
            v.cookFan.gameObject.SetActive(false);
            v.cookBottle.gameObject.SetActive(false);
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
                ui.queueBodies[k].sprite = art.customers[(_nextAnimal + k) % art.customers.Length];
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
                float ps = StageLayout.PlateScale; c.plate.localScale = new Vector3(ps, ps, 1f);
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

        /// <summary>v2.1 "order on the plate": the order skewer waits faded on the plate inside a dashed ring.</summary>
        void PlateOrder(CustomerView c, GameArt.FoodArt fa, int pieces, float pieceW)
        {
            if (c.plateFood == null || c.plateServed) return;
            LayPlate(c, fa, pieces, pieceW);
            if (c.plateFoodGroup != null) c.plateFoodGroup.alpha = .82f;   // readable: this IS the order now
            if (c.plateRing != null) c.plateRing.gameObject.SetActive(true);
        }

        /// <summary>The order pops onto the plate as the customer steps up.</summary>
        IEnumerator PopPlateOrder(CustomerView c)
        {
            if (c.plateFood == null || c.plateServed || !c.plateFood.gameObject.activeSelf) yield break;
            var rt = c.plateFood.rect; var s = rt.localScale;
            var ring = c.plateRing != null ? c.plateRing.rectTransform : null;
            rt.localScale = Vector3.zero; if (ring != null) ring.localScale = Vector3.zero;
            if (ring != null) StartCoroutine(Tween.Scale(ring, Vector3.one, .25f, t => Ease.OutBack(t)));
            yield return Tween.Scale(rt, s, .3f, t => Ease.OutBack(t, 1.8f));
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
            c.plateServed = false;
            if (c.praise != null) c.praise.gameObject.SetActive(false);
            if (c.plus != null) c.plus.gameObject.SetActive(false);
        }
    }
}
