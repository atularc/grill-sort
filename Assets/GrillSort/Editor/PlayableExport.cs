using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Playable-ad asset package for iKame's creative team (Workspace "SDK + Task": "Game assets for playable ads -> Drive:
    /// sprites/UI, audio, particles, materials, prefabs, scenes; strip scripts, keep .meta; only 1-2 levels, no full source").
    ///
    /// 1. Play mode, level on screen and settled: "Capture This Level" copies the whole Canvas as it looks right now, removes
    ///    every script that is not Unity's own (Image, TMP, Canvas, CanvasGroup, layouts stay), and saves it as a screen
    ///    prefab + piece prefabs (tray, customer, HUD, boosters, Well Done, hand, serve skewer) in Assets/PlayableExport/.
    ///    "Capture Levels 1 + 2" does both levels by itself.
    /// 2. Edit mode: "Export Package" makes one scene per captured level, adds the level's foods (+ sear / sauce / shadow),
    ///    the customers' blink frames, cook FX and the game sounds, checks nothing in it is a script, and writes
    ///    Build/Playable/SizzleStreakSort_Playable.unitypackage + README + a size report.
    /// Nothing in the game scene changes; Assets/PlayableExport/ is the only folder written.
    /// </summary>
    public static class PlayableExport
    {
        const string Dir = "Assets/PlayableExport";
        const string OutDir = "Build/Playable";
        const string Package = OutDir + "/SizzleStreakSort_Playable.unitypackage";
        const string GameScene = "Assets/GrillSort/Scenes/Game.unity";
        const string Art = "Assets/GrillSort/Art/";

        // GameUi fields whose objects are left out of the snapshot (menus, ads, debug, other screens)
        static readonly string[] DropFields =
        {
            "customBg", "cheatPanel", "cheatGate", "loading", "home", "pausePopup", "stuckPopup", "unlockPopup", "hardCard",
            "banner", "streakPopup", "updatePopup", "dailyPopup", "decorPopup", "messagePopup",
        };

        // pieces saved as their own prefabs: name -> GameUi field (array fields use the first active element)
        static readonly (string name, string field)[] Pieces =
        {
            ("Tray", "grills"), ("Customer", "customers"), ("WellDone", "winPopup"), ("TutorialHand", "handLayer"),
            ("ServeSkewer", "serveSkewer"), ("Tip", "tip"), ("Toast", "toast"),
        };

        // ------------------------------------------------------------------ 1. capture (Play mode)

        [MenuItem("Grill Sort/Playable/1. Capture This Level (Play mode)")]
        public static void CaptureMenu()
        {
            if (!EditorApplication.isPlaying) { Debug.LogError("[Playable] enter Play mode with the level on screen first"); return; }
            Debug.Log("[Playable] " + Capture());
        }

        [MenuItem("Grill Sort/Playable/1b. Capture Levels 1 + 2 (Play mode)")]
        public static void CaptureLevels12()
        {
            if (!EditorApplication.isPlaying) { Debug.LogError("[Playable] enter Play mode first"); return; }
            var gc = Object.FindFirstObjectByType<GameController>();
            // stepped by the Editor, not a coroutine on the game: LoadLevel stops every coroutine on GameController
            _run = CaptureRun(gc, new[] { 1, 2 }); _wakeAt = 0;
            EditorApplication.update -= Step; EditorApplication.update += Step;
        }

        public static string Status = "";
        static System.Collections.IEnumerator _run;
        static double _wakeAt;

        static void Step()
        {
            if (_run == null || !EditorApplication.isPlaying) { EditorApplication.update -= Step; _run = null; return; }
            if (EditorApplication.timeSinceStartup < _wakeAt) return;
            try
            {
                if (!_run.MoveNext()) { EditorApplication.update -= Step; _run = null; return; }
                if (_run.Current is float secs) _wakeAt = EditorApplication.timeSinceStartup + secs;
            }
            catch (Exception e) { Status = "error: " + e.Message; Debug.LogException(e); EditorApplication.update -= Step; _run = null; }
        }

        static System.Collections.IEnumerator CaptureRun(GameController gc, int[] levels)
        {
            foreach (var n in levels)
            {
                // the start-up loading screen must be gone first: LoadLevel stops the coroutine that fades it out
                Status = "waiting for the loading screen";
                for (int i = 0; i < 600 && gc.ui.loading != null && gc.ui.loading.gameObject.activeInHierarchy && gc.ui.loading.alpha > .01f; i++) yield return .1f;
                Status = "loading level " + n;
                gc.LoadLevel(n);   // progress is only saved on a win
                yield return 1f;
                // wait until the loading screen is gone and the level has settled (customers in, food on the skewers) for 2 s;
                // the Editor runs the game slowly when it is in the background, so no fixed wait
                for (int i = 0; i < 150 && gc.ui.loading != null && gc.ui.loading.gameObject.activeInHierarchy && gc.ui.loading.alpha > .01f; i++) yield return .1f;
                var settling = typeof(GameController).GetProperty("Settling", BindingFlags.Instance | BindingFlags.NonPublic);
                float calm = 0f;
                for (int i = 0; i < 600 && calm < 2f; i++)
                {
                    yield return .1f;
                    bool busy = settling != null && (bool)settling.GetValue(gc);
                    bool peopleIn = gc.ui.customers.Where(c => c != null && c.gameObject.activeInHierarchy).All(c => c.bubble == null || c.bubble.localScale.x > .5f);
                    calm = !busy && peopleIn ? calm + .1f : 0f;
                }
                yield return 1.5f;
                Status = Capture();
                Debug.Log("[Playable] " + Status);
            }
            Status = "done";
        }

        static string Capture()
        {
            var gc = Object.FindFirstObjectByType<GameController>();
            var ui = gc.ui;
            var canvas = ui.gameObject;
            int level = (int)typeof(GameController).GetField("_levelNumber", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gc);
            string levelDir = $"{Dir}/Level{level}";
            Directory.CreateDirectory(levelDir);

            // copy under an inactive parent, so none of the copied scripts wake up
            var holder = new GameObject("PlayableHolder"); holder.SetActive(false);
            var clone = Object.Instantiate(canvas, holder.transform);
            clone.name = "Canvas";
            try
            {
                // find every twin BEFORE anything is deleted (deleting shifts the sibling indices the lookup uses)
                var drop = new List<Transform>();
                foreach (var f in DropFields)
                {
                    var c = Field(ui, f) as Component;
                    var twin = c != null ? Twin(canvas.transform, clone.transform, c.transform) : null;
                    if (twin != null) drop.Add(twin);
                }
                var pieceTwins = new List<(string, Transform)>();
                foreach (var (name, field) in Pieces)
                {
                    var c = FirstActive(Field(ui, field));
                    var twin = c != null ? Twin(canvas.transform, clone.transform, c.transform) : null;
                    if (twin != null) pieceTwins.Add((name, twin));
                }
                AddPiece(pieceTwins, "HUD_LevelText", canvas, clone, ui.levelText);
                AddPiece(pieceTwins, "HUD_OrdersPill", canvas, clone, ui.ordersText != null ? ui.ordersText.transform.parent : null);
                AddPiece(pieceTwins, "HUD_CoinPill", canvas, clone, ui.coinText != null ? ui.coinText.transform.parent : null);
                if (ui.boosters != null && ui.boosters.Length > 0) AddPiece(pieceTwins, "BoosterBar", canvas, clone, ui.boosters[0].transform.parent);
                // leave out menus, ads, debug and other screens
                foreach (var t in drop) if (t != null) Object.DestroyImmediate(t.gameObject);

                int removed = StripScripts(clone);
                // the snapshot keeps the screen exactly as it was; anchors/positions were set by the game at 1080 wide
                var cv = clone.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;

                // the tutorial hand is caught mid-loop (with a ghost piece): off in the screen, it has its own prefab
                var handTwin = pieceTwins.FirstOrDefault(p => p.Item1 == "TutorialHand").Item2;
                if (handTwin != null) handTwin.gameObject.SetActive(false);
                var screenPath = $"{levelDir}/Screen_Level{level}.prefab";
                PrefabUtility.SaveAsPrefabAsset(clone, screenPath);
                Directory.CreateDirectory($"{Dir}/Pieces");
                foreach (var (name, t) in pieceTwins)
                {
                    if (t == null) continue;
                    var copy = Object.Instantiate(t.gameObject, holder.transform);
                    copy.name = name; copy.SetActive(true);
                    var rt = copy.transform as RectTransform;
                    if (rt != null) { rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.anchoredPosition = Vector2.zero; }
                    PrefabUtility.SaveAsPrefabAsset(copy, $"{Dir}/Pieces/{name}.prefab");
                    Object.DestroyImmediate(copy);
                }

                // what this level uses, for the export step
                var lv = typeof(GameController).GetField("_level", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gc) as LevelData;
                var foods = new HashSet<int>();
                if (lv != null)
                {
                    foreach (var x in lv.cells) if (x >= 0) foods.Add(x);
                    foreach (var x in lv.orders) if (x >= 0) foods.Add(x);
                    foreach (var x in lv.queueCells) if (x >= 0) foods.Add(x);
                    foreach (var x in lv.queueOrders) if (x >= 0) foods.Add(x);
                }
                var people = new HashSet<string>();
                foreach (var img in canvas.GetComponentsInChildren<Image>(true))
                    if (img.sprite != null && AssetDatabase.GetAssetPath(img.sprite).Contains("Customers")) people.Add(PersonName(img.sprite.name));
                var art = gc.art;
                File.WriteAllText($"{levelDir}/uses.txt",
                    "foods=" + string.Join(",", foods.Where(i => i < art.foods.Length).Select(i => art.foods[i].name)) + "\n" +
                    "people=" + string.Join(",", people) + "\n" +
                    $"screen={Screen.width}x{Screen.height}\n");
                AssetDatabase.Refresh();
                return $"level {level} at {Screen.width}x{Screen.height}: {screenPath}, {pieceTwins.Count} pieces, {removed} scripts removed, foods {foods.Count}, people {people.Count}";
            }
            finally { Object.DestroyImmediate(holder); }
        }

        static void AddPiece(List<(string, Transform)> list, string name, GameObject canvas, GameObject clone, Component c)
        {
            if (c == null) return;
            var t = Twin(canvas.transform, clone.transform, c.transform);
            if (t != null) list.Add((name, t));
        }

        static string PersonName(string sprite)
        {
            foreach (var cut in new[] { "_body", "_head", "_blink", "_happy", "_angry" })
            {
                int i = sprite.IndexOf(cut, StringComparison.Ordinal);
                if (i > 0) return sprite.Substring(0, i);
            }
            return sprite;
        }

        static object Field(object o, string name) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(o);

        static Component FirstActive(object v)
        {
            if (v is Component c) return c;
            if (v is Array a)
            {
                Component first = null;
                foreach (var e in a) if (e is Component ce && ce != null) { first ??= ce; if (ce.gameObject.activeInHierarchy) return ce; }
                return first;
            }
            return null;
        }

        /// <summary>The object in the copy at the same path as <paramref name="t"/> in the original.</summary>
        static Transform Twin(Transform root, Transform cloneRoot, Transform t)
        {
            if (t == root) return cloneRoot;
            var idx = new List<int>();
            for (var x = t; x != null && x != root; x = x.parent) idx.Add(x.GetSiblingIndex());
            if (t != root && !t.IsChildOf(root)) return null;
            var cur = cloneRoot;
            for (int i = idx.Count - 1; i >= 0; i--)
            {
                if (idx[i] >= cur.childCount) return null;
                cur = cur.GetChild(idx[i]);
            }
            return cur;
        }

        /// <summary>Removes every MonoBehaviour that is not Unity's own (UnityEngine.* / TMPro) and any missing script.</summary>
        static int StripScripts(GameObject root)
        {
            int n = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                bool any = false;
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || Allowed(mb.GetType())) continue;
                    Object.DestroyImmediate(mb); n++; any = true;
                }
                if (!any) break;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            return n;
        }

        static bool Allowed(Type t)
        {
            var ns = t.Namespace ?? "";
            return ns.StartsWith("UnityEngine") || ns.StartsWith("TMPro");
        }

        // ------------------------------------------------------------------ 2. export (Edit mode)

        [MenuItem("Grill Sort/Playable/2. Export Package")]
        public static void Export()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Playable] stop Play mode first"); return; }
            Debug.Log("[Playable] " + ExportPackage());
        }

        public static string ExportPackage()
        {
            var levelDirs = Directory.Exists(Dir) ? Directory.GetDirectories(Dir, "Level*").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray() : new string[0];
            if (levelDirs.Length == 0) return "nothing captured yet: run 1. Capture first";

            var art = AssetDatabase.LoadAssetAtPath<GameArt>("Assets/GrillSort/Data/GameArt.asset");
            var extras = new HashSet<string>();
            var prev = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            foreach (var ld in levelDirs)
            {
                var screen = Directory.GetFiles(ld, "Screen_*.prefab").FirstOrDefault()?.Replace('\\', '/');
                if (screen == null) continue;
                string tag = Path.GetFileName(ld);
                // one scene per level: camera + event system + the screen
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(38, 20, 10, 255);
                camGo.transform.position = new Vector3(0, 0, -10);
                new GameObject("EventSystem", typeof(EventSystem));   // add the input module your project uses
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(screen));
                EditorSceneManager.SaveScene(scene, $"{ld}/Playable_{tag}.unity");

                // the level's foods (all their looks) and people (blink frames)
                var uses = File.Exists($"{ld}/uses.txt") ? File.ReadAllLines($"{ld}/uses.txt") : new string[0];
                foreach (var line in uses)
                {
                    var kv = line.Split('=');
                    if (kv.Length < 2 || kv[1].Length == 0) continue;
                    foreach (var name in kv[1].Split(','))
                    {
                        if (kv[0] == "foods")
                        {
                            var f = art.foods.FirstOrDefault(x => x.name == name);
                            if (f == null) continue;
                            foreach (var s in new[] { f.grilled, f.shadow, f.sear, f.sauce }) AddAsset(extras, s);
                        }
                        else if (kv[0] == "people")
                        {
                            foreach (var g in AssetDatabase.FindAssets(name + " t:Sprite", new[] { Art + "V2" }))
                            {
                                var p = AssetDatabase.GUIDToAssetPath(g);
                                var fn = Path.GetFileNameWithoutExtension(p);
                                if (fn == name || fn.StartsWith(name + "_")) extras.Add(p);
                            }
                        }
                    }
                }
            }

            // cook show sprites (flames, bottle), emotes, and the game sounds
            var cookDir = Art + "V2/CookFx";
            if (Directory.Exists(cookDir))
                foreach (var p in Directory.GetFiles(cookDir, "*.png", SearchOption.TopDirectoryOnly)) extras.Add(p.Replace('\\', '/'));
            foreach (var s in new[] { art.emoteHeart, art.emoteYummy }) AddAsset(extras, s);
            foreach (var fi in typeof(GameArt).GetFields())
            {
                if (fi.FieldType == typeof(AudioClip)) AddAsset(extras, fi.GetValue(art) as Object);
                else if (fi.FieldType == typeof(AudioClip[]) && fi.Name == "drops")
                    foreach (var c in (AudioClip[])fi.GetValue(art) ?? new AudioClip[0]) AddAsset(extras, c);
            }
            extras.RemoveWhere(p => p.Contains("Music") && art.music != null && p != AssetDatabase.GetAssetPath(art.music));

            File.WriteAllText($"{Dir}/README.md", Readme(levelDirs));
            AssetDatabase.Refresh();

            // everything under PlayableExport + extras + what they use, minus any code
            var roots = AssetDatabase.FindAssets("", new[] { Dir }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !AssetDatabase.IsValidFolder(p)).Concat(extras).Distinct().ToArray();
            var all = AssetDatabase.GetDependencies(roots, true)
                .Where(p => !p.EndsWith(".cs") && !p.EndsWith(".asmdef") && !p.EndsWith(".dll") && !p.EndsWith(".asmref"))
                .Where(p => p.StartsWith("Assets/"))
                .Distinct().ToList();
            // shaders #include helper files that are not asset dependencies (TMP_SDF-Mobile needs TMPro_Properties.cginc)
            foreach (var sh in all.Where(p => p.EndsWith(".shader")).ToArray())
                foreach (var inc in Directory.GetFiles(Path.GetDirectoryName(sh)).Where(f => f.EndsWith(".cginc") || f.EndsWith(".hlsl")))
                    all.Add(inc.Replace('\\', '/'));
            all = all.Distinct().OrderBy(p => p).ToList();

            Directory.CreateDirectory(OutDir);
            AssetDatabase.ExportPackage(all.ToArray(), Package, ExportPackageOptions.Default);
            File.Copy($"{Dir}/README.md", OutDir + "/README.md", true);

            // size report
            long total = 0;
            var sb = new StringBuilder("Sizzle Streak Sort playable package: files (source size on disk)\n\n");
            foreach (var g in all.GroupBy(p => Path.GetExtension(p).ToLowerInvariant()).OrderBy(g => g.Key))
            {
                long sz = g.Sum(p => File.Exists(p) ? new FileInfo(p).Length : 0);
                total += sz;
                sb.AppendLine($"{g.Key,-8} {g.Count(),4} files  {sz / 1024f / 1024f,7:0.00} MB");
            }
            sb.AppendLine($"\ntotal    {all.Count,4} files  {total / 1024f / 1024f,7:0.00} MB\n");
            foreach (var p in all) sb.AppendLine(p);
            File.WriteAllText(OutDir + "/contents.txt", sb.ToString());

            if (!string.IsNullOrEmpty(prev)) EditorSceneManager.OpenScene(prev);
            long pkg = File.Exists(Package) ? new FileInfo(Package).Length : 0;
            return $"{Package}: {all.Count} files, {pkg / 1024f / 1024f:0.0} MB package; list in {OutDir}/contents.txt";
        }

        static void AddAsset(HashSet<string> set, Object o)
        {
            if (o == null) return;
            var p = AssetDatabase.GetAssetPath(o);
            if (!string.IsNullOrEmpty(p)) set.Add(p);
        }

        static string Readme(string[] levelDirs) =>
