using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GrillSort
{
    /// <summary>
    /// Living customers + the cooking moment (2026-11-23, review: "the customers never react", "use the cooking stages").
    /// Every person has three faces drawn as one picture (CustomersPeople_v3: waiting, delighted, impatient) and a small
    /// emote that pops above the head. Only sprites are swapped and existing objects tweened; nothing is created.
    /// </summary>
    public sealed partial class GameController
    {
        public enum Mood { Wait, Happy, Angry }

        // Moods are STICKY (user 2026-11-23: "when the expression changes it should not go back to normal, only when they
        // get their item, and it should follow the time consumed"):
        //  - every customer has a clock from the moment their order appears (not reset by progress);
        //  - normal face -> happy once their tray gets their food (stays happy) -> impatient after patienceSeconds
        //    (stays impatient, with a sweat / anger pop every impatientNagSeconds);
        //  - a wrong drop on their tray or running out of moves makes them impatient at once (stays);
        //  - only being served changes it again (they cheer and leave; the next person starts normal).
        // The state lives by customer id (VisTray.who), so it survives the row re-binding after every serve.

        [Header("Customers")]
        [Tooltip("Seconds after their order appears before a customer turns impatient (the clock is stopped on tutorial levels and while a popup / the Home screen is up)")]
        public float patienceSeconds = 40f;
        [Tooltip("The first customers of a level start their clock this many seconds apart, so they don't all turn at once")]
        public float patienceStagger = 6f;
        [Tooltip("An impatient customer pops a sweat / anger emote this often")]
        public float impatientNagSeconds = 14f;

        sealed class CustomerMood { public Mood mood; public float waited, nag; }
        readonly System.Collections.Generic.Dictionary<int, CustomerMood> _moods = new System.Collections.Generic.Dictionary<int, CustomerMood>();
        int _lastCustomer;

        /// <summary>A new person in the line (their clock starts at <paramref name="clock"/>, negative = a head start).</summary>
        int NewCustomer(float clock)
        {
            int id = ++_lastCustomer;
            _moods[id] = new CustomerMood { mood = Mood.Wait, waited = clock };
            return id;
        }

        CustomerMood MoodOf(CustomerView c)
        {
            if (!_moods.TryGetValue(c.who, out var m)) { m = new CustomerMood(); _moods[c.who] = m; }
            return m;
        }

        /// <summary>Changes the face and remembers it (it stays until they're served).</summary>
        void Feel(CustomerView c, Mood m)
        {
            MoodOf(c).mood = m;
            if (!c.anim) SetMood(c, m);
        }

        void SetMood(CustomerView c, Mood m)
        {
            var set = m == Mood.Happy ? art.customersHappy : m == Mood.Angry ? art.customersAngry : art.customers;
            if (set == null || set.Length == 0) set = art.customers;
            bool rig = c.head != null && art.customerHeads != null && art.customerHeads.Length > 0;
            if (!rig)
            {
                c.animal.sprite = set[c.face % set.Length];
                if (c.head != null) c.head.gameObject.SetActive(false);
                if (c.eyes != null) c.eyes.gameObject.SetActive(false);
                return;
            }
            // cut-out rig (Aaron 2026-12-07): body + head layers, the head turns round its neck pivot (CustomersLive)
            int f = c.face % art.customerHeads.Length;
            c.animal.sprite = art.customerBodies[f % art.customerBodies.Length];
            c.head.sprite = art.customerHeads[f];
            c.head.gameObject.SetActive(true);
            var p = art.customerNecks[f % art.customerNecks.Length];
            var hr = c.head.rectTransform;
            hr.pivot = p;
            hr.anchoredPosition = (p - new Vector2(.5f, .5f)) * CustomerView.BodySize;
            // blink overlay: this person's eye rect on the head (512 sprite px, y from the top -> head px from the bottom-left)
            if (c.eyes != null)
            {
                bool blinks = art.customerBlinkRects != null && art.customerBlinkRects.Length > 0;
                c.eyes.gameObject.SetActive(false);
                c.blinkT = -1f;
                if (blinks)
                {
                    var r = art.customerBlinkRects[f % art.customerBlinkRects.Length];
                    float k = CustomerView.BodySize / 512f;
                    var er = c.eyes.rectTransform;
                    er.anchorMin = er.anchorMax = Vector2.zero;
                    er.pivot = new Vector2(.5f, .5f);
                    er.sizeDelta = new Vector2(r.z, r.w) * k;
                    er.anchoredPosition = new Vector2(r.x + r.z * .5f, 512f - r.y - r.w * .5f) * k;
                }
            }
        }

        // Blinks (user 2026-12-08, own art with 3 blink frames; like Foodie Fever's customers): every few seconds, each
        // person on their own clock, sometimes twice in a row. The lids close fast and open a bit slower.
        static readonly int[] BlinkFrames = { 0, 1, 2, 2, 1, 0 };   // half shut, nearly shut, shut, shut, nearly, half
        const float BlinkFrameTime = .035f;

        /// <summary>Eyes shut in a happy squint for a moment (heart / yummy).</summary>
        static void Squint(CustomerView c, float seconds) { c.squint = Mathf.Max(c.squint, seconds); }

        void AnimateBlink(CustomerView c, float dt)
        {
            if (c.eyes == null || art.customerBlinks == null || art.customerBlinks.Length == 0) return;
            int f = c.face % art.customerHeads.Length;
            Sprite show = null;
            if (c.squint > 0f)
            {
                c.squint -= dt;
                show = art.customerBlinks[f * 3 + 2];
                c.blinkT = -1f;
                c.nextBlink = Mathf.Max(c.nextBlink, .4f);
            }
            else if (c.blinkT >= 0f)
            {
                c.blinkT += dt;
                int i = (int)(c.blinkT / BlinkFrameTime);
                if (i < BlinkFrames.Length) show = art.customerBlinks[f * 3 + BlinkFrames[i]];
                else
                {
                    c.blinkT = -1f;
                    if (c.blinksLeft > 0) { c.blinksLeft--; c.nextBlink = .12f; }
                    else c.nextBlink = Random.Range(2.2f, 5.5f);
                }
            }
            else
            {
                c.nextBlink -= dt;
                if (c.nextBlink <= 0f) { c.blinkT = 0f; c.blinksLeft = Random.value < .18f ? 1 : 0; show = art.customerBlinks[f * 3]; }
            }
            if (show != null) { c.eyes.sprite = show; if (!c.eyes.gameObject.activeSelf) c.eyes.gameObject.SetActive(true); }
            else if (c.eyes.gameObject.activeSelf) c.eyes.gameObject.SetActive(false);
        }

        /// <summary>Head motion: a decaying wiggle round the neck (amplitude in degrees, frequency in Hz).</summary>
        static void KickHead(CustomerView c, float degrees, float hz)
        {
            if (c.head == null) return;
            c.headKick = degrees; c.headKickFreq = hz; c.headKickT = 0f;
        }

        /// <summary>
        /// Cut-out rig idle (Aaron 2026-12-07: "simple movement"): the head sways and nods a little round the neck, the
        /// bust leans gently, each person out of step with the others; kicks add a happy wiggle or an impatient shake.
        /// </summary>
        void AnimateRig(CustomerView c, int i, float t, float dt)
        {
            if (c.head == null || !c.head.gameObject.activeSelf) return;
            c.headKickT += dt;
            float kick = c.headKickT < 2f ? c.headKick * Mathf.Exp(-c.headKickT * 3.2f) * Mathf.Sin(c.headKickT * c.headKickFreq * Mathf.PI * 2f) : 0f;
            float sway = Mathf.Sin(t * 1.1f + i * 2.1f) * 2.2f + Mathf.Sin(t * 2.6f + i * .7f) * .6f;
            var hr = c.head.rectTransform;
            hr.localRotation = Quaternion.Euler(0f, 0f, sway + kick);
            float nod = Mathf.Max(0f, Mathf.Sin(t * .9f + i * 1.9f)) * 1.4f;   // a small nod now and then
            var p = hr.pivot;
            hr.anchoredPosition = (p - new Vector2(.5f, .5f)) * CustomerView.BodySize + new Vector2(0f, -nod);
            c.body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * .75f + i * 1.3f) * .8f);
            AnimateBlink(c, dt);
        }

        void ShowEmote(CustomerView c, Sprite s, float hold)
        {
            if (c.emote == null || s == null) return;
            StartCoroutine(EmoteAnim(c.emote, s, hold));
        }

        IEnumerator EmoteAnim(Image e, Sprite s, float hold)
        {
            var rt = e.rectTransform;
            // the head reacts: a happy wiggle with a heart / yummy, a quick shake when impatient or cross
            var cv = e.GetComponentInParent<CustomerView>();
            if (cv != null) { if (s == art.emoteHeart || s == art.emoteYummy) { KickHead(cv, 7f, 2.6f); Squint(cv, s == art.emoteHeart ? .9f : .5f); } else KickHead(cv, 4.5f, 7f); }
            e.sprite = s;
            e.gameObject.SetActive(true);
            GrillView.SetAlpha(e, 1f);
            rt.anchoredPosition = CustomerView.EmotePos;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.zero;
            yield return Tween.Scale(rt, Vector3.one, .28f, t => Ease.OutBack(t, 2.4f));
            float t0 = 0f;
            while (t0 < hold)
            {
                if (!e.gameObject.activeSelf) yield break;   // faded out early (the customer left, EmoteDrift)
                t0 += Time.deltaTime;
                rt.anchoredPosition = CustomerView.EmotePos + new Vector2(0f, Mathf.Min(1f, t0 / hold) * 14f);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t0 * 9f) * 8f * Mathf.Max(0f, 1f - t0 / hold));
                yield return null;
            }
            yield return Tween.Run(.2f, k => { GrillView.SetAlpha(e, 1f - k); rt.localScale = Vector3.one * (1f + k * .2f); });
            e.gameObject.SetActive(false);
        }

        /// <summary>A wrong drop on someone's tray: they turn impatient (and stay so) and an anger mark pops.</summary>
        void Annoy(int tray)
        {
            var c = CustomerForTray(tray);
            if (c == null || c.busy || c.anim) return;
            Feel(c, Mood.Angry);
            MoodOf(c).nag = 0f;
            ShowEmote(c, art.emoteAngry, .7f);
        }

        /// <summary>
        /// Their tray got closer to the order (only their food on it): happy (stays) unless they're already impatient;
        /// one piece to go = a yummy pop either way.
        /// </summary>
        void Progress(int tray)
        {
            var c = CustomerForTray(tray);
            if (c == null || c.busy || c.anim || c.food < 0) return;
            int n = _board.Count(tray);
            if (n < 2) return;
            for (int i = 0; i < n; i++) if (_board.Get(tray, i) != c.food) return;
            if (MoodOf(c).mood != Mood.Angry) Feel(c, Mood.Happy);
            if (n == _board.Pieces - 1) ShowEmote(c, art.emoteYummy, .8f);
        }

        /// <summary>A customer's tray is full of ONE food, but not the one they ordered (wrapped food doesn't count: the
        /// player can't see it yet). Trays without a customer are for parking, so they never count.</summary>
        bool WrongOrder(int tray)
        {
            int want = _board.Target(tray), n = _board.Count(tray);
            if (want < 0 || n < _board.Pieces || _board.HasHidden(tray, 0, n)) return false;
            int food = _board.Get(tray, 0);
            if (food == want) return false;
            for (int i = 1; i < n; i++) if (_board.Get(tray, i) != food) return false;
            return true;
        }

        /// <summary>Aaron 2026-12-28: "when a tray is full of the same food but doesn't match the customer above it, nothing
        /// happens": the tray shakes, the customer shakes their head and their order lights up. Their mood stays: the
        /// move is legal and often a useful step.</summary>
        void RejectOrder(int tray)
        {
            if (_serveCo == null) StartCoroutine(Tween.Shake(ui.grills[tray].rect, 14f, .4f));   // (a serve may be about to slide the row)
            audioManager.Play(art.invalid, .5f);
            Haptics.Medium();
            Toast("They ordered something else!", 1.8f);
            var c = CustomerForTray(tray);
            if (c == null || c.busy || c.anim) return;
            KickHead(c, 4.5f, 7f);
            StartCoroutine(OrderGlow(c));
        }

        static readonly Color OrderLit = new Color(1f, .8f, .22f, 1f);

        IEnumerator OrderGlow(CustomerView c)
        {
            int who = c.who;
            float k0 = c.bubbleScale;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                if (c.who != who || c.busy) break;   // served, or someone else stands here now: their bubble is animated elsewhere
                float pulse = Mathf.Abs(Mathf.Sin(t / 1.5f * Mathf.PI * 3f));   // three beats
                GrillView.SetAlpha(c.orderGlow, pulse);
                c.orderCard.color = Color.Lerp(Color.white, OrderLit, pulse);
                c.bubble.localScale = new Vector3(k0 * (1f + pulse * .14f), k0 * (1f + pulse * .14f), 1f);
                yield return null;
            }
            GrillView.SetAlpha(c.orderGlow, 0f);
            c.orderCard.color = Color.white;
            if (c.who == who && !c.busy) c.bubble.localScale = c.BubbleSize;
        }

        /// <summary>Out of moves: every customer turns impatient (and stays so until served).</summary>
        void AllWorried()
        {
            foreach (var c in ui.customers)
            {
                if (!c.gameObject.activeSelf || c.busy) continue;
                if (c.moodCo != null) { StopCoroutine(c.moodCo); c.moodCo = null; }
                Feel(c, Mood.Angry);
                MoodOf(c).nag = 0f;
                ShowEmote(c, art.emoteSweat, 1.2f);
            }
        }

        /// <summary>Every frame: idle breathing (each on its own phase) and each customer's clock.</summary>
        void CustomersLive()
        {
            float t = Time.time, dt = Time.deltaTime;
            bool clock = !_busy && !_won && !_dragging && !Covered && !_autoPlay && !AnyPopupOpen() && _levelNumber > tutorialLevels;
            for (int i = 0; i < ui.customers.Length; i++)
            {
                var c = ui.customers[i];
                if (c.gameObject.activeSelf) AnimateRig(c, i, t, dt);
                if (!c.gameObject.activeSelf || c.busy || c.anim) continue;
                float s = Mathf.Sin(t * 2.1f + i * 1.7f);
                c.body.localScale = new Vector3(1f + s * .012f, 1f - s * .012f, 1f);
                if (!clock || c.food < 0) continue;
                var m = MoodOf(c);
                m.waited += dt;
                if (m.mood != Mood.Angry)
                {
                    if (m.waited < patienceSeconds) continue;
                    Feel(c, Mood.Angry);   // waited too long: impatient from now until served
                    m.nag = 0f;
                    ShowEmote(c, art.emoteSweat, 1.1f);
                    continue;
                }
                m.nag += dt;
                if (m.nag >= impatientNagSeconds)
                {
                    m.nag = 0f;
                    ShowEmote(c, Random.value < .5f ? art.emoteAngry : art.emoteSweat, 1f);
                }
            }
        }

        // ------------------------------------------------------------------ cooking (cookOnComplete)
        /// <summary>
        /// The tray is full and right: the coals flare, the raw pieces puff and turn grilled one after the other with a
        /// sizzle, then the serve continues. Raw art: FoodRaw_v1 (one drawing per food, shaped like its grilled piece).
        /// </summary>
        IEnumerator CookTray(GrillView v, GameArt.FoodArt fa, int pieces)
        {
            yield return new WaitForSeconds(.5f);   // after the completion jiggle (Sizzle) settles
            var hl = v.highlight;
            var hlColor = hl.color;
            hl.color = new Color(1f, .62f, .22f, 0f);   // orange flare from the coals
            StartCoroutine(Tween.Run(.75f, k => GrillView.SetAlpha(hl, Mathf.Sin(k * Mathf.PI) * .85f)));
            audioManager.Play(art.sizzle, .85f, 1.08f);
            Haptics.Light();
            for (int i = pieces - 1; i >= 0; i--)   // bottom piece first, up the skewer
            {
                StartCoroutine(Puff(v.slots[i]));
                StartCoroutine(CookPiece(v, i, fa));
                yield return new WaitForSeconds(.07f);
            }
            yield return new WaitForSeconds(.4f);
            hl.color = hlColor;
            GrillView.SetAlpha(hl, 0f);
        }

        IEnumerator CookPiece(GrillView v, int i, GameArt.FoodArt fa)
        {
            var rt = v.slots[i];
            yield return Tween.Run(.1f, k => rt.localScale = Vector3.one * (1f + k * .14f));
            v.foods[i].sprite = fa.grilled;
            v.foodShadows[i].sprite = fa.shadow;
            yield return Tween.Run(.22f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.14f, 1f, Ease.OutBack(k, 2f)));
            rt.localScale = Vector3.one;
        }
    }
}
