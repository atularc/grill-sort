using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Play test for the booster bar (2026-12-01, user: "the bottom buttons are stucking the game ... please check all
    /// playing"). In Play mode, for every level: make a move, press Undo / Shuffle / Extra Tray / Hint through their real
    /// buttons (timing the press and waiting for its result), then finish the level with taps (the same input path as a
    /// player) from whatever board the boosters left. Logs "[PlayTest]" lines; any frame over FreezeMs counts as a freeze.
    /// Run: enter Play mode, then call BoosterPlayTest.Run(from, to) (or the menu item).
    /// </summary>
    public static class BoosterPlayTest
    {
        const float FreezeMs = 400f;
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        public static string Summary = "";
        public static bool Running;

        [MenuItem("Grill Sort/Test/Booster Play Test (all levels, Play mode)")]
        static void Menu() { if (EditorApplication.isPlaying) Run(1, GrillSortLevels.LevelCount); else Debug.LogWarning("[PlayTest] enter Play mode first"); }

        public static void Run(int from, int to, float timeScale = 4f)
        {
            var list = new int[to - from + 1];
            for (int i = 0; i < list.Length; i++) list[i] = from + i;
            RunLevels(list, timeScale);
        }

        public static void RunLevels(int[] levels, float timeScale = 4f)
        {
            var gc = Object.FindFirstObjectByType<GameController>();
            Running = true; Summary = "";
            gc.ui.StartCoroutine(RunAll(gc, levels, timeScale));   // on the UI object: LoadLevel's StopAllCoroutines can't end it
        }

        static object Get(GameController gc, string n)
        {
            var t = typeof(GameController);
            var f = t.GetField(n, F); if (f != null) return f.GetValue(gc);
            return t.GetProperty(n, F)?.GetValue(gc);
        }
        static bool B(GameController gc, string n) => (bool)Get(gc, n);
        static Board Board(GameController gc) => (Board)Get(gc, "_board");
        static bool PopupOpen(GameController gc) => (bool)typeof(GameController).GetMethod("AnyPopupOpen", F).Invoke(gc, null);
        static void Tap(GameController gc, int g, int slot) => typeof(GameController).GetMethod("OnGrillTap", F).Invoke(gc, new object[] { g, slot });

        static float _worstFrame;
        static IEnumerator WaitSettled(GameController gc, float max = 30f)
        {
            float t = 0f;
            while (t < max && !B(gc, "_won") && (B(gc, "Settling") || B(gc, "_dragging") || B(gc, "Covered")))   // the win screen stays "busy"
            {
                _worstFrame = Mathf.Max(_worstFrame, Time.unscaledDeltaTime * 1000f);
                t += Time.unscaledDeltaTime; yield return null;
            }
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) { _worstFrame = Mathf.Max(_worstFrame, Time.unscaledDeltaTime * 1000f); yield return null; } }

        static IEnumerator RunAll(GameController gc, int[] levels, float timeScale)
        {
            var sum = new StringBuilder();
            int pass = 0, fail = 0;
            while (B(gc, "_loadingScreen")) yield return null;   // the opening loading screen
            float oldTs = Time.timeScale;
            Time.timeScale = timeScale;
            GameController.ForceBoosters = true;   // 1.0.0.6 ships with the boosters off; this test is about them
            GameController.IgnoreBoosterLocks = true;   // v2 locks boosters until their level: the test uses all four everywhere
            foreach (int n in levels)
            {
                var log = new StringBuilder($"L{n}: ");
                bool ok = true;
                _worstFrame = 0f;
                for (int i = 0; i < 4; i++) SaveData.SetBooster(i, 5);
                gc.LoadLevel(n);
                yield return Frames(3);
                yield return WaitSettled(gc);
                var board = Board(gc);
                log.Append($"{board.SkewerCount} trays. ");

                // one real move, so Undo has something to undo
                var first = Solver.NextMove(board.Clone(), gc.moveRule);
                if (first.HasValue) { Tap(gc, first.Value.From, first.Value.Index); Tap(gc, first.Value.To, 0); }
                yield return Frames(2); yield return WaitSettled(gc);

                // --- the four boosters, through their buttons
                for (int pass2 = 0; pass2 < 4; pass2++)
                {
                    int i = new[] { 0, 2, 3, 1 }[pass2];
                    if (B(gc, "_won")) break;
                    yield return WaitSettled(gc);
                    int before = SaveData.Booster(i);
                    int traysBefore = Board(gc).SkewerCount;
                    var sw = Stopwatch.StartNew();
                    gc.ui.boosters[i].onClick.Invoke();
                    long pressMs = sw.ElapsedMilliseconds;
                    // wait for async results (Hint / Shuffle search on a worker thread)
                    float w = 0f;
                    while (w < 15f && (B(gc, "_hintSearching") || B(gc, "_shuffling"))) { w += Time.unscaledDeltaTime; yield return null; }
                    long totalMs = sw.ElapsedMilliseconds;
                    yield return Frames(2);
                    bool charged = SaveData.Booster(i) == before - 1;
                    string name = i switch { 0 => "Undo", 1 => "Hint", 2 => "Shuffle", _ => "Extra" };
                    string note = charged ? "ok" : "not used";
                    if (i == 3 && !charged && traysBefore >= gc.ui.grills.Length) note = "no room (6 trays)";
                    if (i == 3 && charged && Board(gc).SkewerCount != traysBefore + 1) { note = "CHARGED BUT NO TRAY"; ok = false; }
                    if (pressMs > FreezeMs) { note += $" FROZE {pressMs}ms"; ok = false; }
                    if (B(gc, "_hintSearching") || B(gc, "_shuffling")) { note += " STILL SEARCHING"; ok = false; }
                    if ((i == 1 || i == 2) && !charged && !B(gc, "_won")) { note += " (FAILED)"; ok = false; }
                    if (PopupOpen(gc) && !B(gc, "_won")) note += " [popup open]";
                    log.Append($"{name} {note} ({pressMs}/{totalMs}ms); ");
                    if (gc.ui.stuckPopup != null && gc.ui.stuckPopup.alpha > .5f) { log.Append("STUCK POPUP; "); ok = false; break; }
                }

                // --- finish the level with taps, from whatever board the boosters left
                int moves = 0;
                float limit = 0f;
                while (!B(gc, "_won") && moves < 250 && limit < 240f)
                {
                    yield return WaitSettled(gc);
                    if (B(gc, "_won")) break;
                    if (PopupOpen(gc)) { log.Append("popup during play; "); ok = false; break; }
                    var snap = Board(gc).Clone(); var rule = gc.moveRule;
                    // the game's own plan-following search (what Hint and autoplay use), so the line stays consistent
                    var smart = typeof(GameController).GetMethod("SmartNext", F);
                    var task = System.Threading.Tasks.Task.Run(() => (Move?)smart.Invoke(gc, new object[] { snap, rule, false }));
                    while (!task.IsCompleted) { limit += Time.unscaledDeltaTime; yield return null; }
                    if (!task.Result.HasValue) { log.Append("NO MOVE FOUND; "); ok = false; break; }
                    var m = task.Result.Value;
                    Tap(gc, m.From, m.Index); Tap(gc, m.To, 0);
                    moves++;
                    yield return Frames(2);
                }
                bool won = B(gc, "_won");
                if (!won) ok = false;
                if (_worstFrame > FreezeMs) { log.Append($"FREEZE {_worstFrame:F0}ms; "); ok = false; }
                log.Append(won ? $"WON in {moves} more moves" : $"NOT WON ({moves} moves, {limit:F0}s searching, popup {PopupOpen(gc)}, stuck {(gc.ui.stuckPopup != null && gc.ui.stuckPopup.alpha > .5f)})").Append($", worst frame {_worstFrame:F0}ms");
                if (ok) pass++; else fail++;
                Debug.Log("[PlayTest] " + (ok ? "OK   " : "FAIL ") + log);
                sum.AppendLine((ok ? "OK   " : "FAIL ") + log);
                yield return Frames(3);
            }
            Time.timeScale = oldTs; GameController.IgnoreBoosterLocks = false; GameController.ForceBoosters = null;
            Summary = $"{pass} ok, {fail} failed\n" + sum;
            Debug.Log($"[PlayTest] done: {pass} ok, {fail} failed");
            Running = false;
        }
    }
}