$@"# Sizzle Streak Sort - playable ad assets

Assets for {levelDirs.Length} level(s), taken from the game exactly as it looks on a 1080x1920 portrait screen.
No game code is included: every object keeps only Unity's own components (Canvas, Image, TextMeshPro, CanvasGroup,
layout groups). All files keep their .meta, so references work after import.

## What's inside
- `PlayableExport/Level1`, `Level2`: `Playable_LevelN.unity` (open this) and `Screen_LevelN.prefab` = the whole screen:
  background, customers with order bubbles, counter, grills with skewers and food, HUD, booster bar. Popups that are
  hidden in the scene (Well Done, tutorial hand, tip, toast) are in it too, switched off.
- `PlayableExport/Pieces`: single prefabs of the main parts: Tray (grill + skewer + food slots), Customer (body, head,
  eyes, order bubble), HUD pills, BoosterBar, WellDone, TutorialHand, ServeSkewer, Tip, Toast.
- `GrillSort/Art/...`: the sprites these use, plus each level's foods with their sear / sauce looks, the customers'
  blink frames and the cook-show flames and sauce bottle.
- `GrillSort/Audio/...`: pick, drop (3), invalid, sizzle, serve, coin, win, click, pop, star, whoosh, popup, music.
- Font: M PLUS Rounded 1c Black (SIL Open Font License) as a TextMeshPro font asset (needs TMP Essentials).

