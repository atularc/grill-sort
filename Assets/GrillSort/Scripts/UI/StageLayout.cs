using UnityEngine;

namespace GrillSort
{
    /// <summary>
    /// Lays out the authored scene for any screen shape (no objects are created):
    /// background + front layer cover-fit from the top, customers sit on the counter line,
    /// and the grills are arranged and scaled to fit between the counter and the booster bar.
    /// Design units = px of the 1080x1920 mockup.
    /// </summary>
    [ExecuteAlways]
    public sealed class StageLayout : MonoBehaviour
    {
        public RectTransform world;        // full-screen container (not safe-area)
        public RectTransform background;   // 1024x1536 source
        public RectTransform front;        // same rect as background
        public RectTransform customers;    // counter-line anchor (behind the front layer)
        public RectTransform counterOverlay; // counter-line anchor in front of everything (tips)
        public RectTransform grills;       // grill container
        public RectTransform[] grillSlots; // all authored grills
        public RectTransform[] customerSlots; // customer i stands above grill customerTrays[i]
        /// <summary>Tray under each customer (helper trays have no customer).</summary>
        public int[] customerTrays = { 0, 1, 2, 3, 4 };
        /// <summary>Customers in play (the first N grills are order trays; an extra tray has no customer).</summary>
        public int activeCustomers = 4;
        public RectTransform safeArea;
        // ---- top band (user 2026-12-14, 1080x2340: "too much space ... get the counter a little low and at the top
        // introduce something"). On a tall phone the frame zoom stops at maxZoom and the leftover height used to sit as
        // empty board around the trays. Now the background, people and counter come DOWN by that leftover (same size), the
        // strip uncovered above the background shows backgroundTop (the theme's art continued upward), and the band
        // between the HUD and the order bubbles holds a hanging sign + string lights (hidden where it is too short).
        [Tooltip("The theme's background continued upward (shown above the background when the stage comes down)")] public RectTransform backgroundTop;
        [Tooltip("Hanging sign + string lights between the HUD and the order bubbles")] public RectTransform topBand;
        [Tooltip("The sign inside the top band (scaled to fit the band)")] public RectTransform topSign;
        [Tooltip("The sign's two ropes, run up to the light wire (user 2026-12-14: the sign hung in the air)")] public RectTransform[] topRopes;
        [Tooltip("A knot on the wire where each rope is tied")] public RectTransform[] topKnots;
        [Tooltip("The HUD bar the sign's ropes run up behind (empty = SafeArea/OrdersBar)")] public RectTransform topRopeAnchor;
        [Tooltip("Height of backgroundTop in source px (0 = the theme has none: the stage never comes down); set from the theme")] public float topExtension;
        [Tooltip("Least band height (screen px) that shows the sign and lights")] public float minTopBand = 280f;
        /// <summary>Design height of the sign (screen px at scale 1).</summary>
        public const float TopSignH = 297f;
        /// <summary>Room the string lights take at the band's top (screen px).</summary>
        public const float TopLightsH = 130f;
        /// <summary>Largest sign scale (user 2026-12-14: 1.2, .9 and .75 were all still too big).</summary>
        public const float TopSignMax = .62f;
        /// <summary>The light wire (wire_lights.png 1664x384, local AI; user 2026-12-14: few bulbs, the wire runs into both
        /// screen corners, nothing hangs on air): full width, its top TopLightsY under the band top.</summary>
        public const float TopWireW = 1080f, TopLightsY = 4f;
        public const float TopWireH = TopWireW * 384f / 1664f;
        // depth of the wire's upper strand under the image top, as a share of its height, across the image (measured)
        static readonly float[] WireF = { 0f, .05f, .3f, .4f, .45f, .55f, .6f, .7f, .95f, 1f };
        static readonly float[] WireD = { 0f, .091f, .396f, .453f, .469f, .464f, .448f, .388f, .078f, 0f };
        static float WireAt(float f)
        {
            f = Mathf.Clamp01(f);
            for (int i = 1; i < WireF.Length; i++)
                if (f <= WireF[i]) return Mathf.Lerp(WireD[i - 1], WireD[i], (f - WireF[i - 1]) / (WireF[i] - WireF[i - 1]));
            return 0f;
        }
        /// <summary>Sign units a rope reaches into the sign's own rope (bottom).</summary>
        public const float TopRopeOverlap = 14f;
        /// <summary>Sign units of rope between the wire and the sign's own rope tops (user 2026-12-14: "board rope short").</summary>
        public const float TopRopeShow = 50f;
        /// <summary>Sign units: x of each rope from the sign centre (sign.png ropes at 18.6% / 81.4% of 1048 px), and the
        /// rope tops (sign.png row 4 of 598) from the sign centre.</summary>
        public const float TopRopeX = 158f, TopRopeTop = 141.4f;   // sign_chalk.png: brass rope caps at x 345 / 919 of 945, row 6 of 526
        /// <summary>Least screen px between the sign and the HUD above / the order bubbles below.</summary>
        public const float TopSignGap = 24f;
        /// <summary>Row of background.png (source px) where the ropes meet the awning cloth (its scallops end at ~46).</summary>
        public const float TopAwningRow = 30f;
        /// <summary>How far the stage came down this layout (screen px).</summary>
        public float StageDrop { get; private set; }

