using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GrillSort
{
    /// <summary>
    /// One grill (= one order tray) + skewer + food slots, fully authored in the scene by the builder. Runtime only
    /// swaps sprites, toggles objects and moves the slot transforms. Input: tap-tap or drag (Sort Streak style).
    /// </summary>
    public sealed class GrillView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int index;
        public RectTransform rect;
        public Image shadow, ember, glow, highlight, grill, skewer;
        /// <summary>Red coal glow bed UNDER the grill (the grill art has the glow cut out) - flickers in GameController. Keep it opaque.</summary>
        public Image coalGlow;
        /// <summary>Embers shimmering over the glow bed: two layers covering different patches, pulsed out of step.</summary>
        public Image coalHotA, coalHotB;
        /// <summary>Smoke wisps, spread along the whole grill.</summary>
        public Image[] smokes;
        public const int SmokeCount = 4;
        public Image[] flames;            // small cartoon flames licking up between the food (flicker in GameController)

        /// <summary>Flame spots (x, y, width) in grill-local design px: in the gaps between food slots, alternating sides.</summary>
        public static readonly Vector3[] FlameSpots =
        {
            new Vector3(-50f, -350f, 40f), new Vector3(48f, -187f, 46f), new Vector3(-46f, -24f, 42f),
            new Vector3(50f, 140f, 46f), new Vector3(-48f, 300f, 40f),
        };
        public RectTransform[] slots;     // bottom -> top
        public Image[] foods;
        public Image[] foodShadows;
        public Image[] steam;
        public Image[] sparkles;
        public Image perfect;
        /// <summary>v2 cook show (Satay Grill juice): flames behind each piece, the fan, the sauce bottle, pop words.</summary>
        public Image[] cookFlames;
        public Image cookFan, cookBottle;
        /// <summary>Cook show v3: rising embers and the sauce stream from the bottle's nozzle.</summary>
        public Image[] cookEmbers;
        public Image cookSauce;
        /// <summary>Cook show v4: the flare glow along the skewer, sizzle rings, and per-piece sear / sauce layers.</summary>
        public Image cookBase;
        public Image[] cookRings, sears, sauces;
        /// <summary>Per piece: CookBackPer tongues behind it (flaring out at its sides) + CookFrontPer in front of its lower half.</summary>
        public const int CookBackPer = 2, CookFrontPer = 5, CookEmberCount = 24;
        public static int CookFlameCount => MaxSlots * (CookBackPer + CookFrontPer);
        public static readonly Vector2 CookFlameSize = new Vector2(58f, 160f);
        public TMPro.TextMeshProUGUI sizzleWord, glazedWord;
        /// <summary>Foil over each food slot: the piece is wrapped ("?") until it becomes the tray's bottom piece.</summary>
        public Image[] foils;
        /// <summary>Locked tray: chains over the tray, a dim layer and a sign showing the food whose order opens it.</summary>
        public RectTransform lockRoot;
        public Image lockChains, lockDim, lockSign, lockFood, lockIcon;
        /// <summary>Countdown tray (iKame curve L20): the number of orders still to serve, shown on the lock sign.</summary>
        public TMPro.TextMeshProUGUI lockCount;
        [NonSerialized] public int lockShown = -1;
        /// <summary>Frozen tray (iKame curve L30): ice over the tray and a sign with the serves left before it melts.</summary>
        public RectTransform iceRoot;
        /// <summary>v4 grid (2026-12-04): customers no longer stand over their tray, so each customer tray wears a round
        /// badge with its customer's face (top-left corner); helper trays have none.</summary>
        public RectTransform badge;
        public Image badgeFace;
        public Image iceSheet, iceSign, iceIcon;
        public TMPro.TextMeshProUGUI iceCount;
        [NonSerialized] public int iceShown;

        /// <summary>
        /// Slot centers in grill-local design px for the current tray size (<see cref="SetCapacity"/>). Sort Streak
        /// style: food hangs from the top, so slot 0 (the fixed end) is at the top and the last piece (the free end,
        /// the one you can drop onto) is at the bottom. 4 slots = the mockup spacing (163); 5-6 share the coal bed.
        /// Always <see cref="MaxSlots"/> long so loops over the authored slots stay in range.
        /// </summary>
        public static float[] SlotY { get; private set; } = Layout(4, out _);
        /// <summary>Slots in use per tray this level.</summary>
        public static int Capacity { get; private set; } = 4;
        /// <summary>Food display scale for the current tray size.</summary>
        public static float FoodScale { get; private set; } = 1f;
        public const int MaxSlots = 6;
        public const float GrillW = 180f, GrillH = 770f, ShadowRatio = 712f / 512f;
        /// <summary>How far the skewer's top end stands above the tray's top edge (grill units): the ring sits on the rim,
        /// outside the grill (Aaron 2026-12-16). 0 = the old skewer, inside the frame.</summary>
        public const float SkewerAbove = 48f;
        public static readonly Vector2 ShadowOffset = new Vector2(8f, -18f);
        const float TopY = 268f, BottomY = -290f;   // span for trays of 5+ slots
        /// <summary>Where the grate starts below the tray's top end / above its bottom end, a piece's visible height at food
        /// scale 1 and the least gap (grill units, unstretched). Measured on the art: tray_wood_fire_dim_front.png
        /// (1540 px tall: grate rows 80..1410) and the alpha bounds of the 18 food sprites (average 133).</summary>
        public static float GrateTop = 40f, GrateBottom = 65f, PieceH = 133f, MinGap = 16f;
        /// <summary>Centre of a full stack in grill units (0 = tray centre; nudge to balance the hook at the top).</summary>
        public static float StackCenterY = 0f;

        /// <summary>
        /// Fit to the screen (user 2026-11-22: with 7 trays everything got small and left a big empty band at the bottom).
        /// VStretch makes every tray taller (art, skewer, slot spacing; the food itself stays round) to use spare height;
        /// FoodBoost makes the food a little bigger inside narrower trays. Set by StageLayout.
        /// </summary>
        public static float VStretch { get; private set; } = 1f;
        public static float FoodBoost { get; private set; } = 1f;
        /// <summary>Overall food size on the trays (GameController.foodSize, user test 2026-11-26).</summary>
        public static float SizeMul = 1f;

        /// <summary>Drawn size of a food on the trays (and when it flies / is served).</summary>
        public static float TrayW(GameArt.FoodArt fa) => fa.width * FoodScale;
        /// <summary>The tallest food's visible height at scale 1 (corn, 150): the food shrinks so that even a tray of the
        /// tallest food keeps MinGap.</summary>
        public const float TallestH = 150f;
        /// <summary>Foil sprite: share of its height that is visible, and how far that part sits above the image centre.</summary>
        const float FoilShare = .863f, FoilLift = .055f;
        /// <summary>Grate top / bottom edge (grill units, stretched) and the gap a partly filled tray uses (set by Layout).</summary>
        public static float GrateTopY { get; private set; }
        public static float GrateBottomY { get; private set; }
        public static float NominalGap { get; private set; }

        public static void SetCapacity(int capacity)
        {
            Capacity = Mathf.Clamp(capacity, 1, MaxSlots);
            SlotY = Layout(Capacity, out float scale);
            FoodScale = scale;
        }

        /// <summary>Returns true when the fit changed (callers then re-apply it to every grill).</summary>
        /// <summary>When above 0, the food scale on every tray (set by StageLayout so the food is exactly the 4-piece levels'
        /// size on screen on every level, user 2026-12-09); 0 = worked out from the tray as before.</summary>
        public static float FixedScale { get; private set; }

        public static bool SetFit(float vstretch, float foodBoost, float fixedScale = 0f)
        {
            if (Mathf.Approximately(vstretch, VStretch) && Mathf.Approximately(foodBoost, FoodBoost) && Mathf.Approximately(fixedScale, FixedScale)) return false;
            VStretch = vstretch; FoodBoost = foodBoost; FixedScale = fixedScale;
            SetCapacity(Capacity);
            return true;
        }

        /// <summary>Food scale Layout gives a tray of <paramref name="capacity"/> pieces at this stretch / boost (no FixedScale).</summary>
        public static float FoodScaleFor(int capacity, float vstretch, float boost, float sizeMul)
        {
            float slotStep = (TopY - BottomY) / (Mathf.Max(5, capacity) - 1);
            float scale = Mathf.Min(1f, slotStep / 138f) * boost * sizeMul;
            if (capacity > 1)
            {
                float len = (GrillH - GrateTop - GrateBottom) * vstretch, ft = TallestH * scale;
                if ((len - capacity * ft) / (capacity + 1) < MinGap) scale *= (len - (capacity + 1) * MinGap) / capacity / ft;
            }
            return scale;
        }

        static float[] Layout(int capacity, out float scale)
        {
            // user 2026-12-07: a grill is never shorter than 5 pieces; a 4-piece tray spreads its pieces over the same span
            // (first and last piece as close to the ends as on a 5-piece grill, "the space at top and bottom is more")
            float span = TopY - BottomY;
            float step = span / Mathf.Max(1, capacity - 1);         // spaces the pieces
            scale = FixedScale > 0f ? FixedScale : FoodScaleFor(capacity, VStretch, FoodBoost, SizeMul);
            // a full tray's stack is centred in the tray (user 2026-11-22: equal gap above the first and below the last
            // piece); food still hangs from the top, slot 0 highest
            float top = StackCenterY + step * (capacity - 1) * .5f;
            var y = new float[MaxSlots];
            for (int i = 0; i < MaxSlots; i++) y[i] = (top - step * i) * VStretch;
            // Aaron 2026-12-09: the end pieces overlapped the tray rim (the trays got shorter, StageLayout.trayStep, but the
            // food kept its size). User: spacing must be EQUAL: the gap under the skewer's ring, between every two pieces
            // and above the bottom rim is one and the same gap (a full tray), and it never drops below MinGap: then the
            // food shrinks instead.
            if (capacity > 1)
            {
                // the grate's top / bottom edge (the tray art's bottom rim is thicker than its top rim)
                float topEnd = (GrillH * .5f - GrateTop) * VStretch, botEnd = -(GrillH * .5f - GrateBottom) * VStretch;
                float len = topEnd - botEnd;
                // (the MinGap shrink is in FoodScaleFor)
                float f = PieceH * scale;                                  // an average piece's visible height
                float gap = (len - capacity * f) / (capacity + 1);
                float hi = topEnd - gap - f * .5f, st = f + gap;
                for (int i = 0; i < MaxSlots; i++) y[i] = hi - st * i;
                GrateTopY = topEnd; GrateBottomY = botEnd; NominalGap = gap;
                // the slots are the average layout; each GrillView nudges its pieces inside their slots (Respace) so the
                // gaps are equal for the real pieces on it
            }
            return y;
        }

        // authored (unstretched) heights / positions, captured the first time the fit is applied
        Graphic[] _tall; float[] _tallH, _tallY; RectTransform[] _moved; float[] _movedY; float _rootH;
        readonly float[] _foodW = new float[MaxSlots];

        /// <summary>Applies <see cref="VStretch"/> / <see cref="FoodScale"/> to this grill's art, effects and food.</summary>
        public void ApplyFit()
        {
            if (_tall == null)
            {
                var t = new System.Collections.Generic.List<Graphic> { shadow, ember, glow, highlight, grill, coalGlow, coalHotA, coalHotB, skewer, lockChains, lockDim, iceSheet };
                t.RemoveAll(g => g == null);
                _tall = t.ToArray();
                _tallH = new float[_tall.Length]; _tallY = new float[_tall.Length];
                for (int i = 0; i < _tall.Length; i++) { _tallH[i] = _tall[i].rectTransform.sizeDelta.y; _tallY[i] = _tall[i].rectTransform.anchoredPosition.y; }
                var m = new System.Collections.Generic.List<RectTransform>();
                foreach (var g in steam) m.Add(g.rectTransform);
                foreach (var g in sparkles) m.Add(g.rectTransform);
                if (perfect != null) m.Add(perfect.rectTransform);
                if (lockSign != null) m.Add(lockSign.rectTransform);
                if (iceSign != null) m.Add(iceSign.rectTransform);
                if (badge != null) m.Add(badge);
                _moved = m.ToArray(); _movedY = new float[_moved.Length];
                for (int i = 0; i < _moved.Length; i++) _movedY[i] = _moved[i].anchoredPosition.y;
                _rootH = rect.sizeDelta.y;
            }
            float k = VStretch;
            for (int i = 0; i < _tall.Length; i++)
            {
                var r = _tall[i].rectTransform;
                r.sizeDelta = new Vector2(r.sizeDelta.x, _tallH[i] * k);
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, _tallY[i] * k);
            }
            for (int i = 0; i < _moved.Length; i++) _moved[i].anchoredPosition = new Vector2(_moved[i].anchoredPosition.x, _movedY[i] * k);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, _rootH * k);
            for (int i = 0; i < slots.Length; i++)
            {
                if (_foodW[i] > 0f && foods[i].enabled)
                {
                    float w = _foodW[i] * FoodScale;
                    foods[i].rectTransform.sizeDelta = new Vector2(w, w);
                    foodShadows[i].rectTransform.sizeDelta = new Vector2(w * ShadowRatio, w * ShadowRatio);
                }
                ResetSlot(i);
            }
            Respace();
        }

        public Action<int, int> onTap;   // (grill, tapped slot index)
        /// <summary>Drag callbacks: (grill, slot under the finger, screen position) / screen position / screen position.</summary>
        public Action<int, int, Vector2> onDragStart;
        public Action<Vector2> onDragMove, onDragEnd;

        public int[] Shown { get; private set; } = new int[0];

        public void OnPointerClick(PointerEventData e)
        {
            if (onTap == null) return;
            onTap(index, SlotAt(e.position, e.pressEventCamera));
        }

        /// <summary>Slot nearest to a screen point (by height).</summary>
        public int SlotAt(Vector2 screen, Camera cam)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, cam, out var local);
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Capacity; i++)
            {
                float d = Mathf.Abs(local.y - SlotY[i]);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public void OnBeginDrag(PointerEventData e) => onDragStart?.Invoke(index, SlotAt(e.pressPosition, e.pressEventCamera), e.position);
        public void OnDrag(PointerEventData e) => onDragMove?.Invoke(e.position);
        public void OnEndDrag(PointerEventData e) => onDragEnd?.Invoke(e.position);

        public void SetFood(int slot, GameArt.FoodArt art, bool raw)
        {
            var img = foods[slot]; var sh = foodShadows[slot];
            if (art == null) { img.enabled = false; sh.enabled = false; SetCook(slot, 0f, 0f, null); return; }
            img.enabled = sh.enabled = true;
            img.color = Color.white;   // see-through after a wrapped piece (SetWrapped)
            SetCook(slot, 0f, 0f, art);
            img.sprite = raw ? art.raw : art.grilled;
            _foodW[slot] = art.width;
            _share[slot] = art.visibleH > 0f ? art.visibleH : .87f;
            sh.sprite = raw && art.shadowRaw != null ? art.shadowRaw : art.shadow;
            float w = _foodW[slot] * FoodScale;
            img.rectTransform.sizeDelta = new Vector2(w, w);
            sh.rectTransform.sizeDelta = new Vector2(w * ShadowRatio, w * ShadowRatio);
            sh.rectTransform.anchoredPosition = ShadowOffset;
            sh.color = Color.white;
            sh.rectTransform.localScale = Vector3.one;
            Respace();
        }

        public void Show(int[] stack, GameArt art, bool raw)
        {
            Shown = stack;
            for (int i = 0; i < slots.Length; i++)
            {
                SetFood(i, i < stack.Length && i < Capacity ? art.foods[stack[i]] : null, raw);
                ResetSlot(i);
            }
            Respace();
        }

        readonly float[] _share = new float[MaxSlots];

        /// <summary>
        /// Fixed spots on every tray (user 2026-12-09: pieces "managing their positions" on every drop felt like a glitch):
        /// a piece always sits in the same place, whatever is above or below it, so nothing on a tray ever moves when food
        /// is added or taken away. The spots are sized for the food this tray's customer ordered (<see cref="cellFood"/>),
        /// so a finished tray has the same gap under the grate's top edge, between every two pieces and above its bottom
        /// edge (Aaron / user 2026-12-09: equal spacing). A tray without a customer uses an average piece. Only the food
        /// (+ shadow, foil) moves inside its slot; slots stay put.
        /// </summary>
        public void Respace()
        {
            int cap = Mathf.Min(Capacity, slots.Length);
            var off = Offsets(cap);
            for (int i = 0; i < slots.Length; i++)
            {
                float o = i < cap ? off[i] : 0f;
                foods[i].rectTransform.anchoredPosition = new Vector2(0f, o);
                foodShadows[i].rectTransform.anchoredPosition = ShadowOffset + new Vector2(0f, o);
                if (foils != null && i < foils.Length)
                    foils[i].rectTransform.anchoredPosition = new Vector2(0f, o - FoilSize.y * FoilLift);
            }
        }

        /// <summary>The food this tray's spots are sized for (its customer's order); null = an average piece.</summary>
        [NonSerialized] public GameArt.FoodArt cellFood;

        /// <summary>Food offset inside each slot: fixed spots for <see cref="cellFood"/>, equal gaps when that food fills the tray.</summary>
        float[] Offsets(int cap)
        {
            float hc = cellFood != null ? cellFood.width * FoodScale * (cellFood.visibleH > 0f ? cellFood.visibleH : .87f) : PieceH * FoodScale;
            float gap = (GrateTopY - GrateBottomY - cap * hc) / (cap + 1);
            var off = new float[cap];
            for (int i = 0; i < cap; i++) off[i] = GrateTopY - gap - hc * .5f - i * (hc + gap) - SlotY[i];
            return off;
        }

        /// <summary>Where (slot-local y, in this grill's rect) a piece landing in slot <paramref name="slot"/> will rest,
        /// so a flying piece lands exactly there instead of jumping on landing.</summary>
        public float LandingY(int slot, GameArt.FoodArt fa)
        {
            int cap = Mathf.Min(Capacity, slots.Length);
            if (slot < 0 || slot >= cap) return slot >= 0 && slot < SlotY.Length ? SlotY[slot] : 0f;
            return SlotY[slot] + Offsets(cap)[slot];
        }

        public void ResetSlot(int i)
        {
            slots[i].anchoredPosition = new Vector2(0f, SlotY[i]);
            slots[i].localScale = Vector3.one;
            slots[i].localRotation = Quaternion.identity;
        }

        /// <summary>Cook show layers on piece i (0 = raw look, 1 = fully seared / sauced); a food also swaps their sprites.</summary>
        public void SetCook(int i, float sear, float sauce, GameArt.FoodArt art = null)
        {
            if (sears == null || i >= sears.Length || sears[i] == null) return;
            if (art != null) { sears[i].sprite = art.sear; sauces[i].sprite = art.sauce; }
            SetAlpha(sears[i], sears[i].sprite != null ? sear : 0f);
            SetAlpha(sauces[i], sauces[i].sprite != null ? sauce : 0f);
        }

        public void HideSlot(int i)
        {
            foods[i].enabled = false; foodShadows[i].enabled = false;
            SetCook(i, 0f, 0f);   // children of the food image: hiding the image alone would leave them showing
            if (foils != null && i < foils.Length) foils[i].gameObject.SetActive(false);
        }

        /// <summary>Shows the foil on every wrapped slot (hid[i] = piece i is wrapped).</summary>
        public void SetFoils(bool[] hid)
        {
            if (foils == null) return;
            for (int i = 0; i < foils.Length; i++)
                SetWrapped(i, hid != null && i < hid.Length && hid[i] && foods[i].enabled);
        }

        /// <summary>
        /// Every foil has the same size, whatever is inside (a foil sized to its piece showed the food's edges and gave
        /// away how wide the food was).
        /// </summary>
        public static Vector2 FoilSize => Vector2.one * FoilFoodWidth * FoodScale * 1.12f;
        public const float FoilFoodWidth = 160f;

        /// <summary>
        /// Wraps / unwraps slot <paramref name="i"/>. A wrapped piece is not drawn at all under its foil, shadow included
        /// (Aaron 2026-11-27: "the hidden visual doesn't fully cover the items underneath ... remove the items below
        /// entirely").
        /// </summary>
        public void SetWrapped(int i, bool on)
        {
            if (foils == null || i >= foils.Length) return;
            var f = foils[i];
            f.gameObject.SetActive(on);
            SetAlpha(foods[i], on ? 0f : 1f);
            SetAlpha(foodShadows[i], on ? 0f : 1f);
            if (on)
            {
                f.rectTransform.sizeDelta = FoilSize;
                f.rectTransform.localScale = Vector3.one;
                f.color = Color.white;
            }
            Respace();
        }

        /// <summary>Shows the lock for a Board lock code: chains + a sign with the food that opens it (code &gt;= 0) or
        /// the number of orders still to serve (countdown, code &lt;= -2); hides it for -1.</summary>
        public void SetLock(int code, GameArt art)
        {
            lockShown = code;
            if (lockRoot == null) return;
            lockRoot.gameObject.SetActive(code != -1);
            if (code == -1) return;
            lockRoot.localScale = Vector3.one;
            lockRoot.anchoredPosition = Vector2.zero;
            foreach (var g in new Graphic[] { lockChains, lockDim, lockSign, lockFood, lockIcon, lockCount }) if (g != null) { var c = g.color; c.a = 1f; g.color = c; }   // the v3 glass carries its own alpha
            bool countdown = code <= -2;
            if (lockFood != null) { lockFood.gameObject.SetActive(!countdown); if (!countdown) lockFood.sprite = art.foods[code].grilled; }
            if (lockCount != null) { lockCount.gameObject.SetActive(countdown); if (countdown) lockCount.text = Board.CountdownOf(code).ToString(); }
        }

        /// <summary>Shows the ice for <paramref name="serves"/> serves left, or hides it (0).</summary>
        public void SetIce(int serves)
        {
            iceShown = serves;
            if (iceRoot == null) return;
            iceRoot.gameObject.SetActive(serves > 0);
            if (serves <= 0) return;
            iceRoot.localScale = Vector3.one;
            iceRoot.anchoredPosition = Vector2.zero;
            foreach (var g in new Graphic[] { iceSheet, iceSign, iceIcon, iceCount }) if (g != null) { var c = g.color; c.a = g == iceSheet ? .78f : 1f; g.color = c; }
            if (iceCount != null) iceCount.text = serves.ToString();
        }

        /// <summary>Helper tray (no customer, just for space): steel frame.</summary>
        [NonSerialized] public bool helper;

        public void SetLit(bool lit, GameArt art)
        {
            bool hot = lit && !(helper && art.grillHelper != null);
            grill.sprite = art.TraySprite(lit, helper);
            if (coalGlow != null) coalGlow.sprite = hot ? art.grillGlow : art.grillDarkGlow;
            if (coalHotA != null) coalHotA.sprite = hot ? art.grillHotA : art.grillDarkHotA;
            if (coalHotB != null) coalHotB.sprite = hot ? art.grillHotB : art.grillDarkHotB;
        }

        public void ResetFx()
        {
            SetAlpha(glow, 0f); SetAlpha(highlight, 0f);
            foreach (var s in steam) s.gameObject.SetActive(false);
            foreach (var s in sparkles) s.gameObject.SetActive(false);
            perfect.gameObject.SetActive(false);
            if (cookFlames != null) foreach (var f in cookFlames) f.gameObject.SetActive(false);
            foreach (var g in new Component[] { cookFan, cookBottle, cookSauce, sizzleWord, glazedWord }) if (g != null) g.gameObject.SetActive(false);
            if (cookEmbers != null) foreach (var e in cookEmbers) e.gameObject.SetActive(false);
            if (cookRings != null) foreach (var e in cookRings) e.gameObject.SetActive(false);
            if (cookBase != null) cookBase.gameObject.SetActive(false);
            if (smokes != null) foreach (var s in smokes) s.gameObject.SetActive(false);
            if (skewer != null) skewer.enabled = true;   // hidden while a served skewer flies off (ServeSkewer)
            for (int i = 0; i < slots.Length; i++) ResetSlot(i);
        }

        public static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }
    }
}