## Setup
Unity 6 (6000.3) or newer with the Unity UI package (com.unity.ugui, it includes TextMeshPro).
If the texts don't show, import TextMeshPro's essentials once: Window > TextMeshPro > Import TMP Essential Resources.
Captured on a 1080x1920 screen: preview it in a 1080x1920 (9:16) Game view. Canvas: Screen Space Overlay, Scale With Screen Size 1080x1920,
match width. The EventSystem has no input module: add the one your project uses.

## How the game plays (what to rebuild)
- Each grill holds one skewer; food hangs from the top. Drag any piece: it and every piece below it move together.
- A drop is allowed when the target skewer is empty or its bottom piece is the same food, and the group fits (4 pieces).
- A skewer with 4 of the customer's food is served: cook show, the skewer flies to the customer's plate, the bubble
  shows a check, the customer leaves and the next one steps up. Level 1 = 2 customers, tutorial hand on.

## Motion (from the game code; times in seconds)
- Pick up: piece lifts 70 px over 0.16, grill glow fades in 0.18.
- Drop: flight 0.36 (arc), land 0.22 ease-in, then a bounce (scale 1.16, 0.26). Several pieces: 0.12 apart, the drop
  sound rises in pitch each time.
- Wrong drop: grill shakes 8 px for 0.2 + invalid sound.
- Serve: cook show ~1.75 (flames flare under each piece bottom-up on each fan stroke, then the sauce bottle tips and
  glazes them), skewer lifts, turns flat and shrinks into the customer's plate; customer leaves (bubble 0.2, body down
  0.3 ease-in); next customer rises 0.35 (overshoot), bubble pops 0.3 (overshoot).
- Orders bar fills in 0.4 (ease-out); the orders pill bounces (1.14, 0.3).
- Customers blink every 2.2-5.5 s (frames 1-2-3-3-2-1, 35 ms each).
";
    }
}
