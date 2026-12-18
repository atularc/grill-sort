using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Levels 1-50 on iKame's Level Curve (Workspace sheet, tab "Level Curve", read 2026-12-01). Plan and reasoning:
    /// Docs/LevelCurve50.md. Each level is a recipe (tier, attempts per user, order size, trays, orders, foods, "?" food,
    /// lock). For each recipe, seeded candidate boards are built; every one is PROVEN winnable by the solver, its
    /// solution is replayed on a fresh board, and a bot plays it 200 times. The first board whose bot win rate lands in
    /// the level's band is kept (else the closest). Writes Data/LevelBank.asset (the game's bank) and
    /// Docs/LevelCurveReport.md. Uses the same tools as the 5-tier demo Aaron approved (DemoLevels).
    /// </summary>
    public static class CurveLevels
    {
        sealed class Recipe
        {
            public int N;
            public string Tier;      // Easy, Normal, Hard, Very Hard (iKame's names)
            public float Attempts;   // iKame "Attempt Per User"
            public int P, Row, Orders, Types, Look = 1, RowHidden, QueueHidden;
            public string Lock;      // null, "spare-screen", "customer-screen", "customer-queue"
            public string Teach;     // new mechanic on this level (null = none)
            public string Intro;     // opening tip
            public bool Pending;     // the mechanic this level should teach is not built yet
            public int Countdown;    // a customer tray on screen opens after this many orders (iKame curve L20 mechanic)
            public int Ice;          // a customer tray on screen is frozen for this many serves (L30 mechanic)
            public bool Hard => Tier == "Hard" || Tier == "Very Hard";
        }

        // "Spare" used to lock one of the two empty helper trays; that left the player one helper and made Easy / Normal
        // levels far too hard (L11 Easy measured 33%), so every lock now sits on a customer tray and both helpers stay free.
        const string Spare = "customer-screen", Cust = "customer-screen", Queue = "customer-queue";

        static Recipe R(int n, string tier, float att, int p, int row, int orders, int types, int look, int rh, int qh, string lk = null)
            => new Recipe { N = n, Tier = tier, Attempts = att, P = p, Row = row, Orders = orders, Types = types, Look = look, RowHidden = rh, QueueHidden = qh, Lock = lk };

        // Docs/LevelCurve50.md, "The 50 levels" (keep the two in step). Look 1 = no look-alike pairs, 2 = pairs allowed.
        // Orders stay at 7-9 (measured 2026-12-01: boards of 10+ orders were almost never solvable, 0 of ~24 per size;
        // 8 orders solve and span bot win 25-100%); 6-piece orders on 5-tray rows only.
        static readonly Recipe[] Plan = BuildPlan();

        static Recipe[] BuildPlan()
        {
            var a = new[]
            {
                R(1, "Easy", 1f, 4, 3, 2, 2, 1, 0, 0),                 // hand-made tutorial (LevelGenerator.Tutorial)
                R(2, "Easy", 1f, 4, 4, 3, 3, 1, 0, 0),
                R(3, "Easy", 1.15f, 4, 5, 4, 3, 1, 0, 0),
                R(4, "Easy", 1.15f, 4, 5, 6, 4, 1, 0, 0),
                R(5, "Easy", 1f, 4, 5, 6, 4, 1, 2, 1),
                R(6, "Normal", 1.2f, 5, 5, 7, 5, 1, 2, 1),
                R(7, "Normal", 1.2f, 5, 5, 7, 5, 1, 3, 1),
                R(8, "Normal", 1.25f, 5, 5, 8, 5, 1, 3, 1),
                R(9, "Normal", 1.3f, 5, 6, 8, 6, 1, 3, 1),
                R(10, "Hard", 2f, 5, 6, 8, 7, 1, 4, 1),
                R(11, "Easy", 1f, 5, 5, 7, 5, 1, 2, 0, Cust),
                R(12, "Normal", 1.4f, 5, 5, 8, 5, 1, 3, 1, Cust),
                R(13, "Normal", 1.45f, 5, 6, 8, 6, 1, 3, 1),
                R(14, "Normal", 1.5f, 5, 6, 8, 6, 1, 3, 1, Cust),
                R(15, "Very Hard", 3f, 5, 6, 9, 7, 1, 4, 2, Queue),
                R(16, "Normal", 1.55f, 5, 6, 8, 6, 2, 3, 1),
                R(17, "Normal", 1.6f, 5, 6, 8, 6, 2, 3, 1, Cust),
                R(18, "Normal", 1.65f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(19, "Hard", 2.5f, 5, 6, 9, 7, 2, 4, 2, Cust),
                R(20, "Easy", 1f, 5, 5, 7, 5, 1, 2, 0, Cust),
                R(21, "Normal", 1.5f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(22, "Normal", 1.55f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(23, "Normal", 1.6f, 5, 6, 8, 7, 2, 3, 1),
                R(24, "Normal", 1.65f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(25, "Hard", 2.99f, 5, 6, 9, 7, 2, 4, 2, Cust),
                R(26, "Normal", 1.7f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(27, "Normal", 1.75f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(28, "Normal", 1.8f, 5, 6, 8, 7, 2, 4, 1),
                R(29, "Very Hard", 3.5f, 5, 6, 9, 8, 2, 4, 2, Queue),
                R(30, "Easy", 1f, 5, 5, 7, 5, 1, 2, 0, Cust),
                R(31, "Normal", 1.6f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(32, "Normal", 1.65f, 5, 6, 8, 7, 2, 3, 1, Cust),
                R(33, "Normal", 1.7f, 5, 6, 8, 8, 2, 4, 1),
                R(34, "Normal", 1.75f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(35, "Hard", 2.5f, 5, 6, 9, 8, 2, 4, 2, Cust),
                R(36, "Normal", 1.8f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(37, "Normal", 1.85f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(38, "Normal", 1.9f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(39, "Very Hard", 4f, 5, 6, 9, 8, 2, 5, 2, Queue),
                R(40, "Easy", 1f, 5, 5, 7, 5, 1, 2, 0),   // user 2026-12-09: no 6-piece orders (the tall grill looked odd); breather like L30
                R(41, "Normal", 1.65f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(42, "Normal", 1.7f, 5, 6, 8, 7, 2, 3, 1),   // user 2026-12-09: 5 pieces like its neighbours
                R(43, "Normal", 1.75f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(44, "Normal", 1.8f, 5, 6, 8, 8, 2, 4, 1, Cust),   // 6-piece orders + ice never solved: 5-piece
                R(45, "Hard", 2.7f, 5, 6, 9, 8, 2, 4, 2, Cust),
                R(46, "Normal", 1.85f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(47, "Normal", 1.9f, 5, 6, 8, 7, 2, 4, 1),   // 2026-12-02: 6-piece orders on 5 trays stayed at 97-99% bot wins
                R(48, "Normal", 1.95f, 5, 6, 8, 8, 2, 4, 1, Cust),
                R(49, "Very Hard", 4.49f, 5, 6, 9, 8, 2, 4, 2, Cust),   // queue lock stayed under the band (12%) after 3 rounds
                R(50, "Normal", 1.7f, 5, 6, 8, 8, 2, 4, 1, Cust),
            };
            // new mechanics on iKame's "Easy + New Blocker/Obstacle/Mechanic" levels
            a[4].Teach = "\"?\" food"; a[4].Intro = "Wrapped food shows what it is when it reaches the bottom!";
            a[10].Teach = "locked tray"; a[10].Intro = "A locked tray opens when you serve the food on its sign!";
            a[19].Teach = "countdown tray"; a[19].Lock = null; a[19].Countdown = 2;
            a[19].Intro = "This tray opens after you serve the number of orders on its sign!";
            a[29].Teach = "frozen tray"; a[29].Lock = null; a[29].Ice = 1;
            a[29].Intro = "Frozen tray! Serve an order to melt the ice. You can still drop food on it.";
            // after each is taught it keeps coming back (2026-12-01): countdown from L21, ice from L31, mixed with the rest
            void Mix(int n, int cd, int ice) { a[n - 1].Countdown = cd; a[n - 1].Ice = ice; }
            Mix(22, 2, 0); Mix(24, 3, 0); Mix(26, 2, 0); Mix(28, 3, 0);
            Mix(31, 0, 1); Mix(33, 0, 2); Mix(34, 2, 0); Mix(35, 0, 1); Mix(36, 0, 1); Mix(37, 3, 0); Mix(38, 0, 1);
            Mix(41, 2, 0); Mix(42, 0, 1); Mix(43, 2, 0); Mix(44, 0, 1); Mix(45, 2, 0); Mix(46, 0, 1); Mix(48, 0, 1);
            // (2026-12-01: 2-serve ice on L38 / L44, a 3-countdown on L47, ice on top of the queue lock on Very Hard L39 and
            // countdown + ice on L50 gave no solvable board at all, so those are one step lighter)
            // One blocker per Normal level (measured 2026-12-01: a food lock PLUS ice / countdown put L36-38 and L48 at 52-65%,
            // under the sheet's 75-90%; Hard L35 at 31%): these keep the new mechanic and lose the food lock. Very Hard L49
            // keeps its queue lock without ice (with ice 7%, without 19%, band 15-30%). L47 / L50 lost the countdown (99-100%,
            // too easy); L43 got it instead.
            foreach (var n in new[] { 31, 35, 36, 37, 38, 43, 44, 46, 48 }) a[n - 1].Lock = null;
            // (L40 taught "orders of 6" until 2026-12-09; the user dropped 6-piece orders: every level is 4 or 5 pieces)
            for (int i = 0; i < a.Length; i++) if (a[i].N != i + 1) throw new Exception("plan out of order at " + (i + 1));
            return a;
        }

        /// <summary>The sheet's win-rate band for the level's tier (Level Curve tab, "WIN RATE": Easy 90-100%,
        /// Normal 75-90%, Hard 35-50%, Super Hard 15-30%; the curve column calls the last one "VERY HARD").</summary>
        static (float lo, float hi) Band(Recipe r)
        {
            switch (r.Tier)
            {
                case "Easy": return (.90f, 1f);
                case "Normal": return (.75f, .90f);
                case "Hard": return (.35f, .50f);
                default: return (.15f, .30f);   // Very Hard = the sheet's Super Hard
            }
        }

        /// <summary>Where in the band the level aims: the sheet's "Attempt Per User" for this tier, lowest attempts = top
        /// of the band, highest = bottom (Easy 1-1.15, Normal 1.2-1.99, Hard 2-2.99, Very Hard 3-4.49 in the sheet).</summary>
        static float Target(Recipe r)
        {
            var (lo, hi) = Band(r);
            float a0, a1;
            switch (r.Tier)
            {
                case "Easy": a0 = 1f; a1 = 1.15f; break;
                case "Normal": a0 = 1.2f; a1 = 1.99f; break;
                case "Hard": a0 = 2f; a1 = 2.99f; break;
                default: a0 = 3f; a1 = 4.49f; break;
            }
            return Mathf.Lerp(hi, lo, Mathf.Clamp01((r.Attempts - a0) / (a1 - a0)));
        }

        const int Candidates = 120, Playouts = 200, ConfirmPlayouts = 1000;
        const float Margin = .02f;   // a confirmed board sits at least this far inside its band
        /// <summary>0 = the first boards tried; a level that stays outside its band is re-designed with another salt.</summary>
        public static int SeedSalt = 0;
        const string BankPath = "Assets/GrillSort/Data/LevelBank.asset";

        [MenuItem("Grill Sort/Design 50 Levels (iKame curve)", priority = 2)]
        public static void DesignAllMenu() => Design(1, 50);

        /// <summary>Designs levels <paramref name="from"/>..<paramref name="to"/> into the game's LevelBank (other levels
        /// are kept), then rewrites the report. Returns a one-line summary.</summary>
        public static string Design(int from, int to)
        {
            var list = new List<int>();
            for (int n = from; n <= to; n++) list.Add(n);
            return Design(list.ToArray(), $"levels {from}-{to}");
        }

        /// <summary>Re-designs only the given levels (all at once, one per core), keeping the board if it lands closer to
        /// the sheet's target than the one already in the bank.</summary>
        public static string Design(int[] levels, string label = null)
        {
            var bank = AssetDatabase.LoadAssetAtPath<LevelBank>(BankPath);
            if (bank == null) { Debug.LogError("[Curve] no " + BankPath + " (run Grill Sort > Run Full Setup once)"); return "no bank"; }
            if (bank.rule != GrillSortLevels.BakeRule)
            {
                bank.rule = GrillSortLevels.BakeRule;
                bank.levels.Clear();   // levels made for another move rule can't be kept
            }
            var sw = Stopwatch.StartNew();
            int made = 0, outOfBand = 0, failed = 0;
            levels = Array.FindAll(levels, n => n >= 1 && n <= Plan.Length);
            // pure C# (Board, Solver, generator, bot): every level on its own worker thread, one per CPU core
            var results = new LevelData[levels.Length];
            var opts = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };
            System.Threading.Tasks.Parallel.For(0, levels.Length, opts, i =>
            {
                var r = Plan[levels[i] - 1];
                try { results[i] = levels[i] == 1 ? Tutorial(r) : PickInBand(r); }
                catch (Exception e) { Debug.LogException(e); }
            });
            for (int i = 0; i < levels.Length; i++)
            {
                int n = levels[i];
                var r = Plan[n - 1];
                var lv = results[i];
                if (lv == null) { failed++; Debug.LogError($"[Curve] level {n}: no solvable board found"); continue; }
                if (!Verify(lv)) { failed++; Debug.LogError($"[Curve] level {n}: saved solution did not replay"); continue; }
                while (bank.levels.Count < n) bank.levels.Add(null);
                var (lo, hi) = Band(r);
                float Score(LevelData l) => l == null || l.number != n || l.tier != r.Tier || !HasMechanics(l, r) ? float.MaxValue
                    : Mathf.Abs(l.botWin - Target(r)) + (l.botWin < lo - 1e-4f || l.botWin > hi + 1e-4f ? 1f : 0f);
                if (SeedSalt != 0 && Score(bank.levels[n - 1]) <= Score(lv)) { lv = bank.levels[n - 1]; Debug.Log($"[Curve] L{n}: kept the board already in the bank (closer to the target)"); }
                bank.levels[n - 1] = lv;
                made++;
                bool inBand = lv.botWin >= lo - 1e-4f && lv.botWin <= hi + 1e-4f;
                if (!inBand) outOfBand++;
                Debug.Log($"[Curve] L{n} {r.Tier}: par {lv.par}{(lv.parOptimal ? "" : "~")}, bot win {lv.botWin:P0} (sheet band {lo:P0}-{hi:P0}, target {Target(r):P0}){(inBand ? "" : "  OUT OF BAND")}");
            }
            bank.levels.RemoveAll(l => l == null);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            WriteReport(bank);
            string summary = $"[Curve] {label ?? "levels " + string.Join(",", levels)}: {made} designed, {outOfBand} outside their band, {failed} failed, {sw.Elapsed.TotalSeconds:0}s. Bank now {bank.levels.Count} levels.";
            if (failed > 0) Debug.LogError(summary); else Debug.Log(summary);
            return summary;
        }

        static void Stamp(LevelData lv, Recipe r)
        {
            lv.number = r.N;
            lv.tier = r.Tier;
            lv.hard = r.Hard;
            lv.intro = r.Intro ?? "";
        }

        static LevelData Tutorial(Recipe r)
        {
            var lv = LevelGenerator.Generate(1, 0, GrillSortLevels.BakeRule);
            if (lv == null) return null;
            var res = Solver.Solve(lv.ToBoard(), lv.rule);
            if (!res.Solvable) return null;
            lv.par = res.Par; lv.parOptimal = res.Optimal;
            lv.solution = DemoLevels.PackAll(res.Moves);
            lv.botWin = DemoLevels.WinRate(lv, Playouts, 1);
            Stamp(lv, r);
            return lv;
        }

        /// <summary>Tries the recipe; if no board lands in the sheet's band, steps the board's size: one order and one food
        /// fewer when every board was too hard, one more of each when too easy (the sheet gives the win rate, not the
        /// board size; the bot sees through "?" food, so changing "?" would not move its rate). Up to 3 steps; keeps the
        /// board closest to the sheet's target. Empty room can't be the knob: queued trays arrive full.</summary>
        static LevelData PickInBand(Recipe r)
        {
            var (lo, hi) = Band(r);
            float Score(LevelData l) => l == null ? float.MaxValue : Mathf.Abs(l.botWin - Target(r)) + (l.botWin < lo || l.botWin > hi ? 1f : 0f);
            var best = Pick(r, 0, out _);
            int step = 0;
            for (int pass = 1; pass <= 4; pass++)
            {
                if (best != null && best.botWin >= lo && best.botWin <= hi) break;
                // no board at all: try smaller; too hard: smaller; too easy: bigger
                int dir = best == null || best.botWin < lo ? -1 : 1;
                step += dir;
                var next = Pick(r, step, out _);
                if (Score(next) < Score(best)) best = next;
            }
            return best;
        }

        static LevelData Pick(Recipe r, int step, out int solvable)
        {
            var tier = new LevelGenerator.Tier
            {
                Row = r.Row, Orders = Mathf.Max(r.Row - 1, r.Orders + step),
                Types = Mathf.Clamp(r.Types + step, 2, Mathf.Max(2, r.Orders + step)), MaxPerLookAlikeGroup = r.Look,
                ExtraRoom = 0, Spare = 0, FreeTrays = 2, P = r.P, Foods = null,
            };
            var (lo, hi) = Band(r);
            float target = Target(r);
            LevelData best = null; float bestScore = float.MaxValue;
            solvable = 0;
            for (int c = 0; c < Candidates; c++)
            {
                var rng = new Mulberry32((uint)(r.N * 100003 + c * 7919 + 4242 + SeedSalt * 7777777));
                var lv = LevelGenerator.Candidate(r.N, tier, rng, GrillSortLevels.BakeRule);
                if (lv == null) continue;
                if (r.RowHidden > 0 || r.QueueHidden > 0) DemoLevels.AddWrapped(lv, r.RowHidden, r.QueueHidden, rng);
                else { lv.hidden = new int[lv.cells.Length]; lv.queueHidden = new int[lv.queueCells.Length]; }
                DemoLevels.AddLock(lv, r.Lock == null ? new string[0] : new[] { r.Lock });
                AddCounters(lv, r);
                var res = Solver.Solve(lv.ToBoard(), lv.rule, r.P >= 6 ? 300000 : 150000, r.P >= 6 ? 1500000 : 700000);
                if (!res.Solvable) continue;
                solvable++;
                lv.par = res.Par; lv.parOptimal = res.Optimal;
                lv.solution = DemoLevels.PackAll(res.Moves);
                float win = DemoLevels.WinRate(lv, Playouts, (uint)(c + 1));
                // 2026-12-02: 200 games were too noisy (a fresh 1000-game replay put 5 of 50 levels 1-3 points outside
                // their band). A board that screens in or near the band is re-measured on 1000 games with other seeds,
                // and only counts as in band with a 2-point margin from the edges.
                bool confirmed = false;
                if (win >= lo - .05f && win <= hi + .05f)
                {
                    win = DemoLevels.WinRate(lv, ConfirmPlayouts, (uint)(50000 + c * 13));
                    confirmed = true;
                }
                lv.botWin = win;
                bool inBand = confirmed && win >= lo + Margin && win <= hi - Margin;
                float score = Mathf.Abs(win - target) + (inBand ? 0f : 1f);
                if (score < bestScore) { bestScore = score; best = lv; }
                if (inBand && (Mathf.Abs(win - target) <= .05f || solvable >= 30)) break;   // in the band: near the sheet's target, or the best of 30 boards
            }
            if (best != null) Stamp(best, r);
            return best;
        }

        // ------------------------------------------------------------------ DDA variants (2026-12-16)
        /// <summary>
        /// For every baked level (2-50) an EASIER board (the same recipe and mechanics with one order and one food fewer,
        /// bot win rate ~15 points above the main board) and, on Easy / Normal levels, a HARDER one (one more of each, ~12
        /// points below). Every board is proven winnable, its solution replayed. The game picks one at level start
        /// (GameController.Streak.cs: 2 failed tries -> easier, a long win streak -> harder); the main bank is untouched.
        /// </summary>
        [MenuItem("Grill Sort/Design DDA Variants (easier + harder)", priority = 3)]
        public static void DesignVariantsMenu() => DesignVariantsAsync(2, 50);

        /// <summary>Status of the background bake: "" idle, "running ..." or the last summary.</summary>
        public static string VariantStatus = "";
        static int _variantDone, _variantTotal;

        /// <summary>Runs the search on worker threads (the Editor stays responsive; a 10-minute main-thread freeze made
        /// the Editor look hung) and writes the bank when it finishes.</summary>
        public static string DesignVariantsAsync(int from, int to)
        {
            if (VariantStatus.StartsWith("running")) return VariantStatus;
            var bank = AssetDatabase.LoadAssetAtPath<LevelBank>(BankPath);
            if (bank == null || bank.levels.Count == 0) { Debug.LogError("[DDA] no level bank"); return "no bank"; }
            to = Math.Min(to, Math.Min(bank.levels.Count, Plan.Length));
            var nums = new List<int>();
            for (int n = Math.Max(2, from); n <= to; n++) nums.Add(n);
            var mains = new LevelData[nums.Count];
            for (int i = 0; i < nums.Count; i++) mains[i] = bank.levels[nums[i] - 1];
            var easy = new LevelData[nums.Count]; var hard = new LevelData[nums.Count];
            var sw = Stopwatch.StartNew();
            _variantDone = 0; _variantTotal = nums.Count * 2;
            VariantStatus = "running 0/" + _variantTotal;
            var task = System.Threading.Tasks.Task.Run(() => Search(nums, mains, easy, hard));
            void Poll()
            {
                VariantStatus = $"running {_variantDone}/{_variantTotal} ({sw.Elapsed.TotalSeconds:0}s)";
                if (!task.IsCompleted) return;
                EditorApplication.update -= Poll;
                if (task.IsFaulted) { Debug.LogException(task.Exception); VariantStatus = "failed: " + task.Exception?.InnerException?.Message; return; }
                VariantStatus = Apply(bank, nums, mains, easy, hard, sw, from, to);
            }
            EditorApplication.update += Poll;
            return VariantStatus;
        }

        static void Search(List<int> nums, LevelData[] mains, LevelData[] easy, LevelData[] hard)
        {
            var opts = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) };
            System.Threading.Tasks.Parallel.For(0, nums.Count * 2, opts, j =>
            {
                int i = j / 2; bool harder = (j & 1) == 1;
                var r = Plan[nums[i] - 1]; var main = mains[i];
                if (main == null || main.botWin < 0f) return;
                try
                {
                    if (!harder)
                    {
                        float target = Mathf.Min(.97f, main.botWin + .15f);
                        var lv = PickTarget(r, -1, target, main.botWin + .06f, 1f);
                        if (lv == null) lv = PickTarget(r, -2, target, main.botWin + .06f, 1f);
                        easy[i] = lv;
                    }
                    else if (!r.Hard)
                        hard[i] = PickTarget(r, +1, Mathf.Max(.1f, main.botWin - .12f), 0f, main.botWin - .05f);
                }
                catch (Exception e) { Debug.LogException(e); }
                System.Threading.Interlocked.Increment(ref _variantDone);
            });
        }

        static string Apply(LevelBank bank, List<int> nums, LevelData[] mains, LevelData[] easy, LevelData[] hard, Stopwatch sw, int from, int to)
        {
            while (bank.easier.Count < bank.levels.Count) bank.easier.Add(null);
            while (bank.harder.Count < bank.levels.Count) bank.harder.Add(null);
            int ne = 0, nh = 0;
            var sb = new StringBuilder();
            sb.AppendLine($"# DDA variants (designed {DateTime.Now:yyyy-MM-dd})\n");
            sb.AppendLine("Built by `Grill Sort > Design DDA Variants` (`Editor/CurveLevels.cs`). Same recipe and mechanics as the main board; easier = one order + one food fewer, harder = one more. Every board proven winnable, solution replayed. Bot win = 1000 games.\n");
            sb.AppendLine("| Lv | Tier | Easier (orders / foods / bot win) | Main | Harder |");
            sb.AppendLine("|---|---|---|---|---|");
            string Cell(LevelData l) => l == null ? "-" : $"{l.TotalOrders} / {l.foodTypes} / {l.botWin:P0}";
            for (int i = 0; i < nums.Count; i++)
            {
                int n = nums[i];
                if (easy[i] != null && !Verify(easy[i])) { Debug.LogError($"[DDA] L{n} easier: solution did not replay"); easy[i] = null; }
                if (hard[i] != null && !Verify(hard[i])) { Debug.LogError($"[DDA] L{n} harder: solution did not replay"); hard[i] = null; }
                bank.easier[n - 1] = easy[i]; bank.harder[n - 1] = hard[i];
                if (easy[i] != null) ne++;
                if (hard[i] != null) nh++;
                sb.AppendLine($"| {n} | {Plan[n - 1].Tier} | {Cell(easy[i])} | {Cell(mains[i])} | {Cell(hard[i])} |");
            }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/DdaVariantsReport.md", sb.ToString());
            string summary = $"[DDA] levels {from}-{to}: {ne} easier, {nh} harder boards, {sw.Elapsed.TotalSeconds:0}s (Docs/DdaVariantsReport.md)";
            Debug.Log(summary);
            return summary;
        }

        /// <summary>A board of the recipe stepped by <paramref name="step"/> whose confirmed bot win rate lies in [lo, hi],
        /// closest to <paramref name="target"/>; null if none.</summary>
        static LevelData PickTarget(Recipe r, int step, float target, float lo, float hi)
        {
            var tier = new LevelGenerator.Tier
            {
                Row = r.Row, Orders = Mathf.Max(r.Row - 1, r.Orders + step),
                Types = Mathf.Clamp(r.Types + step, 2, Mathf.Max(2, r.Orders + step)), MaxPerLookAlikeGroup = r.Look,
                ExtraRoom = 0, Spare = 0, FreeTrays = 2, P = r.P, Foods = null,
            };
            LevelData best = null; float bestScore = float.MaxValue;
            int solvable = 0;
            for (int c = 0; c < 80; c++)
            {
                var rng = new Mulberry32((uint)(r.N * 100003 + c * 7919 + 9191 + (step + 5) * 31337));
                var lv = LevelGenerator.Candidate(r.N, tier, rng, GrillSortLevels.BakeRule);
                if (lv == null) continue;
                if (r.RowHidden > 0 || r.QueueHidden > 0) DemoLevels.AddWrapped(lv, r.RowHidden, r.QueueHidden, rng);
                else { lv.hidden = new int[lv.cells.Length]; lv.queueHidden = new int[lv.queueCells.Length]; }
                DemoLevels.AddLock(lv, r.Lock == null ? new string[0] : new[] { r.Lock });
                AddCounters(lv, r);
                if (!HasMechanics(lv, r)) continue;
                var res = Solver.Solve(lv.ToBoard(), lv.rule, r.P >= 6 ? 300000 : 150000, r.P >= 6 ? 1500000 : 700000);
                if (!res.Solvable) continue;
                solvable++;
                lv.par = res.Par; lv.parOptimal = res.Optimal;
                lv.solution = DemoLevels.PackAll(res.Moves);
                float win = DemoLevels.WinRate(lv, Playouts, (uint)(c + 1));
                if (win < lo - .06f || win > hi + .06f) continue;
                win = DemoLevels.WinRate(lv, ConfirmPlayouts, (uint)(70000 + c * 13));
                if (win < lo || win > hi) continue;
                lv.botWin = win;
                float score = Mathf.Abs(win - target);
                if (score < bestScore) { bestScore = score; best = lv; }
                if (score <= .04f || solvable >= 30) break;
            }
            if (best != null) Stamp(best, r);
            return best;
        }

        /// <summary>Countdown tray: the rightmost customer tray on screen without a lock. Frozen tray: the leftmost one
        /// without a lock (never the same tray).</summary>
        /// <summary>The board carries the countdown / ice its recipe asks for.</summary>
        static bool HasMechanics(LevelData lv, Recipe r)
        {
            bool cd = false, ice = false;
            if (lv.locks != null) foreach (var c in lv.locks) if (c <= -2) cd = true;
            if (lv.ice != null) foreach (var c in lv.ice) if (c > 0) ice = true;
            return (r.Countdown == 0 || cd) && (r.Ice == 0 || ice);
        }

        static void AddCounters(LevelData lv, Recipe r)
        {
            lv.ice = new int[lv.skewers];
            lv.queueIce = new int[lv.queueOrders.Length];
            int cdTray = -1;
            if (r.Countdown > 0)
                for (int s = lv.skewers - 1; s >= 0; s--)
                    if (lv.orders[s] >= 0 && lv.locks[s] == -1) { lv.locks[s] = Board.CountdownCode(r.Countdown); cdTray = s; break; }
            if (r.Ice > 0)
                for (int s = 0; s < lv.skewers; s++)
                    if (lv.orders[s] >= 0 && lv.locks[s] == -1 && s != cdTray) { lv.ice[s] = r.Ice; break; }
        }

        /// <summary>Replays the saved solution on a fresh board: every move legal, every order served at the end.</summary>
        static bool Verify(LevelData lv)
        {
            if (lv.solution == null || lv.solution.Length == 0) return false;
            var b = lv.ToBoard();
            int served = 0;
            foreach (var packed in lv.solution)
            {
                var m = LevelData.Unpack(packed);
                if (!b.TryMakeMove(lv.rule, m.From, lv.rule == MoveRule.AnyWithAbove ? m.Index : -1, m.To, out var mm)) return false;
                if (mm.Index != m.Index || mm.Count != m.Count) return false;
                served += b.Apply(mm).Count;
            }
            return b.IsSolved() && served == lv.TotalOrders;
        }

        static void WriteReport(LevelBank bank)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Level report: iKame Level Curve (designed {DateTime.Now:yyyy-MM-dd})\n");
            sb.AppendLine("Plan: `Docs/LevelCurve50.md`. Built by `Grill Sort > Design 50 Levels (iKame curve)` (`Editor/CurveLevels.cs`). Every level is proven winnable by the solver and its solution replayed on a fresh board. \"Bot win\" = how often a bot that serves when it can and otherwise plays a random move wins (200 games, lower = harder); the band is the win rate the iKame sheet gives for the level's tier, and the target inside it comes from the sheet's Attempt Per User (more attempts = lower in the band).\n");
            sb.AppendLine("| Lv | iKame curve | Attempts | Order size | Trays | Orders | Foods | Look-alike pairs | \"?\" | Lock | New | Par | Bot win | Sheet band | Target (attempts) | |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            int inBandCount = 0;
            foreach (var lv in bank.levels)
            {
                if (lv.number < 1 || lv.number > Plan.Length) continue;
                var r = Plan[lv.number - 1];
                var (lo, hi) = Band(r);
                bool ok = lv.botWin >= lo - 1e-4f && lv.botWin <= hi + 1e-4f;
                if (ok) inBandCount++;
                int wrapped = 0;
                if (lv.hidden != null) foreach (var h in lv.hidden) wrapped += h;
                if (lv.queueHidden != null) foreach (var h in lv.queueHidden) wrapped += h;
                var lockParts = new List<string>();
                for (int s = 0; lv.locks != null && s < lv.locks.Length; s++)
                {
                    if (lv.locks[s] >= 0) lockParts.Add((lv.orders[s] < 0 ? "spare tray" : "customer tray") + " opens on " + FoodCatalog.Names[lv.locks[s]]);
                    else if (lv.locks[s] <= -2) lockParts.Add($"countdown tray ({Board.CountdownOf(lv.locks[s])} orders)");
                }
                for (int s = 0; lv.ice != null && s < lv.ice.Length; s++) if (lv.ice[s] > 0) lockParts.Add($"frozen tray ({lv.ice[s]} serve{(lv.ice[s] > 1 ? "s" : "")})");
                string lockTxt = lockParts.Count == 0 ? "-" : string.Join("; ", lockParts);
                string name = r.Hard ? $"**{r.Tier}**" : r.Tier;
                sb.AppendLine($"| {lv.number} | {name} | {r.Attempts:0.##} | {lv.pieces} | {lv.skewers} | {lv.TotalOrders} | {lv.foodTypes} | {lv.lookAlikePairs} | {wrapped} | {lockTxt} | {r.Teach ?? ""} | {lv.par}{(lv.parOptimal ? "" : "~")} | {lv.botWin:P0} | {lo:P0}-{hi:P0} | {Target(r):P0} | {(ok ? "ok" : "OUT")} |");
            }
            sb.AppendLine($"\n{inBandCount} of {bank.levels.Count} levels inside their band. `~` = solution from the fallback search (not proven shortest).");
            sb.AppendLine("New mechanics: \"?\" food L5, locked tray L11, countdown tray L20, frozen tray L30 (6-piece orders dropped 2026-12-09).\n");
            sb.AppendLine("## Boards (top of each tray first; `*` = wrapped; `[H]` = helper tray; `lock:x` = opens when x is served)\n");
            foreach (var lv in bank.levels) sb.AppendLine(DemoLevels.Describe(lv).Replace("### Demo level", "### Level"));
            File.WriteAllText(Path.Combine(Application.dataPath, "../Docs/LevelCurveReport.md"), sb.ToString());
        }
    }
}