        [Tooltip("Counter top in px of the 1024x1536 source")] public float counterTop = 528f;
        [Tooltip("Bottom of the counter front (curtain) in px of the 1024x1536 source; 0 = use the old fixed gap")] public float counterBottom = 0f;
        public int activeGrills = 5;

        public const float GrillSpacing = 200f, GrillHeight = 770f, RowGap = 90f;   // (GrillSpacing / RowGap: old one-row layout)
        /// <summary>Column spacing in use (tighter with many trays, like Sort Streak's frameless ropes).</summary>
        public static float Spacing { get; private set; } = GrillSpacing;
        [Tooltip("Most a tray may be stretched taller to use spare screen height (1 = never). User 2026-11-22: keep the trays their normal length")] public float maxStretch = 1f;
        [Tooltip("Food size boost when there are more than 5 trays")] public float manyTraysFoodBoost = 1.08f;
        /// <summary>Width a customer + order bubble needs at scale 1 (design px).</summary>
        const float CustomerWidth = 250f;
        // v2 (2026-12-04): banner ad strip (200) + the booster discs above it (centre 110 over the strip, 156 tall) + a gap
        const float BoosterReserve = 400f;
        const float BoardGap = 202f;         // design px between counter top and grill top (mockup), when counterBottom is 0
        const float CurtainGap = 14f;        // design px between the bottom of the (compact) curtain and the grill top

        Vector2 _lastSize; int _lastActive = -1, _lastCustomers = -1; float _lastCounter, _lastExt = -1f; Rect _lastSafe; bool _dirty;
        public void MarkDirty() => _dirty = true;

        public float StageScale { get; private set; } = 1.25f;
        /// <summary>Customer scale in use (set by Apply).</summary>
        public float CustomerScale { get; private set; } = .64f;

        /// <summary>Vertical tray scale for a tray of <paramref name="cap"/> pieces: slot spacing = trayStep.</summary>
        public float TrayK(int cap)
        {
            float baseStep = 558f / (Mathf.Max(5, cap) - 1);   // GrillView.Layout: never shorter than 5 pieces
            float k = trayStep / baseStep;
            // user 2026-12-09: the food on 5- and 6-piece trays shrank (23% / 18%) to keep GrillView.Layout's MinGap on a
            // tray only as tall as trayStep allows. A tray of 5+ pieces is now as tall as its pieces need at the 4-piece
            // levels' food size (foodWidth), even the tallest food (corn), with MinGap above, between and below them.
            if (cap >= 5)
            {
                float s = foodWidth / 138f;                                   // GrillView.Layout's food scale before any shrink
                float len = cap * GrillView.TallestH * s + (cap + 1) * GrillView.MinGap + 1f;
                k = Mathf.Max(k, len / (GrillView.GrillH - GrillView.GrateTop - GrillView.GrateBottom));
            }
            return k;
        }

