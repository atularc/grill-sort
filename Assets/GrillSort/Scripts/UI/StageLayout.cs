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

        Vector2 _lastSize; int _lastActive = -1, _lastCustomers = -1; float _lastCounter; Rect _lastSafe; bool _dirty;
        public void MarkDirty() => _dirty = true;

        public float StageScale { get; private set; } = 1.25f;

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
        public const float BustW = 236f;
        /// <summary>Share of its column a bust may fill (the rest is open space between people).</summary>
        public const float BustShare = .8f;
        /// <summary>Largest customer scale: the head stays about one food piece wide (Foodie Fever: head ~0.85-1x the food).</summary>
        public const float CustomerMax = .64f;
        /// <summary>Largest plate scale, and the plate scale in use (plates follow their customer's x, not their size).</summary>
        public const float PlateMax = .86f;
        public static float PlateScale { get; private set; } = .8f;
        /// <summary>Least vertical squeeze of a tray (slot spacing; the food keeps its size, pieces may touch).</summary>
        public const float MinSqueeze = .7f;

        float _W = 1080f, _availH = 800f, _cs = 1f, _gs = 1f, _rowStep = 0f, _colStep = CellW;

        // ---- one row (Aaron 2026-12-04: "only one row, not two") ----
        [Tooltip("All trays in one row with each customer standing over their own tray (Aaron 2026-12-04). Off = the 2-row grid")]
        public bool oneRow = true;
        [Tooltip("Tray scale in the one-row layout. .8 keeps the food the size it had in the 2-row grid (~11% of the screen width)")]
        public float oneRowScale = .8f;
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
            if (!_dirty && size == _lastSize && _lastActive == activeGrills && _lastCustomers == activeCustomers && Mathf.Approximately(_lastCounter, counterTop + counterBottom * 10000f) && _lastSafe == Screen.safeArea) return;
            Apply();
        }

        public void Apply()
        {
            if (world == null) return;
            var size = world.rect.size;
            _dirty = false;
            _lastSize = size; _lastActive = activeGrills; _lastCustomers = activeCustomers; _lastCounter = counterTop + counterBottom * 10000f; _lastSafe = Screen.safeArea;
            float W = size.x, H = size.y;
            if (W <= 0 || H <= 0) return;

            // background: cover-fit, anchored to the top so the counter stays put
            float s = Mathf.Max(W / 864f, H / 1536f);
            StageScale = s;
            foreach (var rt in new[] { background, front })
            {
                if (rt == null) continue;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f);
                rt.pivot = new Vector2(.5f, 1f);
                rt.sizeDelta = new Vector2(1024f * s, 1536f * s);
                rt.anchoredPosition = Vector2.zero;
            }

            // customers: on the counter line, never wider than the screen
            float counterY = counterTop * s;
            float cs = Mathf.Min(s, W / 864f) / 1.25f;
            foreach (var rt in new[] { customers, counterOverlay })
            {
                if (rt == null) continue;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -counterY);
                rt.localScale = new Vector3(cs, cs, 1f);
            }

            // grills: between the counter front and the booster bar, in the v4 grid
            if (grills == null) return;
            float safeBottom = 0f;
            if (Screen.height > 0) safeBottom = Screen.safeArea.yMin / Screen.height * H;
            float top = counterBottom > 0f ? counterBottom * s + CurtainGap * s / 1.25f : counterY + BoardGap * s / 1.25f;
            float bottom = H - safeBottom - BoosterReserve;
            float availH = Mathf.Max(200f, bottom - top);
            int n = Mathf.Max(1, activeGrills);
            fitTrays = Mathf.Max(fitTrays, n);
            int fn = FitN(n);
            int rows = Rows(fn);
            float gs, k;
            if (oneRow)
            {
                // one row: the tray scale is fixed (food keeps its size) unless the screen is too narrow for the trays;
                // trays of 6 grow taller instead of shrinking their food (GrillView.Layout: 5-6 slots share 558 px)
                _colStep = Mathf.Min(RowStepMax, (W - 2f * RowMargin) / fn);
                gs = Mathf.Min(oneRowScale, _colStep * .94f / GrillView.GrillW);
                int cap = GrillView.Capacity;
                float need = cap > 5 ? 138f * (cap - 1) / 558f : 1f;
                k = need;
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
            _W = W; _availH = availH; _cs = cs; _gs = gs;
            Spacing = (oneRow ? _colStep : CellW) / gs;
            // the squeeze is applied in Play mode only: in edit mode it would be saved into the scene, and the trays'
            // art would then be squeezed twice (GrillView.ApplyFit captures the authored sizes on first use)
            if (Application.isPlaying && GrillView.SetFit(k, 1f) && grillSlots != null)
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
            float fit = Mathf.Min(CustomerMax, BustShare * step / BustW);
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
