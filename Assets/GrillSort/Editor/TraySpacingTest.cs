using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Tray spacing test (user 2026-12-09: "the spacing at the top and the bottom should be same and even, also equal
    /// spacing between the food items for all phones and all levels ... this test is very important").
    /// In Play mode, for every screen size in <see cref="Screens"/> and every level: loads the level and, for every tray
    /// filled to its capacity, measures in SCREEN PIXELS the gap from the grate's top edge to the first piece, the gaps
    /// between pieces and the gap from the last piece to the grate's bottom edge. Piece extents come from each food
    /// sprite's own alpha bounds (read from the PNG here, not from the game's data) times its drawn size; the grate edges
    /// come from the tray art (rows 80..1410 of tray_wood_fire_dim_front.png, 1540 tall).
    /// Fails when the gaps of one tray differ by more than <see cref="TolPx"/> or any gap is under <see cref="MinPx"/>.
    /// Logs "[Spacing]" lines; the summary is in <see cref="Summary"/>.
    /// </summary>
    public static class TraySpacingTest
    {
        public const float TolPx = 1.5f, MinPx = 6f;
        const float TrayArtH = 1540f, GrateTopRow = 80f, GrateBottomRow = 1410f;
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        public static readonly Vector2Int[] Screens =
        {
            new Vector2Int(720, 1280), new Vector2Int(1080, 1920), new Vector2Int(1080, 2340), new Vector2Int(1080, 2400),
            new Vector2Int(1170, 2532), new Vector2Int(1440, 3200), new Vector2Int(1536, 2048), new Vector2Int(1668, 2388),
        };
        public static string Summary = "";
        public static bool Running;

        [MenuItem("Grill Sort/Test/Tray Spacing Test (all phones + levels, Play mode)")]
        static void Menu()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Spacing] enter Play mode first"); return; }
            Run(1, GrillSortLevels.LevelCount);
        }

        public static void Run(int from, int to)
        {
            var gc = Object.FindFirstObjectByType<GameController>();
            Running = true; Summary = "";
            gc.ui.StartCoroutine(RunAll(gc, from, to));   // on the UI object: LoadLevel's StopAllCoroutines can't end it
        }

        static IEnumerator RunAll(GameController gc, int from, int to)
        {
            var load = typeof(GameController).GetMethod("LoadLevel", F);
            var share = new Dictionary<Sprite, float>();
            var lift = new Dictionary<Sprite, float>();   // visible part's centre above the image centre (share of height)
            var sb = new StringBuilder();
            int fails = 0, trays = 0;
            foreach (var res in Screens)
            {
                PlayModeWindow.SetCustomRenderingResolution((uint)res.x, (uint)res.y, $"spacing {res.x}x{res.y}");
                yield return null; yield return null; yield return null;
                float worst = 0f, minGap = float.MaxValue; string worstAt = "", minAt = "";
                for (int L = from; L <= to; L++)
                {
                    load.Invoke(gc, new object[] { L });
                    gc.ui.layout.Apply();
                    int cap = GrillView.Capacity;
                    foreach (var gv in gc.ui.grills)
                    {
                        if (gv == null || !gv.gameObject.activeInHierarchy) continue;
                        var st = gv.Shown;
                        if (st == null || st.Length < 1 || cap < 1) continue;
                        bool full = st.Length >= cap;   // a partly filled tray hangs from the top: its bottom gap is free
                        int n = Mathf.Min(st.Length, cap);
                        trays++;
                        var g = gv.grill.rectTransform; float H = g.rect.height, s = g.lossyScale.y, cy = g.anchoredPosition.y;
                        float gTop = cy + H * .5f - H * GrateTopRow / TrayArtH, gBot = cy + H * .5f - H * GrateBottomRow / TrayArtH;
                        var gaps = new List<float>();
                        float prevBottom = gTop;
                        for (int i = 0; i < n; i++)
                        {
                            // a "?" piece shows its foil, not the food: measure what is drawn
                            bool foil = gv.foils != null && i < gv.foils.Length && gv.foils[i].gameObject.activeSelf;
                            var img = foil ? gv.foils[i] : gv.foods[i]; var rt = img.rectTransform;
                            if (!share.TryGetValue(img.sprite, out float sh))
                                { share[img.sprite] = sh = GrillSortSetup.VisibleShare(AssetDatabase.GetAssetPath(img.sprite), out float lf); lift[img.sprite] = lf; }
                            float c = GrillView.SlotY[i] + rt.anchoredPosition.y + lift[img.sprite] * rt.rect.height, h = rt.rect.height * sh;
                            gaps.Add((prevBottom - (c + h * .5f)) * s);
                            prevBottom = c - h * .5f;
                        }
                        if (full) gaps.Add((prevBottom - gBot) * s);
                        else if (prevBottom < gBot) gaps.Add((prevBottom - gBot) * s);   // a partial tray must still end above the rim
                        float mx = float.MinValue, mn = float.MaxValue;
                        foreach (var x in gaps) { mx = Mathf.Max(mx, x); mn = Mathf.Min(mn, x); }
                        string at = $"L{L} tray {gv.index} [{string.Join(", ", gaps.ConvertAll(x => x.ToString("F1")))}]";
                        if (mx - mn > worst) { worst = mx - mn; worstAt = at; }
                        if (mn < minGap) { minGap = mn; minAt = at; }
                        if (mx - mn > TolPx || mn < MinPx) { fails++; Debug.LogWarning($"[Spacing] {res.x}x{res.y} FAIL {at}"); }
                    }
                }
                string line = $"{res.x}x{res.y}: worst spread {worst:F2} px ({worstAt}), smallest gap {minGap:F1} px ({minAt})";
                sb.AppendLine(line); Debug.Log("[Spacing] " + line);
            }
            PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "1080x1920");
            Summary = $"{(fails == 0 ? "PASS" : $"FAIL x{fails}")}: {trays} full trays, levels {from}-{to}, {Screens.Length} screens\n" + sb;
            Debug.Log("[Spacing] " + Summary);
            Running = false;
        }
    }
}