        /// <summary>Food size factor for a tray of <paramref name="cap"/>: every tray shows the food at foodWidth (the 6-piece
        /// Level 42 look the user picked), with trayStep between pieces.</summary>
        public float FoodFit(int cap)
        {
            float baseStep = 558f / (Mathf.Max(5, cap) - 1);
            float w0 = 138f * Mathf.Min(1f, baseStep / 138f) * GrillView.SizeMul;   // GrillView.Layout's food width
            // not capped at 1: a 6-piece tray's base food is smaller (111.6 < 116) and must grow to the same size
            return foodWidth / Mathf.Max(1f, w0);
        }

        /// <summary>Background + front layer at scale s (anchored to the top), customers and counter overlay on the counter line.</summary>
        void PlaceBackground(float s, float widthScale, float drop = 0f)
        {
            StageScale = s;
            StageDrop = drop;
            foreach (var rt in new[] { background, front })
            {
                if (rt == null) continue;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f);
                rt.pivot = new Vector2(.5f, 1f);
                rt.sizeDelta = new Vector2(1024f * s, 1536f * s);
                rt.anchoredPosition = new Vector2(0f, -drop);
            }
            if (backgroundTop != null)
            {
                bool on = drop > 0f && topExtension > 0f;
                if (backgroundTop.gameObject.activeSelf != on) backgroundTop.gameObject.SetActive(on);
                backgroundTop.anchorMin = backgroundTop.anchorMax = new Vector2(.5f, 1f);
                backgroundTop.pivot = new Vector2(.5f, 0f);
                backgroundTop.sizeDelta = new Vector2(1024f * s, Mathf.Max(1f, topExtension) * s);
                backgroundTop.anchoredPosition = new Vector2(0f, -drop);
            }
            float counterY = counterTop * s + drop;
            float cs = Mathf.Min(s, widthScale) / 1.25f;
            foreach (var rt in new[] { customers, counterOverlay })
            {
                if (rt == null) continue;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -counterY);
                rt.localScale = new Vector3(cs, cs, 1f);
            }
        }

        /// <summary>The sign hangs in the band between the HUD and the order bubbles, centred with at least TopSignGap
        /// above and below; its two ropes run up to the awning cloth (user 2026-12-14: no lights, the board hangs from
        /// the awning). Too short a band = hidden.</summary>
        void PlaceTopBand(float W, float safeTop, float bubbleTop, float awningY)
        {
            if (topBand == null) return;
            float bandTop = safeTop + hudReserve - 14f;
            float h = bubbleTop - bandTop;
            bool on = oneRow && h >= minTopBand;
            if (topBand.gameObject.activeSelf != on) topBand.gameObject.SetActive(on);
            if (!on) return;
            topBand.anchorMin = topBand.anchorMax = new Vector2(.5f, 1f);
            topBand.pivot = new Vector2(.5f, 1f);
            topBand.sizeDelta = new Vector2(W, h);
            topBand.anchoredPosition = new Vector2(0f, -bandTop);
            // the light wire and its knots are kept in the scene, only hidden (user: don't delete them)
            var lights = topBand.Find("Lights");
            if (lights != null && lights.gameObject.activeSelf) lights.gameObject.SetActive(false);
            if (topKnots != null) foreach (var kn in topKnots) if (kn != null && kn.gameObject.activeSelf) kn.gameObject.SetActive(false);
            if (topSign == null) return;
            float k = Mathf.Clamp((h - 2f * TopSignGap) / TopSignH, .5f, TopSignMax);
            topSign.localScale = new Vector3(k, k, 1f);
            // the ropes run up behind the HUD's level bar (user 2026-12-14: "make the rope behind this level bar") and
            // are short ("make it short"); never closer than TopSignGap to the bubbles. No bar = up to the awning.
            if (topRopeAnchor == null && safeArea != null) topRopeAnchor = safeArea.Find("OrdersBar") as RectTransform;
            float awning, ropeTop;
            if (topRopeAnchor != null && topRopeAnchor.gameObject.activeInHierarchy)
            {
                float barY = topBand.InverseTransformPoint(topRopeAnchor.TransformPoint(topRopeAnchor.rect.center)).y;
                float half = topRopeAnchor.rect.height * .5f;
                awning = barY + half;                                           // up to the bar's top edge: no gap shows
                ropeTop = barY - half - TopRopeShow * k;
            }
            else
            {
                awning = bandTop - awningY;                                     // band coords (up = positive)
                ropeTop = Mathf.Min(awning - TopRopeShow * k, -8f);
            }
            float y = ropeTop - TopRopeTop * k;
            y = Mathf.Max(y, -h + TopSignGap + TopSignH * k * .5f);
            ropeTop = y + TopRopeTop * k;
            topSign.anchoredPosition = new Vector2(0f, y);
            for (int i = 0; topRopes != null && i < topRopes.Length; i++)
                if (topRopes[i] != null)
                {
                    if (!topRopes[i].gameObject.activeSelf) topRopes[i].gameObject.SetActive(true);
                    topRopes[i].anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * TopRopeX, TopRopeTop - TopRopeOverlap);
                    topRopes[i].sizeDelta = new Vector2(topRopes[i].sizeDelta.x, Mathf.Max(0f, (awning - ropeTop) / k) + TopRopeOverlap);
                }
        }

        // ---- v4 grid (user 2026-12-04 sketch: customers on top, trays in 2 rows of 3, boosters at the bottom) ----
        // At most 3 trays a row: 2 | 3 | 2+2 | 3+2 | 3+3 (max 6 trays, Extra tray included). Customers stand in one row
        // at the top (not over their trays); each customer tray wears its customer's face badge.
        // Sizes follow Foodie Fever (Aaron 2026-12-04: "the food looks much bigger than the characters"): a food piece is
        // ~0.8x a customer's head (heads ~16% of the screen width, food <= ~12-13%), see GridFoodMax.
        public const int GridCols = 3;
        /// <summary>Screen-design px between tray centres in a row.</summary>
        public const float CellW = 330f;
        /// <summary>Screen-design px between the two rows.</summary>
        public const float GridRowGap = 44f;
        /// <summary>Largest tray scale. Foodie Fever (frame-measured): heads ~16.5% of the screen width, food ~14% (0.85x a
        /// head). Two rows of 4-5 pieces cap our food near 11-12% on a 19.5:9 phone, so heads are made smaller too
        /// (<see cref="CustomerSize"/>) to land near 0.7-0.75x.</summary>
        public const float GridFoodMax = 1.05f;
        /// <summary>Customer size in the grid layout: heads ~16% of the screen width like Foodie Fever.</summary>
        public const float CustomerSize = .86f;
        /// <summary>Visible width of a customer bust at scale 1 (customers-layer px: 512 px art, ~275 px opaque, drawn 440).</summary>
        public const float BustW = 228f;
        /// <summary>Share of its column a bust may fill (the rest is open space between people). Aaron 2026-12-07 wanted
        /// bigger characters: .8 -> .9; user 2026-12-08 "a little bigger": 1 (shoulders meet on a 6-tray row, heads stay apart).</summary>
        public const float BustShare = 1f;
        /// <summary>Largest customer scale (was .64 until Aaron 2026-12-07: "the characters can be a bit bigger").</summary>
        public const float CustomerMax = .95f;
        /// <summary>Height a customer needs above the counter line at scale 1 (customer-slot px): head plus the order
        /// bubble over it (CustomerView.BubbleY + half the card).</summary>
        public const float CustomerTall = 425f;
        /// <summary>Largest plate scale, and the plate scale in use (plates follow their customer's x, not their size).</summary>
        public const float PlateMax = .86f;
        public static float PlateScale { get; private set; } = .8f;
        /// <summary>Least vertical squeeze of a tray (slot spacing; the food keeps its size, pieces may touch).</summary>
        public const float MinSqueeze = .7f;

        float _W = 1080f, _availH = 800f, _cs = 1f, _gs = 1f, _rowStep = 0f, _colStep = CellW;

        // ---- one row (Aaron 2026-12-04: "only one row, not two") ----
        [Tooltip("All trays in one row with each customer standing over their own tray (Aaron 2026-12-04). Off = the 2-row grid")]
        public bool oneRow = true;
        [Tooltip("Aaron 2026-12-07: \"the board could be a bit shorter\". Slot spacing on a tray (grill px): the tray is only as tall as its pieces need (was 163 for 4 pieces, 139.5 for 5)")]
        public float trayStep = 122f;
        [Tooltip("Most the background may zoom past cover-fit to lower the counter into spare height (the customers get the room)")]
        public float maxZoom = 1.4f;
        [Tooltip("Screen px under the top of the safe area kept for the HUD (level, coins, orders, queue pills)")]
        public float hudReserve = 210f;
        [Tooltip("User 2026-12-07 (\"too big and too close\", then on the 6-piece Level 42: \"this is the best I have ever seen\"): every tray uses Level 42's food width (grill px), whatever its piece count")]
        public float foodWidth = 116f;
        const float BoardMargin = 24f;   // screen px between the tray bottoms and the booster area
        /// <summary>Pieces on the tallest grill any level uses: the background / counter / people are framed for it on every
        /// level so they never shift between levels (a taller grill would still fit, the frame just doesn't wait for it).</summary>
        const int FramePieces = 5;
        [Tooltip("Tray scale in the one-row layout. .8 keeps the food the size it had in the 2-row grid (~11% of the screen width)")]
        public float oneRowScale = .88f;
        /// <summary>Widest gap between tray centres in one row (screen px), and the side margin.</summary>
        const float RowStepMax = 250f, RowMargin = 16f;

        /// <summary>
        /// The most trays this level has had. Size is fitted to this, not to the current count, so trays keep their size
        /// when served trays leave (Aaron 2026-11-27). Only grows (Extra tray); <see cref="ResetFit"/> at level load.
        /// </summary>
        [System.NonSerialized] public int fitTrays;
        public void ResetFit() { fitTrays = 0; _dirty = true; }
        int FitN(int n) => Mathf.Max(Mathf.Max(1, n), fitTrays);
        public static int RowsFor(int n) => n > GridCols ? 2 : 1;
        int Rows(int n) => oneRow ? 1 : RowsFor(n);
        /// <summary>Trays in the top row: 2 | 3 | 2+2 | 3+2 | 3+3.</summary>
        public static int TopRowFor(int n) => n > GridCols ? (n + 1) / 2 : n;

        /// <summary>Position of tray i of n in the Grills container's units.</summary>
        public Vector2 TrayPos(int i, int n)
        {
            n = Mathf.Max(1, n);
            int rows = Rows(n);
            int top = rows == 1 ? n : TopRowFor(n);
            int r = i < top ? 0 : 1, c = r == 0 ? i : i - top, inRow = r == 0 ? top : n - top;
            float x = (c - (inRow - 1) * .5f) * (oneRow ? _colStep : CellW) / _gs;
            float y = rows == 1 ? 0f : (r == 0 ? .5f : -.5f) * _rowStep;
            return new Vector2(x, y);
        }
        /// <summary>X of customer k of m (customers stand in one row at the top), in the Customers container's units.</summary>
        /// <summary>One-row layout: X of the customer standing over tray i of n, in the Customers container's units.</summary>
        public float CustomerXOverTray(int i, int n) => TrayPos(i, n).x * _gs / _cs;
        public float CustomerX(int k, int m) => (k - (Mathf.Max(1, m) - 1) * .5f) * CustomerSpacing(m) / _cs;
        float CustomerSpacing(int m) => Mathf.Min(CustomerStep, (_W - 40f) / Mathf.Max(1, m));
        const float CustomerStep = 250f;

        void LateUpdate()
        {
            if (world == null) return;
            var size = world.rect.size;
            if (!_dirty && size == _lastSize && _lastActive == activeGrills && _lastCustomers == activeCustomers && Mathf.Approximately(_lastCounter, counterTop + counterBottom * 10000f) && _lastExt == topExtension && _lastSafe == Screen.safeArea) return;
            Apply();
        }

        public void Apply()
        {
            if (world == null) return;
            var size = world.rect.size;
            _dirty = false;
            _lastSize = size; _lastActive = activeGrills; _lastCustomers = activeCustomers; _lastCounter = counterTop + counterBottom * 10000f; _lastExt = topExtension; _lastSafe = Screen.safeArea;
            float W = size.x, H = size.y;
            if (W <= 0 || H <= 0) return;

            // background: cover-fit, anchored to the top. Aaron 2026-12-07 ("a lot of empty space above and below the
            // board ... the characters can be a bit bigger"): the trays are only as tall as their pieces need, and the
            // background zooms in (up to maxZoom) so the counter comes down into the height that frees up; the customers
            // above it get that room. The zoom is worked out below, once the tray height is known.
            float sCover = Mathf.Max(W / 864f, H / 1536f);
            float s = sCover;
            float safeBottom = 0f, safeTop = 0f;
            if (Screen.height > 0)
            {
                safeBottom = Screen.safeArea.yMin / Screen.height * H;
                safeTop = (Screen.height - Screen.safeArea.yMax) / Screen.height * H;
            }
            float cs = Mathf.Min(s, W / 864f) / 1.25f;

            // grills: between the counter front and the booster bar
            if (grills == null) { PlaceBackground(s, W / 864f); return; }
            float drop = 0f;
            float CounterFront(float sc) => counterBottom > 0f ? counterBottom * sc + CurtainGap : counterTop * sc + BoardGap * sc / 1.25f;
            float top = CounterFront(s);
            float bottom = H - safeBottom - BoosterReserve;
            float availH = Mathf.Max(200f, bottom - top);
            int n = Mathf.Max(1, activeGrills);
            fitTrays = Mathf.Max(fitTrays, n);
            int fn = FitN(n);
            int rows = Rows(fn);
            float gs, k, gsWide = 0f;
            if (oneRow)
            {
                // one row: the tray scale is fixed (food keeps its size) unless the screen is too narrow for the trays;
                // trays of 6 grow taller instead of shrinking their food (GrillView.Layout: 5-6 slots share 558 px)
                _colStep = Mathf.Min(RowStepMax, (W - 2f * RowMargin) / fn);
                gs = Mathf.Min(oneRowScale, _colStep * .94f / GrillView.GrillW);
                k = TrayK(GrillView.Capacity);
                gsWide = gs;
                gs = Mathf.Min(gs, availH / (GrillHeight * k));          // only a very short screen shrinks it
            }
            else
            {
                // row height on screen; the tray squeezes vertically first (slot spacing), then shrinks if it must
                float rowH = (availH - (rows - 1) * GridRowGap) / rows;
                gs = Mathf.Min(GridFoodMax, CellW * .62f / GrillView.GrillW);
                k = Mathf.Clamp(rowH / (GrillHeight * gs), MinSqueeze, 1f);
                gs = Mathf.Min(gs, rowH / (GrillHeight * k));
            }
            // the zoom: the counter comes down until the trays just fit above the boosters
            if (oneRow)
            {
                // framed for the tallest grill (6 pieces) on EVERY level, so the background, counter and people never
                // shift between levels (user 2026-12-07: people looked a different size where the background zoomed more)
                // (user 2026-12-09: no level has 6-piece orders any more, so the frame is the 5-piece grill)
                float trayH0 = GrillHeight * Mathf.Max(k, TrayK(FramePieces)) * gs;
                float sFit = counterBottom > 0f ? (bottom - BoardMargin - trayH0 - CurtainGap) / counterBottom : s;
                s = Mathf.Clamp(sFit, sCover, sCover * Mathf.Max(1f, maxZoom));
                // past the zoom limit the leftover height brings the whole stage down instead (people keep their size);
                // it is worked out for the frame grill, so it is the same on every level
                if (counterBottom > 0f && topExtension > 0f && sFit > s)
                    drop = Mathf.Min((sFit - s) * counterBottom, topExtension * s);
                top = CounterFront(s) + drop;
                availH = Mathf.Max(200f, bottom - top);
            }
            PlaceBackground(s, W / 864f, drop);
            float counterY = counterTop * s + drop;
            _W = W; _availH = availH; _cs = cs; _gs = gs;
            Spacing = (oneRow ? _colStep : CellW) / gs;
            // the squeeze is applied in Play mode only: in edit mode it would be saved into the scene, and the trays'
            // art would then be squeezed twice (GrillView.ApplyFit captures the authored sizes on first use)
            // user 2026-12-09: the food is EXACTLY the 4-piece levels' size on screen on every level (a 4-piece tray at the
            // full tray scale), even where a short screen shrinks the taller 6-piece trays a little
            float fixedFood = 0f;
            if (oneRow && gs > 0f)
                fixedFood = GrillView.FoodScaleFor(4, TrayK(4), foodWidth / 138f, 1f) * Mathf.Min(1.05f, gsWide / gs);   // (a very short screen still shrinks it)
            if (Application.isPlaying && GrillView.SetFit(k, oneRow ? FoodFit(GrillView.Capacity) : 1f, fixedFood) && grillSlots != null)
                foreach (var gsl in grillSlots) { var gv = gsl != null ? gsl.GetComponent<GrillView>() : null; if (gv != null) gv.ApplyFit(); }
            float trayH = GrillHeight * k * gs;                       // one tray on screen
            _rowStep = (trayH + GridRowGap) / gs;                      // container units between row centres
            float used = rows * trayH + (rows - 1) * GridRowGap;

            grills.anchorMin = grills.anchorMax = new Vector2(.5f, 1f);
            grills.pivot = new Vector2(.5f, .5f);
            float spare = Mathf.Max(0f, availH - used) * .5f;
            grills.anchoredPosition = new Vector2(0f, -(top + spare + used * .5f));
            grills.localScale = new Vector3(gs, gs, 1f);
            for (int i = 0; i < n && i < grillSlots.Length; i++) grillSlots[i].anchoredPosition = TrayPos(i, n);

            // customers: one row at the top, evenly spaced, shrunk only when many stand close
            if (customerSlots == null) return;
            int m = Mathf.Max(1, activeCustomers);
            float spacing = oneRow ? _colStep : CustomerSpacing(m);
            // user 2026-12-05 (Foodie Fever proportions): people never touch. A bust is BustW wide at scale 1 and may use
            // BustShare of its column, so ~20% of every column stays open between neighbours; a head is never bigger than
            // about one food piece (CustomerMax). The plates keep their own, larger scale so the orders stay readable.
            float step = spacing / Mathf.Max(.01f, cs);
            // ONE size on every level (user 2026-12-07: "the size of the characters seems different in all"): fitted to
            // the tightest row the game has (6 trays on screen, the most allowed), not to this level's columns
            float step6 = (oneRow ? Mathf.Min(RowStepMax, (W - 2f * RowMargin) / 6f) : CustomerSpacing(LevelGenerator.MaxSkewers)) / Mathf.Max(.01f, cs);
            float fit = Mathf.Min(CustomerMax, BustShare * step6 / BustW);
            // ... and the head plus its order bubble stay under the HUD
            float roomY = (counterY - safeTop - hudReserve) / Mathf.Max(.01f, cs);
            fit = Mathf.Max(.45f, Mathf.Min(fit, roomY / CustomerTall));   // (only a very short screen ever hits this)
            CustomerScale = fit;
            PlaceTopBand(W, safeTop, counterY - CustomerTall * fit * cs, drop + TopAwningRow * s);
            PlateScale = Mathf.Min(PlateMax, .9f * step / CustomerView.PlateW);
            for (int i = 0; i < customerSlots.Length; i++)
            {
                var c = customerSlots[i];
                if (c == null || i >= activeCustomers) continue;
                int tray = customerTrays != null && i < customerTrays.Length ? customerTrays[i] : i;
                c.anchoredPosition = new Vector2(oneRow && tray >= 0 ? CustomerXOverTray(tray, n) : CustomerX(i, m), 0f);
                c.localScale = new Vector3(fit, fit, 1f);
            }
        }
    }
}
