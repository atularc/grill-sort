using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;
using static GrillSort.EditorTools.UiKit;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// "Grill Sort > Run Full Setup": wires the GameArt asset, makes the TMP font assets, sprite atlases and
    /// texture settings, and authors the whole Game scene (every Canvas object lives in the scene; nothing is
    /// created or loaded at runtime).
    /// </summary>
    public static class GrillSortSetup
    {
        const string Root = "Assets/GrillSort/";
        const string Art = Root + "Art/";
        const string Data = Root + "Data/";
        const string ScenePath = Root + "Scenes/Game.unity";

        static readonly Color Brown = new Color32(92, 46, 18, 255);
        static readonly Color Cream = new Color32(255, 246, 225, 255);
        static readonly Color Navy = new Color32(28, 46, 104, 255);   // tutorial banner text (like the reference)

        static Material _matS08Title, _matS08Green, _matS08Brown, _matS08Red;
        static Material _matPraise, _matPlain, _matTitleOutline, _matBrownOutline, _matGreenOutline, _matPurpleOutline, _matRedOutline, _matBlueOutline, _matNavyOutline, _matHudOutline;
        static GameArt _art;

        [MenuItem("Grill Sort/Run Full Setup", priority = 0)]
        public static void RunFullSetup()
        {
            if (!EnsureTmpEssentials()) return;
            ConfigureTextures();
            ConfigureAudio();
            MakeFonts();
            _art = MakeGameArt();
            var bank = MakeLevelBank();
            LayoutKeeper.BeforeBuild();   // remember hand-made layout tweaks in the current Game scene
            BuildScene(bank);
            LayoutKeeper.AfterBuild();    // ... and put them back on top of the rebuilt scene
            MakeAtlases();                // from what the scene really uses (build size)
            ConfigureProject();
            AssetDatabase.SaveAssets();
            Debug.Log("[Grill Sort] Full setup done. Scene: " + ScenePath + (bank.levels.Count == 0 ? "  (No levels yet: run Grill Sort > Bake And Verify Levels)" : $"  ({bank.levels.Count} levels)"));
        }

        // ------------------------------------------------------------------ TMP essentials
        static bool EnsureTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return true;
            Debug.Log("[Grill Sort] Importing TMP Essential Resources (TextMeshPro needs them). Run the setup again when the import finishes.");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            return false;
        }

        // ------------------------------------------------------------------ textures
        static void ConfigureTextures()
        {
            var borders = new Dictionary<string, Vector4>
            {
                { Art + UiDir + "Panels/bar_hud.png", new Vector4(130, 0, 130, 0) },
                { Art + UiDir + "Buttons/btn_green.png", new Vector4(110, 0, 110, 0) },
                { Art + UiDir + "Buttons/btn_orange.png", new Vector4(110, 0, 110, 0) },
                { Art + UiDir + "Buttons/btn_red.png", new Vector4(110, 0, 110, 0) },
                { Art + "Generated/" + BarFill, new Vector4(52, 0, 52, 0) },
                { Art + "Generated/rounded.png", new Vector4(50, 50, 50, 50) },
                // popup frame: ribbon + top bolts / bottom bolts + checkered trim stay fixed, the plain wood + cream middle
                // stretches, so a popup can be taller than the art with even padding (Popup(height))
                { Art + UiDir + "Panels/popup_panel.png", new Vector4(120, 200, 120, 300) },
                { Art + "Generated/card_cream.png", new Vector4(72, 72, 72, 72) },
                // skewer (97x1869): ring + collar (top 205 px) and the point (bottom 160 px) keep their shape, only the
                // shaft stretches, so a longer tray skewer or a short order skewer never squashes the ring (2026-12-16)
                { Art + V2 + "Board/skewer_v2.png", new Vector4(0, 160, 0, 205) },
            };
            // v2 kit borders (left, bottom, right, top), written by Tools/ArtPipeline/make_ui_v2.py
            foreach (var kit in new[] { V2Ui, V2UiRef, V2UiKit })
            {
                string bj = Art + kit + "borders.json";
                if (File.Exists(bj))
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(bj),
                        "\"([^\"]+)\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]"))
                        borders[Art + kit + m.Groups[1].Value] = new Vector4(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value));
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                if (borders.TryGetValue(path, out var b) && ti.spriteBorder != b) { ti.spriteBorder = b; dirty = true; }
                // 9-sliced / stretched sprites are packed untrimmed (Full Rect): the atlas trims transparent margins, but a
                // sliced Image still draws the whole rect, so the cut-off margin sampled the atlas padding, which holds the
                // neighbours' edge colours (purple/navy lines above the HUD pills, 2026-11-21)
                if (borders.ContainsKey(path) || path.EndsWith("/bar_track.png") || path.EndsWith("/bar_track_clean.png"))
                {
                    var st = new TextureImporterSettings();
                    ti.ReadTextureSettings(st);
                    if (st.spriteMeshType != SpriteMeshType.FullRect) { st.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(st); dirty = true; }
                }
                bool isBg = path.Contains("/Backgrounds/") || path.Contains("/Loading/keyart");   // full-screen art: up to 2048
                int max = isBg ? 2048 : path.Contains("/Shadows") ? 256 : 1024;
                if (path.Contains("/Board/")) max = 2048;
                if (path.Contains("/V2/Customers")) max = 512;    // build size: people are drawn ~360 px tall at most
                if (path.Contains("/V2/Board/") || path.Contains("/Generated/tray_coal") || path.Contains("/Generated/tray_wood_fire")) max = 2048;   // tray art is 1540 tall
                if (ti.maxTextureSize != max) { ti.maxTextureSize = max; dirty = true; }
                // atlased sprites stay uncompressed at the source; the atlas compresses them (ASTC on mobile)
                bool atlased = IsAtlased(path);
                var comp = atlased ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
                if (ti.textureCompression != comp) { ti.textureCompression = comp; dirty = true; }
                foreach (var plat in new[] { "Android", "iPhone" })
                {
                    var ps = ti.GetPlatformTextureSettings(plat);
                    var fmt = isBg ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6;
                    if (atlased)
                    {
                        if (ps.overridden) { ps.overridden = false; ti.SetPlatformTextureSettings(ps); dirty = true; }
                    }
                    else if (!ps.overridden || ps.format != fmt || ps.maxTextureSize != max)
                    {
                        ps.overridden = true; ps.format = fmt; ps.maxTextureSize = max;
                        ti.SetPlatformTextureSettings(ps); dirty = true;
                    }
                }
                if (dirty) ti.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ audio import (small build)
        static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio/SFX", Root + "Audio/Music" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = AssetImporter.GetAtPath(path) as AudioImporter;
                if (ai == null) continue;
                bool isMusic = path.Contains("/Music/");
                var st = ai.defaultSampleSettings;
                // effects: mono, decompressed in memory (instant, no CPU while playing); music: streamed from disk
                st.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                st.compressionFormat = AudioCompressionFormat.Vorbis;
                st.quality = isMusic ? .45f : .7f;
                st.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
                ai.defaultSampleSettings = st;
                ai.forceToMono = !isMusic;
                ai.loadInBackground = isMusic;
                ai.SaveAndReimport();
            }
        }

        // Cartoon art set (client direction 2026-11-18). The old realistic Food/Grilled, Customers (animals) and
        // grill/skewer art stays in the project, unused.
        /// <summary>Message strip (tips + toasts) just above the booster tiles (tile centre 130, half height ~85).</summary>
        // v2 (2026-12-04): banner ad strip at the bottom of every screen (Skewer Jam), booster row just above it, the
        // message strip above the boosters (it may overlap the empty bottom end of the trays while it shows)
        public const float BannerH = 200f, BoosterRowY = 110f;
        /// <summary>v2.1 waiting customers shown at the left (x in the customers layer, body box size).</summary>
        public const int QueueShown = 2;
        static float[] QueueX => CustomerView.QueueX;
        public const float QueueBody = 270f;   // queue faces ~60% of the row, a step lower and dimmed (Foodie Fever; user 2026-12-05)
        public const float QueueSink = 30f;
        // Popup type scale (user 2026-12-13: "check the theories for the size, check other games"): one modular scale,
        // ratio 1.25 (major third) from a 46 px body: 37 small (version, links) / 46 body + tile labels / 72 button labels /
        // 90 titles, the same on every popup. Checked against Foodie Fever's shipped popup (ff2.jpg, cap heights, Fredoka
        // cap = 0.70 em): body cap 3.6% of the window (ours 3.6%), button cap 31% of the pill (ours 29%), title cap 46% of
        // a slim ~4:1 plaque (ours 64 / 140). Button labels shrink only to keep 80% of the pill width.
        const float ButtonFont = 72f / 191f, TypeTitle = 103f, TypeBody = 46f, TypeSmall = 37f;
        /// <summary>Teal kit text colour on the cream well / turquoise face (mockup labels: near-black navy).</summary>
        static readonly Color32 PopupInk = new Color32(16, 30, 48, 255);
        /// <summary>Hard start card: centre y (safe-area px from the middle), panel width, the "x2" chip on the band.</summary>
        const float HardCardY = 60f, HardPanelW = 900f, HardCoinsX = 430f;
        /// <summary>Kokoro voice folder under Audio/Voice (af_heart = warm, af_nicole = softer and closer).</summary>
        // af_heart_fx = Kokoro af_heart re-sung with a performed pitch curve + a kalimba run + room (make_praise_voice_fx.py);
        // the plain reads are in af_heart / af_nicole
        const string PraiseVoice = "af_heart_fx";
        static readonly string[] PraiseVoiceFiles =
        {
            "yummy", "tasty", "juicy", "so_good", "delicious", "finger_licking", "sizzling", "hot_stuff",
            "smokin", "sensational", "five_stars", "spectacular", "on_fire", "red_hot", "grill_master", "top_chef",
        };
        static readonly Color QueueTint = new Color(.74f, .76f, .84f, 1f);   // waiting people read as "behind", not as orders
        const float MsgW = 860f, MsgH = 96f, MsgY = BannerH + BoosterRowY + 150f;
        // Final food (2026-11-18): Aaron chose style B and asked for less shine. FoodFinal_v2 = half the shine (STYLE=FINAL2);
        // FoodFinal (v1, shine removed: user found it too matte) is the backup.
        // FoodCartoon (A), FoodCartoonB, FoodCartoonC stay on disk as unused alternatives.
        // FoodFinal_v3 (2026-11-19): Aaron's sign-off note, grill marks softer and lighter, none on some foods
        // (Tools/ArtPipeline/soften_marks.py). FoodFinal_v2 is the backup.
        // CustomersPeople_v2 (2026-11-21, Aaron: characters' style off from the rest, head sizes vary): redrawn in the food's
        // style and normalised to one face size / eye line (Tools/ArtPipeline/cut_people_v2.py). CustomersPeople = backup.
        // CustomersPeople_v4 (2026-11-23, "people are in the air"): v3 with every bust reaching the sprite bottom (extend_people_v4.py)
        // CustomersPeople_v3 (2026-11-23): the same 8 people with three moods each, drawn as one picture per person
        // (<name>.png waiting, <name>_happy.png, <name>_angry.png; Tools/ArtPipeline/cut_people_v3.py). v2 = backup.
        const string FoodDir = "FoodFinal_v3/Grilled/", ShadowDir = "Generated/ShadowsFinal/", CustomerDir = "CustomersPeople_v4/";
        // Raw stage (2026-11-23, cooking stages as the hook): FoodRaw_v1 in the game food's style (Tools/ArtPipeline/cut_food_v5.py).
        // The old stylized-realistic Food/Raw + Food/Medium stay on disk, unused (no Medium in the cartoon set: raw -> grilled).
        const string RawDir = "FoodRaw_v1/Raw/", RawShadowDir = "Generated/ShadowsRaw_v1/", MetaDir = "Meta/";
        // per-food replacements (2026-11-21, Aaron: tomato "too juicy, not quite like a grilled tomato yet"): a food found
        // here is used instead of the FoodDir one, with its shadow from FoodOverrideShadowDir (Tools/ArtPipeline/cut_tomato_v4.py)
        // FoodFinal_v5 (2026-11-23, review: squid, bacon and beef read as uncooked in play): clearly cooked redraws,
        // softened marks (cut_food_v5.py). Checked first, then v4 (tomato).
        static readonly (string food, string shadow)[] FoodOverrides =
        {
            ("FoodFinal_v5/Grilled/", "Generated/ShadowsFinal_v5/"),
            ("FoodFinal_v4/Grilled/", "Generated/ShadowsFinal_v4/"),
        };
        static readonly string[] CustomerNames = { "grandpa", "ponytail", "redhead", "curly", "dad", "grandma", "pigtails", "quiff" };

        // UI_Soft (2026-11-21): Aaron asked for a softer, less glossy UI ("still 3D cartoon"): the glare is toned down
        // by Tools/ArtPipeline/soften_ui.py. Art/UI/ (and Generated/bar_fill.png) stay as the glossy backups.
        const string UiDir = "UI_Soft/", BarFill = "bar_fill_soft.png";

        // ---- Art direction v2 (2026-12-04, Aaron: art + GUI to Skewer Jam's level, Korean BBQ; Docs/ArtDirection-v2.md).
        // Game-ready sprites from Tools/ArtPipeline/make_v2_game_art.py (+ make_ui_v2.py). The old sets stay on disk.
        const string V2 = "V2/", V2Ui = V2 + "UI/";
        // Popup kit in the user's reference style, "Reference Blue" (user 2026-12-05: "implement 1 for all popups"):
        // blue panel + cream rim, yellow-orange header tab, red round close (paper clip removed, user 2026-12-05), blue toggle tiles, chunky
        // buttons. Same file names as the v2 kit; popups read it first. Made by Tools/ArtPipeline/make_ui_ref.py.
        const string V2UiRef = V2 + "UI_Ref/";
        // Popup kit "Teal" (user pick 2026-12-13: "exact like this ... all popups the same", local Qwen-Image mockup
        // ArtSource/V2/settings_final/S_teal_raw.png, its gingham clip left out): turquoise window, cream rim, coral-red
        // title plaque, blue toggle tiles in a cream well, green / orange pill buttons. Same file names again; read
        // before UI_Ref. Made by Tools/ArtPipeline/make_ui_teal.py. (UI_S03, the orange kit, stays on disk unused.)
        const string V2UiKit = V2 + "UI_S08/";   // S08 mockup cut 1:1 (Tools/ArtPipeline/cut_ui_s08.py); UI_Teal / UI_S03 moved out 2026-12-13 (../GrillSort_removed_2026-12-13)
        // Korean skewer foods drawn over existing food ids (same colour family / look-alike group), so the 50 baked levels,
        // the solver and the level curve stay exactly as they are; the other ids keep their FoodFinal art.
        static readonly Dictionary<string, string> KoreanSkin = new Dictionary<string, string>
        {
            { "chicken", "dakkochi" }, { "bacon", "samgyeopsal" }, { "sausage", "sotteok" }, { "beef", "galbi" },
            { "mushroom", "king_oyster" }, { "pepper", "green_chili" }, { "halloumi", "eomuk" }, { "tomato", "tteok" },
        };
        /// <summary>Customers (2026-12-08): the user's own 12 characters with blink frames (Art/V2/Customers5,
        /// Tools/ArtPipeline/cut_people5.py). Order = who shows up first: a mix of ages and looks in the opening row.</summary>
        static readonly string[] ActiveCustomerNames = { "granny", "blond_guy", "pigtails_girl", "curly_lady", "hoodie_boy", "bob_girl", "ginger_boy", "braids_lady", "curly_boy", "ponytail_girl", "braid_girl", "bun_lady" };
        const string CustomerFolder = "Customers5";
        /// <summary>Old UI file names that have a v2 sprite under another name.</summary>
        static readonly Dictionary<string, string> V2Alias = new Dictionary<string, string>
        {
            { "icon_add_skewer.png", "icon_add_tray.png" }, { "btn_close.png", "close_red.png" }, { "bar_hud.png", "pill_hud.png" },
        };

        static readonly string[] AtlasFolders = { Art + UiDir, Art + CustomerDir, Art + "VFX/", Art + FoodDir, Art + ShadowDir, Art + RawDir, Art + RawShadowDir, Art + MetaDir,
            Art + FoodOverrides[0].food, Art + FoodOverrides[0].shadow, Art + FoodOverrides[1].food, Art + FoodOverrides[1].shadow,
            Art + V2Ui, Art + V2UiRef, Art + V2UiKit, Art + V2 + "Food/", Art + V2 + "Shadows/", Art + V2 + "Customers5/", Art + V2 + "Customers5Rig/", Art + V2 + "CookFx/", Art + V2 + "CookFx/sear/", Art + V2 + "CookFx/sauce/" };
        static readonly string[] AtlasFiles = { "foil_wrap.png", "lock_chains_v2.png", "lock_chains_v3.png", "lock_glass_v3.png", "lock_padlock_v3.png", "lock_padlock_v4.png", "badge.png", "disc.png", "rounded.png", BarFill, "bar_track.png", "glow.png", "soft_rect.png", "rays.png", "bar_track_clean.png", "glow_hd.png", "rays_hd.png" };

        // Atlased sprites = the ones the last build packed (Data/AtlasedSprites.txt, written by MakeAtlases). Before the
        // first usage-based build the old folder rule decides.
        const string AtlasListPath = Data + "AtlasedSprites.txt";
        static HashSet<string> _atlased;
        static bool IsAtlased(string path)
        {
            if (_atlased == null && File.Exists(AtlasListPath)) _atlased = new HashSet<string>(File.ReadAllLines(AtlasListPath));
            if (_atlased != null) return _atlased.Contains(path);
            foreach (var f in AtlasFolders) if (path.StartsWith(f)) return true;
            foreach (var f in AtlasFiles) if (path == Art + "Generated/" + f) return true;
            return false;
        }

        // ------------------------------------------------------------------ fonts
        static void MakeFonts()
        {
            // Game font (user 2026-12-13: "use this all over"): M PLUS Rounded 1c Black, the closest free match to the S08
            // mockup's lettering. SIL Open Font License 1.1 (commercial use and embedding allowed): full font + licence in
            // ArtSource/Fonts/mplus-rounded/, the shipped file is a Latin-only subset (44 KB, fontTools) + its OFL text.
            // Its caps are 730/1000 em against Fredoka's 691, so the face is scaled .947: every size in the layout (all
            // measured with Fredoka) keeps the same cap height. Fredoka-Bold SDF stays on disk, unused.
            string fa = Root + "Fonts/MPLUSRounded1c-Black SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fa);
            if (font == null)
            {
                var ttf = Load<UnityEngine.Font>(Root + "Fonts/MPLUSRounded1c-Black.ttf");
                font = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                font.name = "MPLUSRounded1c-Black SDF";
                AssetDatabase.CreateAsset(font, fa);
                font.atlasTextures[0].name = "MPLUSRounded1c-Black SDF Atlas";
                AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
                font.material.name = "MPLUSRounded1c-Black SDF Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
                font.TryAddCharacters(" ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,:;!?'\"/+-x()&%#@");
            }
            var face = font.faceInfo;
            face.scale = 691f / 730f;
            font.faceInfo = face;
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            UiKit.Font = font;
            _matPlain = font.material;
            _matBrownOutline = FontMat("Fredoka Outline Brown", font, new Color32(78, 38, 16, 255), .22f);
            _matTitleOutline = FontMat("Fredoka Outline Title", font, new Color32(26, 12, 14, 255), .4f);      // popup titles: near-black outline, as on the teal mockup's red plaque
            _matGreenOutline = FontMat("Fredoka Outline Green", font, new Color32(40, 70, 20, 255), .2f);
            _matPurpleOutline = FontMat("Fredoka Outline Purple", font, new Color32(70, 30, 120, 255), .2f);   // v2 praise sticker
            _matPraise = PraiseMat(font);
            _matRedOutline = FontMat("Fredoka Outline Red", font, new Color32(150, 30, 20, 255), .22f);         // v2 "Glazed!"
            _matBlueOutline = FontMat("Fredoka Outline Blue", font, new Color32(34, 70, 170, 255), .22f);       // v2 win reward amount
            _matHudOutline = FontMat("Fredoka Outline Hud", font, new Color32(28, 12, 6, 255), .3f);           // v2.1 HUD numbers (more depth)
            _matNavyOutline = FontMat("Fredoka Outline Navy", font, new Color32(40, 40, 70, 255), .22f);        // v2 X2..X5 labels
            // S08 mockup lettering, colours measured on the render: no face dilation (the sizes were measured on the bare glyphs)
            _matS08Title = S08Mat(FontMat("Fredoka S08 Title", font, new Color32(28, 16, 20, 255), S08TitleOutline), .55f);
            _matS08Green = S08Mat(FontMat("Fredoka S08 Green", font, new Color32(21, 97, 26, 255), S08BtnOutline), .35f);
            _matS08Brown = S08Mat(FontMat("Fredoka S08 Brown", font, new Color32(117, 64, 13, 255), S08BtnOutline * .9f), .3f);
            _matS08Red = S08Mat(FontMat("Fredoka S08 Red", font, new Color32(122, 24, 16, 255), S08BtnOutline), .3f);   // the red pill (make_s08_red.py)
        }

        const float S08TitleOutline = .32f, S08BtnOutline = .5f;

        static Material S08Mat(Material m, float underlayY)
        {
            m.SetFloat("_FaceDilate", m.GetFloat("_OutlineWidth") * .5f);   // TMP draws the outline half inside the glyph: give that half back
            m.SetFloat("_UnderlayOffsetY", -underlayY);
            m.SetFloat("_UnderlayDilate", m.GetFloat("_OutlineWidth"));
            m.SetColor("_UnderlayColor", m.GetColor("_OutlineColor"));
            m.SetFloat("_UnderlaySoftness", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material FontMat(string name, TMP_FontAsset font, Color outline, float width)
        {
            string path = Root + "Fonts/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(font.material) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = font.material.shader;
            m.SetTexture("_MainTex", font.atlasTextures[0]);
            m.EnableKeyword("OUTLINE_ON");
            m.SetColor("_OutlineColor", outline);
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_FaceDilate", width * .9f);
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(outline.r, outline.g, outline.b, .8f));
            m.SetFloat("_UnderlayOffsetY", -.6f);
            m.SetFloat("_UnderlayDilate", width);
            m.SetFloat("_UnderlaySoftness", .1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Praise words: thick white rim + a soft warm drop shadow (the gradient is in the text's vertex colours).</summary>
        static Material PraiseMat(TMP_FontAsset font)
        {
            var m = FontMat("Fredoka Praise", font, Color.white, .26f);
            m.SetColor("_UnderlayColor", new Color32(110, 45, 10, 150));
            m.SetFloat("_UnderlayOffsetY", -.9f);
            m.SetFloat("_UnderlayDilate", .35f);
            m.SetFloat("_UnderlaySoftness", .45f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ data assets
        static readonly Dictionary<string, float> FoodWidth = new Dictionary<string, float>
        {
            { "sausage", 170 }, { "chicken", 150 }, { "shrimp", 156 }, { "meatball", 146 }, { "corn", 160 }, { "tomato", 146 },   // tomato = tteok (rice cake): 140 -> 146, user 2026-12-09 "a very little bigger"
            { "mushroom", 150 }, { "broccoli", 156 }, { "pepper", 156 }, { "onion", 150 }, { "pineapple", 150 }, { "beef", 148 },
            { "zucchini", 150 }, { "salmon", 150 }, { "squid", 160 }, { "potato", 146 }, { "bacon", 156 }, { "halloumi", 150 },
        };

        /// <summary>Share of a sprite file's height covered by the food (rows with alpha > 40/255), read from the PNG.</summary>
        public static float VisibleShare(string path) => VisibleShare(path, out _);

        /// <summary>Same, plus how far the visible part's centre sits above the image centre (share of the height).</summary>
        public static float VisibleShare(string path, out float lift)
        {
            lift = 0f;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return 0f;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) return 0f;
                var px = tex.GetPixels32(); int w = tex.width, h = tex.height, lo = -1, hi = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 40) { if (lo < 0) lo = y; hi = y; break; }
                if (lo < 0) return 0f;
                lift = ((lo + hi) * .5f - (h - 1) * .5f) / h;   // GetPixels32 rows run bottom-up: higher row = higher on screen
                return (hi - lo + 1f) / h;
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        static GameArt MakeGameArt()
        {
            Directory.CreateDirectory(Data);
            string path = Data + "GameArt.asset";
            var a = AssetDatabase.LoadAssetAtPath<GameArt>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<GameArt>(); AssetDatabase.CreateAsset(a, path); }

            var foods = new List<GameArt.FoodArt>();
            foreach (var n in FoodCatalog.Names)
            {
                foods.Add(new GameArt.FoodArt
                {
                    name = n,
                    grilled = KoreanSkin.TryGetValue(n, out var kf) ? Load<Sprite>($"{Art}{V2}Food/{kf}.png") : Load<Sprite>($"{Art}{FoodFile(n)}"),
                    medium = null,
                    raw = null,   // cookOnComplete is off (user 2026-11-23); null keeps FoodRaw_v1 out of the build
                    shadow = KoreanSkin.TryGetValue(n, out var ks) ? Load<Sprite>($"{Art}{V2}Shadows/{ks}.png") : Load<Sprite>($"{Art}{ShadowFile(n)}"),
                    shadowRaw = null,
                    width = FoodWidth[n],
                });
                {   // cook show v4: the sear / sauce layers made for this food's sprite (Tools/ArtPipeline/make_cook_fx.py)
                    var fa = foods[foods.Count - 1];
                    string stem = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(fa.grilled));
                    fa.sear = Load<Sprite>($"{Art}{V2}CookFx/sear/{stem}.png");
                    fa.sauce = Load<Sprite>($"{Art}{V2}CookFx/sauce/{stem}.png");
                    fa.visibleH = VisibleShare(AssetDatabase.GetAssetPath(fa.grilled));   // equal gaps on the trays
                }
            }
            a.foods = foods.ToArray();
            // v2 people: one drawing each (moods = emotes), so the happy / impatient arrays point at the same sprites
            a.customers = ActiveCustomerNames.Select(n => Load<Sprite>($"{Art}{V2}{CustomerFolder}/{n}.png"));
            a.customersHappy = a.customers; a.customersAngry = a.customers;
            // cut-out rig (Aaron 2026-12-07): head + body layers and neck pivots from Tools/ArtPipeline/rig_people.py
            string rig = $"{Art}{V2}{CustomerFolder}Rig/";
            if (File.Exists(rig + "rig_pivots.json") && System.Array.TrueForAll(ActiveCustomerNames, n => File.Exists($"{rig}{n}_head.png")))
            {
                string pj = File.ReadAllText(rig + "rig_pivots.json");
                a.customerBodies = ActiveCustomerNames.Select(n => Load<Sprite>($"{rig}{n}_body.png"));
                a.customerHeads = ActiveCustomerNames.Select(n => Load<Sprite>($"{rig}{n}_head.png"));
                a.customerNecks = ActiveCustomerNames.Select(n =>
                {
                    var m = System.Text.RegularExpressions.Regex.Match(pj, "\"" + n + @"""\s*:\s*\[\s*([\d.]+)\s*,\s*([\d.]+)");
                    return m.Success ? new Vector2(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)) : new Vector2(.5f, .25f);
                });
            }
            else { a.customerBodies = new Sprite[0]; a.customerHeads = new Sprite[0]; a.customerNecks = new Vector2[0]; }
            // blink overlays (v5): <name>_blink1..3.png + blink_rects.json, same folder as the rig
            if (a.customerHeads.Length > 0 && File.Exists(rig + "blink_rects.json") && System.Array.TrueForAll(ActiveCustomerNames, n => File.Exists($"{rig}{n}_blink3.png")))
            {
                string bj = File.ReadAllText(rig + "blink_rects.json");
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                var names = ActiveCustomerNames;
                a.customerBlinks = new Sprite[names.Length * 3];
                for (int n = 0; n < names.Length; n++)
                    for (int k = 0; k < 3; k++) a.customerBlinks[n * 3 + k] = Load<Sprite>($"{rig}{names[n]}_blink{k + 1}.png");
                a.customerBlinkRects = ActiveCustomerNames.Select(n =>
                {
                    var m = System.Text.RegularExpressions.Regex.Match(bj, "\"" + n + @"""\s*:\s*\[\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)");
                    return new Vector4(float.Parse(m.Groups[1].Value, inv), float.Parse(m.Groups[2].Value, inv), float.Parse(m.Groups[3].Value, inv), float.Parse(m.Groups[4].Value, inv));
                });
            }
            else { a.customerBlinks = new Sprite[0]; a.customerBlinkRects = new Vector4[0]; }
            a.emoteHeart = S(MetaDir + "emote_heart.png"); a.emoteSweat = S(MetaDir + "emote_sweat.png");
            a.emoteAngry = S(MetaDir + "emote_angry.png"); a.emoteYummy = S(MetaDir + "emote_yummy.png");
            a.themes = new[]
            {
                // Aaron 2026-11-18: bright backgrounds for normal levels, darker ones saved for later levels.
                // Mean brightness: Food Truck 212, Beach 185, Winter 146, Wood 73, Night Market 69.
                // Aaron 2026-11-19: keep the Beach background from the demo -> Beach for the whole 50-level build.
                // counter bottom = bottom of the compact curtain (Tools/ArtPipeline/compact_counter.py, Aaron 2026-11-21)
                // v2 (2026-12-04): the Korean street stall is the first world (counter 452..553 of 1536, flat and calm)
                // v4 (user 2026-12-04, 2x3 tray grid): a sunny US park + food trucks behind the counter (Foodie Fever) over a
                // plain plank play area (Skewer Jam); Tools/ArtPipeline/make_bg_park.py. Counter 400..532 of 1536.
                PickedLevelTheme(),   // Data/BackgroundOptions.json "active" (default park)
                ThemeV2("Korean", "Korean Street Stall", 452, 553, 51),
                Theme("Beach", "Beach Shack", 500, 619, 61),
                Theme("FoodTruck", "Food Truck", 527, 606, 71),
                Theme("Winter", "Winter Market", 538, 612, 81),
                Theme("Wood", "Wood Stall", 528, 612, 91),
                Theme("NightMarket", "Night Market", 520, 598, 101),
            };
            // the red coal glow is its own layer UNDER the coals so it can flicker (Aaron 2026-11-21; Tools/ArtPipeline/
            // split_grill_layers.py): *_bed = the glowing coal bed, *_front = frame + coals + bars with the glow cut out.
            // (The 2026-11-18 split, grill_cartoon*_base/_glow, only lifted the bright spots and drew them on top.)
            // v2 trays (Skewer Jam-style steel frame, charcoal grate with glowing coals): one picture each, no separate
            // coal-bed layers (the old grill_cartoon_* split stays on disk). Lit = the finished tray.
            // v2.1 bright trays (user 2026-12-04: "grills can be better"): honey-wood frame + silver grate; the coal bed is
            // muted while sorting so red/orange food reads, and glows fully once the tray is complete; helper = mint frame.
            // The steel tray_grill / tray_helper stay on disk, unused.
            // fire always visible (user 2026-12-05, Aaron's rules: coal glow on its own layer, gentle flicker + ember
            // shimmer, unfinished grills only slightly dimmer): the old split coal fire (user 2026-12-05 ref: the old red grill) inside the wood frame (make_wood_fire.py)
            a.grill = Load<Sprite>(Art + "Generated/tray_wood_fire_front.png");
            a.grillDark = Load<Sprite>(Art + "Generated/tray_wood_fire_dim_front.png");
            a.grillHelper = Load<Sprite>(Art + V2 + "Board/tray_mint.png");
            a.grillGlow = Load<Sprite>(Art + "Generated/tray_wood_fire_bed.png");
            a.grillDarkGlow = Load<Sprite>(Art + "Generated/tray_wood_fire_bed.png");   // full glow all the time (user 2026-12-05 ref: the old red grill)
            a.grillHotA = Load<Sprite>(Art + "Generated/tray_wood_fire_hot_a.png");
            a.grillHotB = Load<Sprite>(Art + "Generated/tray_wood_fire_hot_b.png");
            a.grillDarkHotA = Load<Sprite>(Art + "Generated/tray_wood_fire_hot_a.png");
            a.grillDarkHotB = Load<Sprite>(Art + "Generated/tray_wood_fire_hot_b.png");
            // loading screen v2 (Tools/ArtPipeline/make_loading_art.py): painted scene, logo image, mascot.
            // Loading/hero_grill.png + logo_plate.png (v1, the "collage" look the user rejected) stay unused.
            // v2 (2026-12-04): the Korean street stall at golden hour, grill of skewers as the centrepiece (Figma). The
            // beach key art (Loading/keyart_default.png) stays on disk.
            // user 2026-12-04: that busy stall was "too overwhelming" -> calm Skewer Jam-style scene (blurred street, one
            // round grill with a few skewers on a table); keyart_korean.png stays on disk, unused
            // 2026-12-13 (user pick L04, local Qwen-Image-Edit after the Foodie Fever reference): our granny in a snowy
            // village lane, soft 3D painted, medium shot over a table; keyart_korean_sj4.png stays on disk
            // 2026-12-13 (user pick F06, Tools/ArtPipeline/gen_local_loading_ff.py, Foodie Fever-style blurred scene): our bun
            // lady with a plate of skewers on an evening beach; the winter L04 art was moved out (../GrillSort_removed_2026-12-13)
            // 2026-12-13 (user pick R1, Tools/ArtPipeline/gen_local_loading_refs.py + make_loading_layers.py): the bright kitchen
            // as 3 layers - r1_plate (kitchen without her) here, r1_hero + r1_front added by BuildLoadingLayers
            // 2026-12-14 (user pick N2, Tools/ArtPipeline/gen_local_loading_v6.py + make_beach_layers.py): the bright beach
            // shack; its two palm-leaf clusters are their own sprites (BuildLeafLayers) so they sway. R1 kitchen = fallback.
            a.loadingKeyArt = Load<Sprite>(Art + V2 + "Loading/street_z5_plate.png") ?? Load<Sprite>(Art + V2 + "Loading/beach_n2_plate.png") ?? Load<Sprite>(Art + V2 + "Loading/r1_plate.png") ?? Load<Sprite>(Art + V2 + "Loading/keyart_beach_bun_f06.png") ?? Load<Sprite>(Art + V2 + "Loading/keyart_korean_sj4.png") ?? Load<Sprite>(Art + V2 + "Loading/keyart_korean_sj.png") ?? Load<Sprite>(Art + V2 + "Loading/keyart_korean_calm.png");   // v2.1: Skewer Jam-level picnic grill
            // "Sizzle Streak Sort" logo (2026-12-01, Tools/ArtPipeline/make_logo_sss.py); the old "Grill Sort" one is Loading/logo.png
            // 2026-12-13: the app-icon wordmark (Icon/logo_07_v2_final.png, cropped), as in the approved L04 mockup
            a.logo = Load<Sprite>(Art + "Loading/logo_sss_v3.png") ?? Load<Sprite>(Art + "Loading/logo_sss_v2.png") ?? Load<Sprite>(Art + "Loading/logo_sss.png");   // v2 2026-12-04: warm wordmark + "SORT" ribbon (make_logo_v2.py)
            a.mascot = Load<Sprite>(Art + "Loading/mascot.png");
            // v2.1 bamboo skewer (user 2026-12-04: "this stick can also be better"), same size as skewer_cartoon
            a.skewer = Load<Sprite>(Art + V2 + "Board/skewer_v2.png") ?? Load<Sprite>(Art + "Board/skewer_cartoon.png");
            a.foilWrap = Load<Sprite>(Art + "Generated/foil_wrap.png");
            a.lockChains = Load<Sprite>(Art + "Generated/lock_chains_v3.png");   // v3 2026-12-05 (Tools/ArtPipeline/make_lock_v3.py)
            a.iconLock = S("UI/Icons/icon_lock.png");
            a.starOn = S("UI/Icons/icon_star.png");
            a.iconAddTray = S("UI/Icons/icon_add_skewer.png"); a.iconShuffle = S("UI/Icons/icon_shuffle.png");
            a.boosterIcons = new[] { S("UI/Icons/icon_undo.png"), S("UI/Icons/icon_hint.png"), S("UI/Icons/icon_shuffle.png"), S("UI/Icons/icon_add_skewer.png") };
            a.starOff = a.starOn;
            // CC0 sound set + music (Tools/ArtPipeline/make_audio.py; licences: ArtSource/Audio/LICENSES.md). The old
            // synthesized placeholders (Audio/*.wav) stay on disk, unused.
            string au = Root + "Audio/SFX/";
            a.pick = Load<AudioClip>(au + "pick.ogg"); a.drop = Load<AudioClip>(au + "drop_0.ogg");
            a.drops = new[] { a.drop, Load<AudioClip>(au + "drop_1.ogg"), Load<AudioClip>(au + "drop_2.ogg") };
            a.invalid = Load<AudioClip>(au + "invalid.ogg"); a.sizzle = Load<AudioClip>(au + "sizzle.ogg");
            a.serve = Load<AudioClip>(au + "serve_swell_low.ogg");   // user 2026-12-05 pick: option D (CC0 "achievement" swell) 3 semitones lower; the old chimes were hated
            a.coin = Load<AudioClip>(au + "coin.ogg");
            // praise voice (user 2026-12-05: "a calm soothing voice like Sort Streak"): Kokoro af_heart, make_praise_voice.py;
            // the order matches GameController.PraiseWords. af_nicole (softer) is on disk too: change PraiseVoice to swap.
            string vo = Root + "Audio/Voice/" + PraiseVoice + "/";
            a.praiseVoice = PraiseVoiceFiles.Select(n => Load<AudioClip>(vo + n + ".wav"));
            a.goodLuckVoice = Load<AudioClip>(vo + "good_luck.wav");
            // 2026-12-05 (user): click = the tap from the user's own game, a soft marimba win jingle, a popup "bloop", calm music
            a.win = Load<AudioClip>(au + "win_soft.ogg"); a.click = Load<AudioClip>(au + "click.ogg"); a.popup = Load<AudioClip>(au + "popup.ogg");
            a.star = Load<AudioClip>(au + "star.ogg"); a.whoosh = Load<AudioClip>(au + "whoosh.ogg");
            a.pop = Load<AudioClip>(au + "pop.ogg"); a.fail = Load<AudioClip>(au + "fail.ogg");
            a.sizzleLoop = Load<AudioClip>(au + "sizzle_loop.ogg");
            a.music = Load<AudioClip>(Root + "Audio/Music/bgm_mountain_food.ogg");   // user 2026-12-14: "Food" (the_mountain, Pixabay 645574), looped at 68.57 s (it repeats its opening there, before the fade-out), same loudness as before; "Soul Kitchens" (bgm_soul_kitchens.ogg) and the mustard track (bgm_main.ogg) stay on disk
            // one track, looped seamlessly by make_audio.py
            a.musicTracks = new[] { a.music }; a.musicNames = new[] { "On" };
            EditorUtility.SetDirty(a);
            return a;
        }

        static string FoodFile(string n)
        {
            foreach (var o in FoodOverrides) if (File.Exists($"{Art}{o.food}{n}.png")) return $"{o.food}{n}.png";
            return $"{FoodDir}{n}.png";
        }

        static string ShadowFile(string n)
        {
            foreach (var o in FoodOverrides) if (File.Exists($"{Art}{o.food}{n}.png")) return $"{o.shadow}{n}.png";
            return $"{ShadowDir}{n}.png";
        }

        static T[] Select<T>(this string[] names, System.Func<string, T> f)
        {
            var r = new T[names.Length];
            for (int i = 0; i < names.Length; i++) r[i] = f(names[i]);
            return r;
        }

        static GameArt.ThemeDef Theme(string folder, string display, float counterTop, float counterBottom, int unlock)
        {
            string p = $"{Art}Backgrounds/{folder}/";
            return new GameArt.ThemeDef
            {
                name = folder,
                displayName = display,
                background = Load<Sprite>(p + "background.png"),
                backgroundCalm = File.Exists(p + "background-calm.png") ? Load<Sprite>(p + "background-calm.png") : null,
                // compact counter + curtain (compact_counter.py, Aaron 2026-11-21: smaller), made from the brightened
                // planks where those exist (brighten_board.py; Wood, Aaron: bottom too dark)
                front = Load<Sprite>(p + FrontFile(p)),
                counterTop = counterTop,
                counterBottom = File.Exists(p + "layer_front_compact.png") ? counterBottom : 0f,
                unlockLevel = unlock,
            };
        }

        /// <summary>
        /// The first world's background (levels 1-50): the option named "active" in Data/BackgroundOptions.json
        /// (Tools/ArtPipeline/make_bg_options.py writes the list; 2026-12-04 options for the client). Theme name stays
        /// "Park" so saves and unlocks don't change.
        /// </summary>
        static GameArt.ThemeDef PickedLevelTheme()
        {
            const string reg = "Assets/GrillSort/Data/BackgroundOptions.json";
            if (File.Exists(reg))
            {
                string j = File.ReadAllText(reg);
                var act = System.Text.RegularExpressions.Regex.Match(j, @"""active""\s*:\s*""(\w+)""");
                if (act.Success && act.Groups[1].Value != "park")
                {
                    var o = System.Text.RegularExpressions.Regex.Match(j, "\"" + act.Groups[1].Value + @"""\s*:\s*\{[^}]*""dir""\s*:\s*""Backgrounds/([^""]+)""[^}]*""counterTop""\s*:\s*(\d+)[^}]*""counterBottom""\s*:\s*(\d+)");
                    if (o.Success) return ThemeV2(o.Groups[1].Value, "City Park", float.Parse(o.Groups[2].Value), float.Parse(o.Groups[3].Value), 1, "Park");
                    Debug.LogWarning("BackgroundOptions.json: no option " + act.Groups[1].Value + ", using park");
                }
            }
            return ThemeV2("Park", "City Park", 400, 532, 1);
        }

        const string TopBandDir = Art + V2 + "TopBand/";
        /// <summary>Sign size on screen at scale 1 (design px); the sign art keeps its aspect inside it.</summary>
        static readonly Vector2 TopSignSize = new Vector2(520f, StageLayout.TopSignH);
        // slate 222 tall, group = title 48 + gap 16 + foods 80 = 144, so 39 above and below
        const float TopSignTitleY = 47f, TopSignFoodY = -33f;

        /// <summary>The hanging sign + string lights (top band). Lights run along the band's top edge, the sign hangs in
        /// its middle with the level's food icons under the title.</summary>
        static RectTransform BuildTopBand(RectTransform world, GameUi ui, StageLayout layout)
        {
            var band = Rect("TopBand", world, new Vector2(1080, 400), Vector2.zero);
            // the light wire runs into both screen corners with a few bulbs (user 2026-12-14 on the phone: hooks "holding
            // air" made no sense), at its own aspect, behind the sign
            var garland = Img("Lights", band, Load<Sprite>(TopBandDir + "wire_lights.png"), new Vector2(StageLayout.TopWireW, StageLayout.TopWireH),
                new Vector2(0f, -StageLayout.TopLightsY), new Vector2(.5f, 1f));
            garland.preserveAspect = true;
            garland.rectTransform.pivot = new Vector2(.5f, 1f);
            garland.rectTransform.anchoredPosition = new Vector2(0f, -StageLayout.TopLightsY);
            var sign = Rect("Sign", band, TopSignSize, new Vector2(0, -200), new Vector2(.5f, 1f));
            // ropes up to the light wire, behind the board (its own rope tops + knots draw over their ends); tiled so the
            // twist keeps its look at any length. StageLayout.PlaceTopBand sets the length.
            var ropeSp = Load<Sprite>(TopBandDir + "rope.png");
            float ropeW = ropeSp != null ? ropeSp.rect.width * TopSignSize.x / 1048f : 27f;
            layout.topRopes = new RectTransform[2];
            for (int s = 0; s < 2; s++)
            {
                var rope = Img(s == 0 ? "RopeL" : "RopeR", sign, ropeSp, new Vector2(ropeW, 60f), Vector2.zero);
                rope.type = Image.Type.Tiled;
                if (ropeSp != null) rope.pixelsPerUnitMultiplier = ropeSp.rect.width / ropeW;
                var rr = rope.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(.5f, .5f); rr.pivot = new Vector2(.5f, 0f);
                rr.anchoredPosition = new Vector2((s == 0 ? -1f : 1f) * StageLayout.TopRopeX, StageLayout.TopRopeTop - StageLayout.TopRopeOverlap);
                layout.topRopes[s] = rr;
            }
            // user 2026-12-14: the chalkboard menu (local AI, ArtSource/V2/top_band/style_chalk.png); sign.png = the old wood board
            var board = Img("Board", sign, Load<Sprite>(TopBandDir + "sign_chalk.png"), TopSignSize, Vector2.zero);
            board.preserveAspect = true;
            // readable on the wood (user 2026-12-14: "visibility of items and text on the board is too low"): the title in the
            // HUD's white + thick dark outline, the foods bigger on a cream strip
            // title + foods centred as one group on the slate (447x222 sign units, centre y -1) with equal room above
            // and below (user 2026-12-14: "text and items in centre, proper spacing from all sides")
            ui.topSignText = UiKit.Text("Title", sign, "TODAY'S GRILL", 48, Color.white, new Vector2(400, 56),
                new Vector2(0, TopSignTitleY), _matHudOutline);
            // the cream strip was for the wood board; on the chalkboard the foods sit on the slate (kept, hidden)
            Sliced("FoodStrip", sign, S("Generated/card_cream.png"), new Vector2(448, 100), new Vector2(0, -74)).gameObject.SetActive(false);
            ui.topSignFoods = new Image[8];
            for (int i = 0; i < ui.topSignFoods.Length; i++)
            {
                var f = Img($"Food{i}", sign, _art.foods[i % _art.foods.Length].grilled, new Vector2(80, 80), new Vector2((i - 3.5f) * 52f, TopSignFoodY));
                f.preserveAspect = true;
                ui.topSignFoods[i] = f;
            }
            // the knots that tie the ropes on, drawn over the wire (StageLayout.PlaceTopBand puts them on it)
            var knotSp = Load<Sprite>(TopBandDir + "knot.png");
            layout.topKnots = new RectTransform[2];
            for (int s = 0; s < 2; s++)
            {
                var kn = Img(s == 0 ? "KnotL" : "KnotR", band, knotSp,
                    knotSp != null ? knotSp.rect.size * TopSignSize.x / 1048f : new Vector2(28, 21), Vector2.zero, new Vector2(.5f, 1f));
                kn.rectTransform.pivot = new Vector2(.5f, .62f);   // the wire runs through the knot's upper middle
                layout.topKnots[s] = kn.rectTransform;
            }
            band.gameObject.SetActive(false);
            return band;
        }

        static GameArt.ThemeDef ThemeV2(string folder, string display, float counterTop, float counterBottom, int unlock, string name = null)
        {
            string p = $"{Art}{V2}Backgrounds/{folder}/";
            return new GameArt.ThemeDef
            {
                name = name ?? folder, displayName = display,
                // v2.1 (user 2026-12-04: "the main bg please make it better"): open sunny street behind the stall + cream
                // tile floor (make_bg_korean_v2.py); falls back to the first v2 stall
                background = Load<Sprite>(p + First(p, "background_v3.png", "background_v2.png", "background.png")),
                front = Load<Sprite>(p + First(p, "layer_front_v2.png", "layer_front.png")),
                backgroundTop = File.Exists(p + "background_top.png") ? Load<Sprite>(p + "background_top.png") : null,
                counterTop = counterTop, counterBottom = counterBottom, unlockLevel = unlock,
                // theme kit: every Korean-stall tray is the same honey-wood grill (lit when finished, unlit = helper)
                tray = Load<Sprite>($"{Art}Generated/tray_wood_fire_dim_front.png"), trayLit = Load<Sprite>($"{Art}Generated/tray_wood_fire_front.png"),
                trayHelper = Load<Sprite>($"{Art}Generated/tray_wood_fire_helper_front.png"),   // same fire, steel frame (user 2026-12-05)
            };
        }

        /// <summary>The first of these files that exists in folder p (the last one when none does).</summary>
        static string First(string p, params string[] files)
        {
            foreach (var f in files) if (File.Exists(p + f)) return f;
            return files[files.Length - 1];
        }

        static string FrontFile(string p)
        {
            foreach (var f in new[] { "layer_front_compact.png", "layer_front_bright.png" }) if (File.Exists(p + f)) return f;
            return "layer_front.png";
        }

        public static LevelBank MakeLevelBank()
        {
            Directory.CreateDirectory(Data);
            string path = Data + "LevelBank.asset";
            var b = AssetDatabase.LoadAssetAtPath<LevelBank>(path);
            if (b == null) { b = ScriptableObject.CreateInstance<LevelBank>(); AssetDatabase.CreateAsset(b, path); }
            return b;
        }

        // ------------------------------------------------------------------ atlases
        // Build size (user 2026-12-04: "keep the build size as low as possible"): the atlases hold ONLY the sprites the
        // scene and GameArt really reference (whole-folder atlases dragged every unused old sprite into the build).
        // Full-screen art and the tall trays stay single ASTC textures. Atlased sources are imported uncompressed (the
        // atlas compresses them), so the list is saved and ConfigureTextures uses it on the next run.
        static void MakeAtlases()
        {
            Directory.CreateDirectory(Root + "Atlases");
            var groups = new Dictionary<string, List<string>> { { "Food", new List<string>() }, { "Customers", new List<string>() }, { "Meta", new List<string>() }, { "UI", new List<string>() } };
            foreach (var dep in AssetDatabase.GetDependencies(new[] { ScenePath, Data + "GameArt.asset" }, true))
            {
                if (!dep.StartsWith(Art) || !dep.EndsWith(".png")) continue;
                if (dep.Contains("/Backgrounds/") || dep.Contains("/Loading/") || dep.Contains("/Board/") || dep.Contains("/Icon/")) continue;
                if (dep.Contains("Generated/grill_") || dep.Contains("Generated/ice_sheet")) continue;   // big single textures
                string g = dep.Contains("/Food") || dep.Contains("/Shadows") || dep.Contains("/V2/Food/") ? "Food"
                    : dep.Contains("/Customers") || dep.Contains("CustomersPeople") ? "Customers"
                    : dep.Contains("/" + MetaDir) ? "Meta" : "UI";
                groups[g].Add(dep);
            }
            foreach (var old in new[] { "Customers", "Meta", "UI", "Food" }) { string pth = $"{Root}Atlases/{old}.spriteatlasv2"; if (File.Exists(pth)) AssetDatabase.DeleteAsset(pth); }
            var all = new List<string>();
            foreach (var kv in groups)
            {
                if (kv.Value.Count == 0) continue;
                kv.Value.Sort();
                Atlas(kv.Key, new string[0], 2048, kv.Value.ToArray());
                all.AddRange(kv.Value);
            }
            File.WriteAllLines(AtlasListPath, all);
            _atlased = new HashSet<string>(all);
            ConfigureTextures();   // atlased sources -> uncompressed, the rest -> ASTC (no-op when nothing changed)
            Debug.Log($"[Grill Sort] Atlases: Food {groups["Food"].Count}, Customers {groups["Customers"].Count}, Meta {groups["Meta"].Count}, UI {groups["UI"].Count} sprites");
        }

        static void Atlas(string name, string[] folders, int max, string[] files)
        {
            string path = $"{Root}Atlases/{name}.spriteatlasv2";
            // rebuild every run so the packed folders always match the current art (sprites reference
            // textures, not the atlas, so a fresh atlas asset is safe)
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            {
                var asset = new SpriteAtlasAsset();
                var objs = new List<Object>();
                foreach (var f in folders) objs.Add(AssetDatabase.LoadAssetAtPath<DefaultAsset>(f));
                if (files != null) foreach (var f in files) objs.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(f));
                asset.Add(objs.ToArray());
                SpriteAtlasAsset.Save(asset, path);
                AssetDatabase.ImportAsset(path);
            }
            var imp = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (imp == null) return;
            var pack = imp.packingSettings; pack.enableRotation = false; pack.enableTightPacking = false; pack.padding = 8; imp.packingSettings = pack; // padding >= ASTC 6x6 block: a 4 px gap let compression blocks mix neighbours (purple lines above the HUD pills)
            var tex = imp.textureSettings; tex.generateMipMaps = false; imp.textureSettings = tex;
            foreach (var plat in new[] { "Android", "iPhone" })
            {
                var ps = imp.GetPlatformSettings(plat);
                ps.overridden = true; ps.maxTextureSize = max; ps.format = TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformSettings(ps);
            }
            imp.SaveAndReimport();
        }

        // ------------------------------------------------------------------ project
        // Title and package given by iKame (Aaron, Slack 2026-11-30). Same id on every platform.
        public const string GameTitle = "Sizzle Streak Sort";
        public const string PackageId = "com.codeclays.sizzle.streak.sort";

        static void ConfigureProject()
        {
            PlayerSettings.productName = GameTitle;
            foreach (var t in new[] { UnityEditor.Build.NamedBuildTarget.Android, UnityEditor.Build.NamedBuildTarget.iOS, UnityEditor.Build.NamedBuildTarget.Standalone })
                PlayerSettings.SetApplicationIdentifier(t, PackageId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.iOS, ManagedStrippingLevel.High);
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            // iKame SDK: its PreloadScene must be first (it starts the SDK, then loads build index 1 = the game)
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(IKameSdkSetup.PreloadScene, true), new EditorBuildSettingsScene(ScenePath, true) };
            SetAppIcon();
        }

        // App icon (user pick 2026-11-21): the "Grill Sort" text logo on the loading-screen sky (icon_game_v4_text_logo;
        // the earlier "three trays" icon is ArtSource/Icon/icon_game_v1_three_trays.png), composed by
        // Tools/ArtPipeline/compose_icon.py (ArtSource/Icon/icon_game_v1_three_trays.png). Lives outside Art/ so it is
        // imported as a plain texture, not a sprite.
        const string IconDir = Root + "Icon/";

        static void SetAppIcon()
        {
            Texture2D Tex(string file)
            {
                string path = IconDir + file;
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) return null;
                if (ti.textureType != TextureImporterType.Default || ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.maxTextureSize != 1024)
                {
                    ti.textureType = TextureImporterType.Default; ti.mipmapEnabled = false;
                    ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 1024;
                    ti.alphaIsTransparency = true; ti.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            // In use (user, 2026-12-05): app_icon.png = ArtSource/Icon/icon_sss_16_rich_sausage_cartoon.png (big sausage skewer + corn
            // and pepper on a red grill). Tried the same day and replaced: app_icon_v3.png (three sorted skewers on mint).
            // v2 (2026-12-04): app_icon_v2.png, three sorted Korean skewers over a flaming grill (ArtSource/V2/sheets/app_icon_korean.png,
            // make_v2_game_art.py). The previous icon is app_icon.png.
            // NOW (user, 2026-12-08: "use this on all icons"): the "Sizzle Streak Sort" wordmark logo_07_v2_final.png on a warm
            // gradient, composed by Tools/ArtPipeline/compose_icon_logo07.py -> app_icon_v4*.png. The 12-05 sausage icon = app_icon.png.
            // NOW (user, 2026-12-13: picked IC2): the same wordmark on a sky-blue sunburst with sparkles,
            // 2026-12-15 user pick J5 (two crossed glowing skewers over a fiery grill, Skewer Jam style): Tools/ArtPipeline/compose_icon_f7.py j5 -> app_icon_v8*.png. v7 = G3, v6 = F7, v5 = IC2 logo icon, kept.
            var icon = Tex("app_icon_v8.png");
            if (icon == null) { Debug.LogWarning("[Grill Sort] No app icon at " + IconDir); return; }
            var round = Tex("app_icon_v8_round.png") ?? icon;
            // default icon: iOS and every size Unity derives from it
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            // Android: legacy = full icon, round = smaller logo (circle crop); adaptive (Android 8+) = gradient + logo layers
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (var kind in new[] { UnityEditor.Android.AndroidPlatformIconKind.Legacy, UnityEditor.Android.AndroidPlatformIconKind.Round })
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var ic in icons) ic.SetTexture(kind == UnityEditor.Android.AndroidPlatformIconKind.Round ? round : icon);
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
            var bg = Tex("app_icon_v8_adaptive_bg.png"); var fg = Tex("app_icon_v8_adaptive_fg.png");
            if (bg != null && fg != null)
            {
                var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var ic in icons) ic.SetTextures(bg, fg);
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
        }

        // ------------------------------------------------------------------ scene
        /// <summary>Loads a sprite under Art/; "UI/..." paths read the softened set (<see cref="UiDir"/>).</summary>
        static Sprite S(string rel)
        {
            if (rel.StartsWith("UI/"))
            {
                // v2 kit first (flat folder, same file names; a few renamed), then the softened old set
                string file = Path.GetFileName(rel);
                if (V2Alias.TryGetValue(file, out var alias)) file = alias;
                if (File.Exists(Art + V2Ui + file)) return Load<Sprite>(Art + V2Ui + file);
                return Load<Sprite>(Art + UiDir + rel.Substring(3));
            }
            return Load<Sprite>(Art + rel);
        }
        /// <summary>A v2 kit sprite by file name.</summary>
        static Sprite V(string file) => File.Exists(Art + V2UiKit + file) ? Load<Sprite>(Art + V2UiKit + file)
            : File.Exists(Art + V2UiRef + file) ? Load<Sprite>(Art + V2UiRef + file) : Load<Sprite>(Art + V2Ui + file);
        /// <summary>A popup button sprite ("btn_green" ...): the reference-style kit first.</summary>
        static Sprite PB(string sprite) => File.Exists(Art + V2UiKit + sprite + ".png") ? Load<Sprite>(Art + V2UiKit + sprite + ".png")
            : File.Exists(Art + V2UiRef + sprite + ".png") ? Load<Sprite>(Art + V2UiRef + sprite + ".png") : S("UI/Buttons/" + sprite + ".png");

        static void BuildScene(LevelBank bank)
        {
            Directory.CreateDirectory(Root + "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // camera (clears behind the overlay canvas)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(38, 20, 10, 255);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var audioGo = new GameObject("Audio");
            var am = audioGo.AddComponent<AudioManager>();
            // 8 effect voices (each sound gets its own pitch), music and the sizzle ambience
            am.voices = new AudioSource[8];
            for (int i = 0; i < am.voices.Length; i++) { am.voices[i] = audioGo.AddComponent<AudioSource>(); am.voices[i].playOnAwake = false; }
            am.music = audioGo.AddComponent<AudioSource>(); am.music.playOnAwake = false; am.music.loop = true; am.music.priority = 0;
            am.ambience = audioGo.AddComponent<AudioSource>(); am.ambience.playOnAwake = false; am.ambience.loop = true;

            // canvas
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<CanvasAspect>();
            var ui = canvasGo.AddComponent<GameUi>();
            var croot = canvasGo.transform;

            // ---------------- PC creative build: custom background (solid colour / local image), under everything (off)
            var customBg = Stretch("CustomBackground", croot).gameObject.AddComponent<RawImage>();
            customBg.raycastTarget = false; customBg.color = Color.green;
            customBg.gameObject.SetActive(false);
            ui.customBg = customBg;

            // ---------------- world (full screen, under the notch)
            var world = Stretch("World", croot);
            var layout = world.gameObject.AddComponent<StageLayout>();
            layout.world = world;
            var theme = _art.themes[0];
            var bg = Img("Background", world, theme.Back, new Vector2(1280, 1920), Vector2.zero);
            // top band (user 2026-12-14): on a tall phone the stage comes down; the background continued upward covers the
            // strip above it, and a hanging sign + string lights fill the band between the HUD and the order bubbles
            // (StageLayout.PlaceTopBand shows / sizes them; GameController.FillTopSign puts this level's foods on the sign)
            var bgTop = Img("BackgroundTop", world, theme.backgroundTop, new Vector2(1280, 320), Vector2.zero);
            bgTop.gameObject.SetActive(false);
            var band = BuildTopBand(world, ui, layout);
            var customers = Rect("Customers", world, new Vector2(1080, 10), Vector2.zero);
            var front = Img("FrontLayer", world, theme.front, new Vector2(1280, 1920), Vector2.zero);
            // the plates' layer is drawn BEFORE the grills: the served skewer flies in the grills' fly layer and must stay
            // on top of the plate it lands on (user 2026-12-07: "they get below the plate then suddenly appear on it")
            var counterOverlay = Rect("CounterOverlay", world, new Vector2(1080, 10), Vector2.zero);
            var grills = Rect("Grills", world, new Vector2(1000, 800), Vector2.zero);
            ui.background = bg; ui.front = front; ui.layout = layout;
            layout.background = bg.rectTransform; layout.front = front.rectTransform;
            layout.customers = customers; layout.counterOverlay = counterOverlay; layout.grills = grills;
            layout.counterTop = theme.counterTop; layout.counterBottom = theme.counterBottom;
            ui.backgroundTop = bgTop; layout.backgroundTop = bgTop.rectTransform; layout.topBand = band;
            layout.topSign = band.Find("Sign") as RectTransform;
            layout.topExtension = theme.backgroundTop != null ? theme.backgroundTop.rect.height * 1024f / theme.backgroundTop.rect.width : 0f;

            // customers (positions relative to the counter line, design px)
            var bubbleSp = S("UI/Panels/bubble_order.png"); var check = S("UI/Icons/icon_check.png");
            // one customer above each order tray (Sort Streak style, Aaron 2026-11-18); StageLayout lines them up
            // v2.1 queue: the next 2 customers wait at the left, smaller and a step back (drawn BEFORE the row so the row is
            // in front); each has a mini bubble with its food. GameController.RefreshQueue fills and shows them.
            var queue = Rect("Queue", customers, new Vector2(10, 10), Vector2.zero);
            ui.queueFigures = new RectTransform[QueueShown]; ui.queueBodies = new Image[QueueShown];
            ui.queueBubbles = new RectTransform[QueueShown]; ui.queueFoods = new Image[QueueShown];
            for (int q = QueueShown - 1; q >= 0; q--)   // the second one first, so the next in line is in front
            {
                var fig = Rect($"Waiting{q}", queue, new Vector2(10, 10), new Vector2(QueueX[q], 0));
                ui.queueFigures[q] = fig;
                ui.queueBodies[q] = Img("Body", fig, _art.customers[q], new Vector2(QueueBody, QueueBody), new Vector2(0, -24 - QueueSink + QueueBody * .5f));   // v3: chest cut behind the counter
                ui.queueBodies[q].color = QueueTint;
                var qb = Img("Bubble", fig, V("card_order.png"), new Vector2(80, 58), new Vector2(0, 208));
                ui.queueBubbles[q] = qb.rectTransform;
                ui.queueFoods[q] = Img("Food", qb.transform, _art.foods[0].grilled, new Vector2(46, 46), new Vector2(0, 4));
                fig.gameObject.SetActive(false);
            }
            ui.customers = new CustomerView[LevelGenerator.MaxSkewers];
            layout.customerSlots = new RectTransform[LevelGenerator.MaxSkewers];
            for (int i = 0; i < ui.customers.Length; i++)
            {
                var slot = Rect($"Customer{i}", customers, new Vector2(260, 10), new Vector2((i - 2) * 200f, 0));
                var cv = slot.gameObject.AddComponent<CustomerView>();
                cv.rect = slot;
                cv.group = slot.gameObject.AddComponent<CanvasGroup>();
                cv.group.blocksRaycasts = false;
                cv.animal = Img("Body", slot, _art.customers[i], new Vector2(CustomerView.BodySize, CustomerView.BodySize), new Vector2(0, CustomerView.BodyY));
                cv.body = cv.animal.rectTransform;
                // cut-out rig head: same rect as the body, pivot moved to the neck at runtime (GameController.SetMood)
                cv.head = Img("Head", cv.body, _art.customers[i], new Vector2(CustomerView.BodySize, CustomerView.BodySize), Vector2.zero);
                cv.head.gameObject.SetActive(false);
                // blink overlay on the head (v5): placed and sized per person at runtime (GameController.SetMood)
                cv.eyes = Img("Eyes", cv.head.rectTransform, _art.customers[i], new Vector2(64, 32), Vector2.zero, Vector2.zero);
                cv.eyes.gameObject.SetActive(false);
                // v2: the order is a cream card with a tail (Skewer Jam's order tickets), not a speech bubble
                float bk = CustomerView.BubbleW / 196f;
                var card = V("card_order.png");
                float cardH = CustomerView.BubbleW * card.rect.height / card.rect.width;
                cv.bubble = Rect("Bubble", slot, new Vector2(CustomerView.BubbleW, cardH), new Vector2(0, CustomerView.BubbleY));
                var bsh = Img("Shadow", cv.bubble, S("Generated/glow.png"), new Vector2(CustomerView.BubbleW * .95f, 34), new Vector2(0, -cardH * .46f));
                bsh.color = new Color(.08f, .03f, 0f, .3f);
                ImgW("Bubble", cv.bubble, card, CustomerView.BubbleW, Vector2.zero);
                // the order is a small skewer with the wanted pieces (Aaron 2026-11-21); GameController sizes it per level
                cv.order = BuildSkewer("Order", cv.bubble, new Vector2(0, CustomerView.OrderBoxY), (i * 3) % _art.foods.Length);
                cv.order.SetTilt(CustomerView.OrderTilt);
                float k = cv.order.FitScale(CustomerView.OrderTilt, CustomerView.OrderBoxW, CustomerView.OrderBoxH);
                cv.order.rect.localScale = new Vector3(k, k, 1f);
                cv.check = ImgW("Check", cv.bubble, check, 62 * bk, new Vector2(80, 46) * bk);
                cv.check.gameObject.SetActive(false);
                // mood emote (heart / sweat / anger / yummy) next to the head, above everything in the slot
                cv.emote = ImgW("Emote", slot, _art.emoteHeart, 84, CustomerView.EmotePos);
                cv.emote.gameObject.SetActive(false);
                // v2 plate on the counter in front of the customer (in the counter overlay, so it draws over the counter
                // front; GameController keeps it on the customer's x / scale). The served skewer lands on it, then the
                // NICE! sticker with stars and "+10" pop under it (user 2026-12-04: not on the order card).
                var plateRoot = Rect($"Plate{i}", counterOverlay, new Vector2(260, 10), new Vector2((i - 2) * 200f, 0));
                cv.plate = plateRoot;
                ImgW("Plate", plateRoot, V("plate.png"), CustomerView.PlateW, new Vector2(0, CustomerView.PlateY));
                cv.plateRing = Img("Ring", plateRoot, V("plate_ring.png"), new Vector2(190, 86), new Vector2(0, CustomerView.PlateY));
                cv.plateRing.gameObject.SetActive(false);
                cv.plateFood = BuildSkewer("Food", plateRoot, new Vector2(0, CustomerView.PlateY + 4), 0);
                cv.plateFoodGroup = cv.plateFood.gameObject.AddComponent<CanvasGroup>();
                cv.plateFoodGroup.blocksRaycasts = false;
                cv.plateFood.gameObject.SetActive(false);
                // the order is in this chat bubble over the head (Aaron 2026-12-07); the plate starts empty and the served
                // skewer lands on it (v2.1 had the order faded on the plate and the bubble off)
                // praise (user 2026-12-05, Sort Streak style, our colours): just the word, bubbly gradient letters with a
                // white rim and a soft warm shadow, a few sparkles drifting off it. No sticker, no stars.
                var praise = Rect("Praise", plateRoot, new Vector2(520, 140), new Vector2(0, CustomerView.PraiseY));
                cv.praise = praise;
                cv.praiseText = Text("Text", praise, "Yummy!", CustomerView.PraiseFont, Color.white, new Vector2(520, 120), Vector2.zero, _matPraise);
                cv.praiseText.textWrappingMode = TextWrappingModes.NoWrap;
                cv.praiseText.enableVertexGradient = true;
                cv.praiseStars = new Image[CustomerView.PraiseSparkles.Length];
                for (int s = 0; s < cv.praiseStars.Length; s++)
                {
                    var sp = CustomerView.PraiseSparkles[s];
                    cv.praiseStars[s] = ImgW($"Sparkle{s}", praise, S("VFX/fx_sparkle.png"), sp.z, new Vector2(sp.x, sp.y));
                }
                praise.gameObject.SetActive(false);
                cv.plus = Text("Plus", plateRoot, "+10", 46, new Color32(255, 220, 70, 255), new Vector2(160, 64), new Vector2(70, 40), _matBrownOutline);
                cv.plus.textWrappingMode = TextWrappingModes.NoWrap;
                cv.plus.gameObject.SetActive(false);
                ui.customers[i] = cv;
                layout.customerSlots[i] = slot;
            }

            // grills: customer trays + 2 helper trays + 1 for the Extra tray booster
            int grillCount = LevelGenerator.MaxGrills;
            ui.grills = new GrillView[grillCount];
            layout.grillSlots = new RectTransform[grillCount];
            var softRect = S("Generated/soft_rect.png"); var glowSp = S("Generated/glow.png");
            var steam = S("VFX/fx_steam.png"); var spark = S("VFX/fx_sparkle.png"); var perfect = S("UI/Words/word_perfect.png");
            for (int g = 0; g < grillCount; g++)
            {
                var root = Rect($"Grill{g}", grills, new Vector2(196, 800), new Vector2((g - 2) * 200, 0));
                var hit = root.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
                var gv = root.gameObject.AddComponent<GrillView>();
                gv.index = g; gv.rect = root;
                gv.shadow = Img("Shadow", root, softRect, new Vector2(GrillView.GrillW * 1.65f, 929), new Vector2(2, -20));
                gv.shadow.color = new Color(1, 1, 1, .42f);
                gv.ember = Img("Ember", root, glowSp, new Vector2(300, 940), Vector2.zero);
                gv.ember.color = new Color32(255, 110, 30, _art.grillGlow != null ? (byte)80 : (byte)0);   // v2 trays carry their own coal glow
                gv.glow = Img("Glow", root, glowSp, new Vector2(420, 1080), Vector2.zero);
                gv.glow.color = new Color32(255, 205, 70, 0);
                gv.highlight = Img("Highlight", root, glowSp, new Vector2(330, 980), Vector2.zero);
                gv.highlight.color = new Color(1f, .97f, .85f, 0f);
                // glow bed first, the grill (frame, coals, bars) on top: the glow shows through the gaps between the coals
                if (_art.grillDarkGlow != null)   // old split grill art only (v2 trays are one picture)
                {
                    gv.coalGlow = Img("CoalGlow", root, _art.grillDarkGlow, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                    gv.coalHotA = Img("CoalHotA", root, _art.grillDarkHotA, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                    gv.coalHotB = Img("CoalHotB", root, _art.grillDarkHotB, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                }
                gv.grill = Img("Grill", root, _art.grillDark, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                // fire sparks removed (Aaron 2026-11-18: too busy, add back later as particles)
                gv.flames = new Image[0];
                // Aaron 2026-12-16: "make the skewer longer, so the round head sticks out of the grill": the ring now
                // stands above the tray's top rim (GrillView.SkewerAbove), the point stays where it was; sliced, so only
                // the shaft gets longer
                float skW = (GrillView.GrillH - 20) * 97f / 1869f;
                float skBottom = 6 - (GrillView.GrillH - 20) * .5f, skTop = GrillView.GrillH * .5f + GrillView.SkewerAbove;
                gv.skewer = Img("Skewer", root, _art.skewer, new Vector2(skW, skTop - skBottom), new Vector2(0, (skTop + skBottom) * .5f));
                SliceStick(gv.skewer, skW);
                int slotCount = LevelGenerator.MaxCapacity;
                // cook show v4 (Satay Grill, user 2026-12-07): the glowing flare line along the skewer and the BACK half of
                // the flame tongues are drawn under the food; the front half, sparks and sizzle rings over it
                gv.cookBase = Img("CookBase", root, S("Generated/glow.png"), new Vector2(230, 700), Vector2.zero);
                gv.cookBase.color = new Color32(255, 172, 52, 0);
                gv.cookBase.gameObject.SetActive(false);
                gv.cookFlames = new Image[GrillView.CookFlameCount];
                for (int k = 0; k < GrillView.MaxSlots * GrillView.CookBackPer; k++) gv.cookFlames[k] = CookFlame(root, k);
                gv.slots = new RectTransform[slotCount]; gv.foods = new Image[slotCount]; gv.foodShadows = new Image[slotCount];
                gv.foils = new Image[slotCount];
                gv.sears = new Image[slotCount]; gv.sauces = new Image[slotCount];
                GrillView.SetCapacity(slotCount);
                for (int s = 0; s < slotCount; s++)
                {
                    var slot = Rect($"Slot{s}", root, new Vector2(180, 160), new Vector2(0, GrillView.SlotY[s]));
                    var fa = _art.foods[(g + s) % _art.foods.Length];
                    float w = fa.width * GrillView.FoodScale;
                    gv.foodShadows[s] = Img("Shadow", slot, fa.shadow, new Vector2(w, w) * GrillView.ShadowRatio, GrillView.ShadowOffset);
                    gv.foods[s] = Img("Food", slot, fa.grilled, new Vector2(w, w), Vector2.zero);
                    gv.sears[s] = Overlay("Sear", gv.foods[s].rectTransform, fa.sear);
                    gv.sauces[s] = Overlay("Sauce", gv.foods[s].rectTransform, fa.sauce);
                    gv.foils[s] = Img("Foil", slot, _art.foilWrap, new Vector2(w, w) * 1.12f, Vector2.zero);
                    gv.foils[s].gameObject.SetActive(false);
                    gv.slots[s] = slot;
                }
                for (int k = GrillView.MaxSlots * GrillView.CookBackPer; k < GrillView.CookFlameCount; k++) gv.cookFlames[k] = CookFlame(root, k);
                gv.cookEmbers = new Image[GrillView.CookEmberCount];
                for (int k = 0; k < gv.cookEmbers.Length; k++)
                {
                    gv.cookEmbers[k] = ImgW($"CookSpark{k}", root, V2Fx("spark_dot.png"), 16, Vector2.zero);
                    gv.cookEmbers[k].gameObject.SetActive(false);
                }
                gv.cookRings = new Image[3];
                for (int k = 0; k < gv.cookRings.Length; k++)
                {
                    gv.cookRings[k] = ImgW($"CookRing{k}", root, V2Fx("sizzle_ring.png"), 130, Vector2.zero);
                    gv.cookRings[k].gameObject.SetActive(false);
                }
                // locked tray (Sort Streak's locked flowers): dim layer + chains over the whole tray, a sign with the food
                var lockRoot = Rect("Lock", root, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                gv.lockRoot = lockRoot;
                // v3 (user 2026-12-05: "too low quality, visibility is confusing"): smoked-glass cover, crisp steel chains,
                // one gold padlock with the food that opens it in its window (Tools/ArtPipeline/make_lock_v3.py)
                gv.lockDim = Img("Dim", lockRoot, S("Generated/lock_glass_v3.png"), new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                gv.lockChains = Img("Chains", lockRoot, _art.lockChains, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                gv.lockChains.gameObject.SetActive(false);   // no chains (user 2026-12-05): glass cover + padlock only
                gv.lockSign = Img("Sign", lockRoot, S("Generated/lock_padlock_v4.png"), new Vector2(214, 244), new Vector2(0, 22));   // v4: chunkier, keyhole (user 2026-12-05)
                gv.lockFood = Img("Food", gv.lockSign.rectTransform, _art.foods[0].grilled, new Vector2(66, 66), new Vector2(0, -20));
                gv.lockFood.preserveAspect = true;
                gv.lockIcon = ImgW("Padlock", gv.lockSign.rectTransform, _art.iconLock, 104, new Vector2(0, -112));
                gv.lockIcon.gameObject.SetActive(false);   // the sign IS the padlock now
                // countdown tray (iKame curve L20): the sign shows the orders still to serve instead of a food
                gv.lockCount = Text("Count", gv.lockSign.rectTransform, "3", 54, new Color32(92, 46, 18, 255), new Vector2(80, 76), new Vector2(0, -20), _matPlain);
                gv.lockCount.gameObject.SetActive(false);
                lockRoot.gameObject.SetActive(false);
                // frozen tray (iKame curve L30): see-through ice over the food, a sign with the serves left before it melts
                var iceRoot = Rect("Ice", root, new Vector2(GrillView.GrillW, GrillView.GrillH), Vector2.zero);
                gv.iceRoot = iceRoot;
                gv.iceSheet = Img("Sheet", iceRoot, S("Generated/ice_sheet.png"), new Vector2(GrillView.GrillW - 4, GrillView.GrillH - 4), Vector2.zero);
                gv.iceSheet.color = new Color(1f, 1f, 1f, .78f);
                gv.iceSign = Img("Sign", iceRoot, S("Generated/disc.png"), new Vector2(150, 150), new Vector2(0, 60));
                gv.iceSign.color = new Color(.86f, .95f, 1f, 1f);
                gv.iceIcon = Img("Snowflake", gv.iceSign.rectTransform, S("Generated/snowflake.png"), new Vector2(84, 84), new Vector2(0, 22));
                gv.iceCount = Text("Count", gv.iceSign.rectTransform, "1", 52, new Color32(30, 70, 130, 255), new Vector2(140, 60), new Vector2(0, -40), _matPlain);
                iceRoot.gameObject.SetActive(false);
                // v4 grid: the customer's face on a round badge at the tray's top-left corner (helper trays: hidden)
                var badge = Img("Badge", root, V("disc_small.png"), new Vector2(92, 92), new Vector2(-84, 366));
                var badgeMask = Img("Mask", badge.rectTransform, S("Generated/disc.png"), new Vector2(72, 72), Vector2.zero);
                badgeMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                gv.badgeFace = Img("Face", badgeMask.rectTransform, _art.customers[0], new Vector2(240, 240), new Vector2(0, 21));
                gv.badge = badge.rectTransform;
                badge.gameObject.SetActive(false);
                gv.steam = new[]
                {
                    ImgH("Steam0", root, steam, 150, new Vector2(-34, 317)),
                    ImgH("Steam1", root, steam, 170, new Vector2(30, 347)),
                };
                var sp = new (float x, float y, float w)[] { (-92, 247, 70), (96, 97, 56), (-88, -173, 60), (92, -313, 74), (60, 367, 46) };
                gv.sparkles = new Image[sp.Length];
                for (int k = 0; k < sp.Length; k++) gv.sparkles[k] = ImgW($"Sparkle{k}", root, spark, sp[k].w, new Vector2(sp[k].x, sp[k].y));
                gv.perfect = ImgW("Perfect", root, perfect, 300, new Vector2(30, -381));
                // cook show props over the food: the bamboo fan waving at the side, the gochujang bottle sweeping down,
                // and the pop words (TMP, Satay Grill-style "Glazed!" / "Sizzling!")
                gv.cookFan = ImgW("CookFan", root, V("prop_fan.png"), 124, new Vector2(104, -40));
                gv.cookFan.rectTransform.pivot = new Vector2(.5f, .1f);
                gv.cookFan.gameObject.SetActive(false);
                // the sauce stream (a thin rounded line from the nozzle to the food), drawn under the bottle
                gv.cookSauce = Img("CookSauce", root, S("Generated/rounded.png"), new Vector2(14, 100), Vector2.zero);
                gv.cookSauce.type = Image.Type.Sliced; gv.cookSauce.pixelsPerUnitMultiplier = 7.5f;
                gv.cookSauce.color = new Color32(96, 34, 14, 255);
                gv.cookSauce.rectTransform.pivot = new Vector2(.5f, 1f);
                gv.cookSauce.gameObject.SetActive(false);
                gv.cookBottle = ImgW("CookBottle", root, V2Fx("sauce_bottle_paint.png"), 84, new Vector2(70, 200));   // Figma, Satay Grill-style brown sauce
                gv.cookBottle.rectTransform.pivot = new Vector2(.5f, .97f);   // the nozzle: the bottle turns and travels round it
                gv.cookBottle.rectTransform.localRotation = Quaternion.Euler(0, 0, 150);
                gv.cookBottle.gameObject.SetActive(false);
                gv.sizzleWord = Text("Sizzling", root, "Sizzling!", 58, new Color32(255, 214, 64, 255), new Vector2(360, 90), new Vector2(0, -330), _matBrownOutline);
                gv.sizzleWord.textWrappingMode = TextWrappingModes.NoWrap;
                gv.sizzleWord.gameObject.SetActive(false);
                gv.glazedWord = Text("Glazed", root, "Glazed!", 44, new Color32(255, 244, 226, 255), new Vector2(300, 70), new Vector2(40, -150), _matRedOutline);
                gv.glazedWord.textWrappingMode = TextWrappingModes.NoWrap;
                gv.glazedWord.gameObject.SetActive(false);
                // smoke wisps spread along the whole grill (Aaron 2026-11-18: lighter, along the length)
                gv.smokes = new Image[GrillView.SmokeCount];
                for (int k = 0; k < gv.smokes.Length; k++)
                {
                    gv.smokes[k] = ImgH($"Smoke{k}", root, S("VFX/fx_smoke.png"), 150, Vector2.zero);
                    gv.smokes[k].color = new Color(1, 1, 1, 0);
                    gv.smokes[k].gameObject.SetActive(false);
                }
                foreach (var st in gv.steam) st.gameObject.SetActive(false);
                foreach (var st in gv.sparkles) st.gameObject.SetActive(false);
                gv.perfect.gameObject.SetActive(false);
                root.gameObject.SetActive(g < 5);
                ui.grills[g] = gv;
                layout.grillSlots[g] = root;
            }

            // fly layer: pieces that travel between trays / to customers (a dragged stack can be a whole tray)
            var fly = Stretch("FlyLayer", grills);
            fly.anchorMin = fly.anchorMax = new Vector2(.5f, .5f); fly.sizeDelta = Vector2.zero;
            ui.flyLayer = fly;
            int flyerCount = LevelGenerator.MaxCapacity;
            ui.flyers = new RectTransform[flyerCount]; ui.flyerFoods = new Image[flyerCount]; ui.flyerShadows = new Image[flyerCount];
            ui.flyerFoils = new Image[flyerCount];
            for (int f = 0; f < flyerCount; f++)
            {
                var fr = Rect($"Flyer{f}", fly, new Vector2(180, 160), Vector2.zero);
                var fa = _art.foods[f];
                float w = fa.width * GrillView.FoodScale;
                ui.flyerShadows[f] = Img("Shadow", fr, fa.shadow, new Vector2(w, w) * GrillView.ShadowRatio, GrillView.ShadowOffset);
                ui.flyerFoods[f] = Img("Food", fr, fa.grilled, new Vector2(w, w), Vector2.zero);
                ui.flyerFoils[f] = Img("Foil", fr, _art.foilWrap, new Vector2(w, w) * 1.12f, Vector2.zero);
                ui.flyerFoils[f].gameObject.SetActive(false);
                ui.flyers[f] = fr;
                fr.gameObject.SetActive(false);
            }
            // the small skewer a finished order flies up on (drawn above the trays and the counter)
            ui.serveSkewer = BuildSkewer("ServeSkewer", fly, Vector2.zero, 0);
            ui.serveSkewer.gameObject.SetActive(false);


            // ---------------- safe area: HUD + boosters + toast
            var safe = Stretch("SafeArea", croot);
            safe.gameObject.AddComponent<SafeArea>();
            layout.safeArea = safe;
            var top = new Vector2(.5f, 1f);

            // ---- v2 HUD (Skewer Jam): orders pill (left) | "Level 12" + orders progress bar (centre) | coin pill (right).
            // Dark see-through pills with the icon over the left end and white numbers; pause moved to the booster row.
            var hud = V("pill_hud.png");
            var ordersPill = Sliced("OrdersPill", safe, hud, new Vector2(240, 72), new Vector2(170, -92), new Vector2(0, 1));
            // icon = one tteok on a small disc over the pill's left end (a tilted SkewerStack here sat off the pill)
            var oDisc = Img("IconDisc", ordersPill.transform, V("disc_small.png"), new Vector2(92, 92), new Vector2(-108, 2));
            Img("Icon", oDisc.transform, Load<Sprite>(Art + V2 + "Food/tteok.png"), new Vector2(70, 70), Vector2.zero);
            ui.ordersText = Text("Text", ordersPill.transform, "0/4", 44, Color.white, new Vector2(170, 72), new Vector2(20, 3), _matHudOutline);
            ui.ordersText.textWrappingMode = TextWrappingModes.NoWrap;
            // people waiting (the order queue), under the orders pill
            var waiting = Sliced("WaitingPill", safe, hud, new Vector2(150, 60), new Vector2(118, -170), new Vector2(0, 1));
            // Aaron 2026-12-16: "the people icon and the text are slightly shifted up compared to the panel": measured on
            // screen the icon sat 6 px and the number 2 px above the pill's middle; both now on it
            Img("Icon", waiting.transform, V("glyph_people.png"), new Vector2(64, 64), new Vector2(-34, -4));
            ui.waitingText = Text("Text", waiting.transform, "4", 42, Color.white, new Vector2(70, 60), new Vector2(30, 1), _matHudOutline);
            ui.waitingText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.waitingPill = waiting.gameObject;
            waiting.gameObject.SetActive(false);

            ui.levelText = Text("Level", safe, "Level 1", 56, Color.white, new Vector2(400, 74), new Vector2(0, -74), _matHudOutline, top);
            ui.levelText.textWrappingMode = TextWrappingModes.NoWrap;
            // difficulty tag (EASY ... SUPER HARD / HARD): a small tilted badge right of the level number
            ui.tierTag = Sliced("TierTag", ui.levelText.transform, S("Generated/rounded.png"), new Vector2(150, 40), new Vector2(170, 16));
            ui.tierTag.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            ui.tierTag.pixelsPerUnitMultiplier = 2.4f;
            ui.tierTag.color = new Color32(215, 38, 61, 255);
            ui.tierTagText = Text("Text", ui.tierTag.transform, "HARD", 26, Color.white, new Vector2(150, 40), new Vector2(0, 1), _matPlain);
            ui.tierTagText.fontStyle = FontStyles.Bold;
            ui.tierTagText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.tierTag.gameObject.SetActive(false);
            // orders progress: a slim dark bar under the level with a green fill (Skewer Jam's combo bar)
            var bar = Sliced("OrdersBar", safe, V("bar_combo_track.png"), new Vector2(260, 30), new Vector2(0, -126), top);
            var fill = Sliced("Fill", bar.transform, V("bar_combo_fill.png"), new Vector2(40, 22), Vector2.zero);
            var frt = fill.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0, .5f); frt.pivot = new Vector2(0, .5f);
            frt.anchoredPosition = new Vector2(4, 0);
            ui.ordersFill = frt;
            ui.ordersFillMax = 252f;

            var coinPill = Sliced("CoinPill", safe, hud, new Vector2(240, 72), new Vector2(-150, -92), new Vector2(1, 1));
            ui.coinText = Text("Text", coinPill.transform, "250", 44, Color.white, new Vector2(170, 72), new Vector2(20, 3), _matHudOutline);
            ui.coinText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.coinIcon = ImgW("Coin", coinPill.transform, V("icon_coin.png"), 88, new Vector2(-112, 2)).rectTransform;

            // ---- win streak (2026-12-16): flame + count under the coin pill, the mirror of the people-waiting pill
            ui.flameOn = Load<Sprite>(Art + V2 + "Streak/flame.png");
            ui.flameOut = Load<Sprite>(Art + V2 + "Streak/flame_out.png");
            var streak = Sliced("StreakPill", safe, hud, new Vector2(150, 60), new Vector2(-118, -170), new Vector2(1, 1));
            ui.streakFlame = Img("Flame", streak.transform, ui.flameOn, new Vector2(66, 66), new Vector2(-40, 4));
            ui.streakFlame.rectTransform.pivot = new Vector2(.5f, .1f);
            ui.streakFlame.rectTransform.anchoredPosition = new Vector2(-40, 4 - 66 * .4f);
            ui.streakText = Text("Text", streak.transform, "0", 42, Color.white, new Vector2(80, 60), new Vector2(28, 1), _matHudOutline);
            ui.streakText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.streakPill = streak.rectTransform;
            streak.gameObject.SetActive(false);

            // ---- Sizzle combo meter: "Combo x3" + a bar that drains while the next quick serve can still chain
            var combo = Sliced("ComboMeter", safe, hud, new Vector2(240, 70), new Vector2(-150, -250), new Vector2(1, 1));
            ui.comboMeter = combo.gameObject.AddComponent<CanvasGroup>();
            ui.comboMeter.blocksRaycasts = false; ui.comboMeter.interactable = false;
            ui.comboFlame = Img("Flame", combo.transform, ui.flameOn, new Vector2(70, 70), new Vector2(-92, 6));
            ui.comboText = Text("Text", combo.transform, "Combo x2", 36, Color.white, new Vector2(180, 50), new Vector2(22, 8), _matHudOutline);
            ui.comboText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.comboText.enableAutoSizing = true; ui.comboText.fontSizeMin = 22; ui.comboText.fontSizeMax = 36;
            var cbar = Sliced("Bar", combo.transform, V("bar_combo_track.png"), new Vector2(170, 18), new Vector2(22, -20));
            var cfill = Sliced("Fill", cbar.transform, V("bar_combo_fill.png"), new Vector2(162, 12), Vector2.zero);
            var cfr = cfill.rectTransform;
            cfr.anchorMin = cfr.anchorMax = new Vector2(0, .5f); cfr.pivot = new Vector2(0, .5f);
            cfr.anchoredPosition = new Vector2(4, 0);
            ui.comboFill = cfr; ui.comboFillMax = 162f;
            combo.gameObject.SetActive(false);

            // ---- v2 boosters: round cream discs with a chunky icon, red count badge or green "+"; locked ones are
            // blue-grey with a padlock and "Lv.N" (unlocked one by one: GameController.BoosterUnlock). Pause = the
            // rounded square on the right of the row (Skewer Jam). The row sits above the banner ad.
            string[] icons = { "icon_undo", "icon_hint", "icon_shuffle", "icon_add_skewer" };
            int[] counts = { 3, 2, 1, 1 };
            ui.boosters = new UnityEngine.UI.Button[4]; ui.boosterCounts = new TMP_Text[4];
            ui.boosterDiscs = new Image[4]; ui.boosterIcons = new Image[4]; ui.boosterBadges = new Image[4]; ui.boosterLocks = new RectTransform[4]; ui.boosterLockText = new TMP_Text[4];
            ui.boosterDiscOn = V("disc_booster.png"); ui.boosterDiscLocked = V("disc_locked.png");
            ui.badgeCount = V("badge_red.png"); ui.badgePlus = V("badge_plus.png");
            var bottom = new Vector2(.5f, 0f);
            float rowY = BannerH + BoosterRowY;
            for (int i = 0; i < 4; i++)
            {
                float x = -412 + i * 190;
                var t = Img($"Booster{i}", safe, ui.boosterDiscOn, new Vector2(156, 156), new Vector2(x, rowY), bottom);
                ui.boosterDiscs[i] = t;
                ui.boosterIcons[i] = Img("Icon", t.transform, S($"UI/Icons/{icons[i]}.png"), new Vector2(96, 96), new Vector2(0, 4));
                ui.boosterIcons[i].preserveAspect = true;
                var bd = Img("Badge", t.transform, ui.badgeCount, new Vector2(54, 54), new Vector2(52, -50));
                ui.boosterBadges[i] = bd;
                ui.boosterCounts[i] = Text("Count", bd.transform, counts[i].ToString(), 30, Color.white, new Vector2(54, 54), new Vector2(0, 1), _matPlain);
                ui.boosterCounts[i].textWrappingMode = TextWrappingModes.NoWrap;
                var lk = Rect("Lock", t.transform, new Vector2(156, 156), Vector2.zero);
                ImgW("Padlock", lk, S("UI/Icons/icon_lock.png"), 74, new Vector2(0, 10));
                var lp = Sliced("Pill", lk, S("Generated/rounded.png"), new Vector2(96, 40), new Vector2(0, -56));
                lp.color = new Color32(64, 84, 112, 255);
                ui.boosterLockText[i] = Text("Text", lp.transform, "Lv.5", 26, Color.white, new Vector2(96, 40), new Vector2(0, 1), _matPlain);
                ui.boosterLockText[i].textWrappingMode = TextWrappingModes.NoWrap;
                ui.boosterLocks[i] = lk;
                lk.gameObject.SetActive(false);
                ui.boosters[i] = Button(t);
            }
            var pause = ImgW("Pause", safe, V("btn_pause_disc.png"), 136, new Vector2(400, rowY), bottom);   // user 2026-12-05: booster-style disc, the square was "too formal"
            ui.pauseButton = Button(pause);

            // one message strip just above the boosters, shared by tips (levels 1-3) and short messages, so nothing
            // ever covers the trays, the food or the customers (StageLayout keeps the grills above it)
            var tipRt = Rect("Tip", safe, new Vector2(MsgW, MsgH), new Vector2(0, MsgY), bottom);
            ui.tip = tipRt.gameObject.AddComponent<CanvasGroup>();
            ui.tip.blocksRaycasts = false;
            ui.tip.alpha = 0f;
            // tutorial banner like the client's FishUp! ("Tap fish to fill the bowl!"): a white pill with bold navy text
            var tipSh = Sliced("Shadow", tipRt, S("Generated/rounded.png"), new Vector2(MsgW, MsgH), new Vector2(0, -8));
            tipSh.color = new Color(.05f, .1f, .25f, .22f);
            var tipBg = Sliced("Bg", tipRt, S("Generated/rounded.png"), new Vector2(MsgW, MsgH), Vector2.zero);
            tipBg.color = Color.white;
            ui.tipText = Text("Text", tipRt, "Tip", 40, Navy, new Vector2(MsgW - 50, MsgH - 8), new Vector2(0, 2), _matPlain);

            // Hard-level start card (user 2026-12-05, Sort Streak's start card in our colours): a grill-red band with a
            // flame badge and the challenge name, a white card with a "% of players" line, "Good luck!" floating after it.
            // Tap anywhere (or start dragging) and it gets out of the way. Filled by GameController.ShowHardCard.
            var hc = Rect("HardCard", safe, new Vector2(1080, 420), new Vector2(0, HardCardY));
            ui.hardCard = hc.gameObject.AddComponent<CanvasGroup>();
            ui.hardCard.blocksRaycasts = false; ui.hardCard.alpha = 0f;
            ui.hardBand = Img("Band", hc, V("hard_band.png"), new Vector2(1500, 150), new Vector2(0, 70)).rectTransform;
            ui.hardTitle = Text("Title", ui.hardBand, "Chef's Challenge", 54, Color.white, new Vector2(900, 90), new Vector2(0, -8), _matRedOutline);
            ui.hardTitle.textWrappingMode = TextWrappingModes.NoWrap;
            var coinChip = Rect("Coins", ui.hardBand, new Vector2(150, 70), new Vector2(HardCoinsX, -8));
            ImgW("Coin", coinChip, V("icon_coin.png"), 58, new Vector2(-34, 0));
            var x2 = Text("X2", coinChip, "x2", 48, new Color32(255, 230, 90, 255), new Vector2(90, 64), new Vector2(34, 2), _matRedOutline);
            x2.textWrappingMode = TextWrappingModes.NoWrap;
            ui.hardBadge = ImgW("Badge", hc, V("hard_badge.png"), 150, new Vector2(0, 160)).rectTransform;
            ui.hardPanel = Sliced("Panel", hc, V("hard_panel.png"), new Vector2(HardPanelW, 150), new Vector2(0, -78)).rectTransform;
            ui.hardLine = Text("Line", ui.hardPanel, "Only <color=#EE6A12>42.6%</color> of chefs serve every order here.", 40, Navy, new Vector2(HardPanelW - 80, 120), new Vector2(0, 6), _matPlain);
            ui.hardGoodLuck = Text("GoodLuck", hc, "Good luck!", CustomerView.PraiseFont, Color.white, new Vector2(700, 120), new Vector2(0, 0), _matPraise);
            ui.hardGoodLuck.textWrappingMode = TextWrappingModes.NoWrap;
            ui.hardGoodLuck.enableVertexGradient = true;
            ui.hardGoodLuck.colorGradient = new VertexGradient(new Color32(255, 200, 226, 255), new Color32(255, 200, 226, 255), new Color32(236, 66, 132, 255), new Color32(236, 66, 132, 255));
            ui.hardGoodLuck.gameObject.SetActive(false);

            var toastRt = Rect("Toast", safe, new Vector2(MsgW, MsgH), new Vector2(0, MsgY), bottom);
            ui.toast = toastRt.gameObject.AddComponent<CanvasGroup>();
            ui.toast.blocksRaycasts = false;
            ui.toast.alpha = 0f;
            var toastSh = Sliced("Shadow", toastRt, S("Generated/rounded.png"), new Vector2(MsgW, MsgH), new Vector2(0, -8));
            toastSh.color = new Color(.05f, .1f, .25f, .22f);
            var toastBg = Sliced("Bg", toastRt, S("Generated/rounded.png"), new Vector2(MsgW, MsgH), Vector2.zero);
            toastBg.color = Color.white;
            ui.toastText = Text("Text", toastRt, "Toast", 36, Navy, new Vector2(MsgW - 50, MsgH - 8), new Vector2(0, 2), _matPlain);

            // ---------------- tutorial hand (above the board and HUD, under the popups)
            BuildHand(ui, croot);

            // ---------------- home screen (meta): over the game, under the popups and the loading screen
            BuildHome(ui, croot);

            // ---------------- popups
            var popups = Stretch("Popups", croot);
            BuildWinPopup(ui, popups);
            BuildPausePopup(ui, popups);
            BuildStuckPopup(ui, popups);
            BuildMessagePopup(ui, popups);
            BuildStreakPopup(ui, popups);
            BuildDailyPopup(ui, popups);
            BuildDecorPopup(ui, popups);
            BuildUnlockPopup(ui, popups);

            // ---------------- banner ad strip (v2): above every screen and popup, under the loading screen
            BuildBanner(ui, croot);

            // ---------------- loading screen (on top of everything, visible from the first frame)
            BuildLoading(ui, croot);
            BuildUpdatePopup(ui, croot);   // over the loading screen: the force-update check runs at launch

            // ---------------- PC creative build: F12 cheat menu (above everything; hidden, and never opened on phones)
            BuildCheatPanel(ui, croot);

            // ---------------- game
            var gameGo = new GameObject("Game");
            var gc = gameGo.AddComponent<GameController>();
            gc.art = _art; gc.bank = bank; gc.ui = ui; gc.audioManager = am;
            gc.demoBank = AssetDatabase.LoadAssetAtPath<LevelBank>("Assets/GrillSort/Data/DemoLevelBank.asset");

            layout.activeGrills = 5;
            layout.Apply();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }

        // Loading screen (2026-11-21, user: like the client's other game, FishUp!). v1 (theme background + grill/sign
        // stickers + text letters) was rejected as a collage, so v2 is built like theirs: ONE painted full-screen scene
        // (Loading/keyart_default.png; a theme can override it with ThemeDef.loadingArt), a real logo image (placeholder
        // until the name is final) and a mascot (sausage chef) that pops in and hops off. Steam and embers rise from the
        // painted grill; they are children of the cover-fit background, placed in its normalised coordinates, so they stay
        // on the grill on any aspect. Logo / mascot / bar sit inside the safe area.
        // The iKame splash is Unity's own startup splash (Project Settings > Player > Splash Image), set up once by hand /
        // by Claude 2026-11-22: logo = iKame Flame Mascot Logo, background = Loading/splash_bg.png (purple + glow, from the
        // client's reference). Run Full Setup does NOT touch it, so changes made there stay.
        // places on keyart_korean_sj4 (fraction of its height from the top), measured against Skewer Jam's loading screen
        // 2026-12-13 L04 key art (approved mockup): the logo over the sky, centred 17.5% from the top; the bar on the table
        const float LoadingLogoY = .175f, LoadingBarY = .895f, LoadingLogoScale = .75f, LoadingFocusX = .1f;

        [System.Serializable] class LayerRect { public float w, h, x, y, rw, rh, frontY; }

        /// <summary>
        /// The loading hero as her own layer (user 2026-12-13: "make sure to have the character separate"): the key art is
        /// the kitchen without her (r1_plate), she is a child image at her place (r1_layers.json, normalised so it follows
        /// the cover-fit), and the table (r1_front) is drawn over her so she stands behind it. Tools/ArtPipeline/
        /// make_loading_layers.py. No files = the single key art, no hero.
        /// </summary>
        static void BuildLoadingLayers(GameUi ui, RectTransform bg)
        {
            string dir = Art + V2 + "Loading/";
            var hero = Load<Sprite>(dir + "r1_hero.png"); var front = Load<Sprite>(dir + "r1_front.png");
            ui.loadingHero = null; ui.loadingHeroRises = false;
            if (hero == null || front == null || !File.Exists(dir + "r1_layers.json") || _art.loadingKeyArt == null
                || !_art.loadingKeyArt.name.StartsWith("r1_")) return;
            var r = JsonUtility.FromJson<LayerRect>(File.ReadAllText(dir + "r1_layers.json"));
            RectTransform Place(string name, Sprite sp, float x, float y, float w, float h, Vector2 pivot)
            {
                var im = Img(name, bg, sp, Vector2.zero, Vector2.zero);
                var rt = im.rectTransform;
                rt.anchorMin = new Vector2(x / r.w, 1f - (y + h) / r.h);
                rt.anchorMax = new Vector2((x + w) / r.w, 1f - y / r.h);
                rt.offsetMin = rt.offsetMax = Vector2.zero; rt.pivot = pivot;
                im.raycastTarget = false;
                return rt;
            }
            ui.loadingHero = Place("Hero", hero, r.x, r.y, r.rw, r.rh, new Vector2(.5f, 0f));   // pivot at her feet: breathing
            ui.loadingHeroRises = true;
            Place("Front", front, 0, r.frontY, r.w, r.h - r.frontY, new Vector2(.5f, .5f));
        }

        [System.Serializable] class LeafRect { public string name; public float x, y, w, h, px, py; }
        [System.Serializable] class Spot { public float x, y, s; }
        [System.Serializable] class GrillLine { public float x0, x1, y; }
        [System.Serializable] class LeafLayers { public float w, h; public LeafRect[] leaves; public LeafRect hero; public Spot[] lights, steam; public GrillLine grill; }

        /// <summary>The layer file of the loading key art: "&lt;art&gt;_layers.json" where the art is "&lt;art&gt;_plate.png" (beach_n2, street_z5).</summary>
        static LeafLayers LoadingLayers(out string prefix)
        {
            prefix = null;
            if (_art.loadingKeyArt == null || !_art.loadingKeyArt.name.EndsWith("_plate") || _art.loadingKeyArt.name.StartsWith("r1_")) return null;
            prefix = _art.loadingKeyArt.name.Substring(0, _art.loadingKeyArt.name.Length - "_plate".Length);
            string path = Art + V2 + "Loading/" + prefix + "_layers.json";
            return File.Exists(path) ? JsonUtility.FromJson<LeafLayers>(File.ReadAllText(path)) : null;
        }

        /// <summary>
        /// Parts of the loading key art on their own layers (Tools/ArtPipeline/make_beach_layers.py, make_street_layers.py):
        /// "&lt;art&gt;_layers.json" gives each piece's rect in the art's px (y from the top) and its pivot (Unity pivot space).
        /// leaves = palm fronds / tree crowns swayed by the wind (user 2026-12-14: "flowing a bit like real"); hero = the
        /// street vendor, breathing; lights = warm twinkles over the bulbs. GameController.LoadingAmbient animates them.
        /// </summary>
        static void BuildLeafLayers(GameUi ui, RectTransform bg)
        {
            string dir = Art + V2 + "Loading/";
            ui.loadingLeaves = new RectTransform[0];
            ui.loadingLights = new Image[0];
            var js = LoadingLayers(out _);
            if (js == null) return;
            RectTransform Place(LeafRect l, string label)
            {
                var sp = Load<Sprite>(dir + l.name + ".png");
                if (sp == null) return null;
                var im = Img(label + l.name, bg, sp, Vector2.zero, Vector2.zero);
                var rt = im.rectTransform;
                rt.anchorMin = new Vector2(l.x / js.w, 1f - (l.y + l.h) / js.h);
                rt.anchorMax = new Vector2((l.x + l.w) / js.w, 1f - l.y / js.h);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                // a pivot change keeps the rect where the anchors put it (offsets are recomputed from the new pivot)
                rt.pivot = new Vector2(l.px, l.py); rt.offsetMin = rt.offsetMax = Vector2.zero;
                im.raycastTarget = false;
                return rt;
            }
            if (js.hero != null && !string.IsNullOrEmpty(js.hero.name))
            {
                ui.loadingHero = Place(js.hero, "Hero_");
                ui.loadingHeroRises = false;
            }
            var list = new List<RectTransform>();
            foreach (var l in js.leaves ?? new LeafRect[0]) { var rt = Place(l, "Leaf_"); if (rt != null) list.Add(rt); }
            ui.loadingLeaves = list.ToArray();
        }

        /// <summary>Warm bulb twinkles over the key art (after the steam so they draw on top); art px -> normalised anchors.</summary>
        static void BuildLoadingLights(GameUi ui, RectTransform bg)
        {
            var js = LoadingLayers(out _);
            var spots = js?.lights ?? new Spot[0];
            ui.loadingLights = new Image[spots.Length];
            var glow = S("Generated/glow.png");
            for (int i = 0; i < spots.Length; i++)
            {
                float sz = spots[i].s * 1.44f * 2.8f;   // ~1080 / 752 canvas px per art px, a soft halo ~3x the bulb
                ui.loadingLights[i] = Img($"Bulb{i}", bg, glow, new Vector2(sz, sz), Vector2.zero, new Vector2(spots[i].x / js.w, 1f - spots[i].y / js.h));
                ui.loadingLights[i].color = new Color(1f, .82f, .45f, 0f);
                ui.loadingLights[i].raycastTarget = false;
            }
        }

        [System.Serializable] class LogoPart { public string name; public int row; public float x, y; public int w, h; }
        [System.Serializable] class LogoParts { public int w, h; public LogoPart[] parts; }

        /// <summary>
        /// The loading logo as layers (user 2026-12-13: Foodie Fever's logo builds itself up, ours didn't move): the logo
        /// image shows the backing (LogoParts/plate.png) and every letter / food is a child image at its place
        /// (Tools/ArtPipeline/split_logo_parts.py, parts.json in the logo's px). GameController.LogoBuild animates them.
        /// No parts on disk = the old single logo.
        /// </summary>
        static void BuildLogoParts(GameUi ui)
        {
            string dir = Art + "Loading/LogoParts/";
            var plate = Load<Sprite>(dir + "plate.png");
            if (plate == null || !File.Exists(dir + "parts.json")) { ui.loadingLogoParts = new RectTransform[0]; ui.loadingLogoRows = new int[0]; return; }
            var js = JsonUtility.FromJson<LogoParts>(File.ReadAllText(dir + "parts.json"));
            ui.loadingLogo.GetComponent<Image>().sprite = plate;
            float k = ui.loadingLogo.sizeDelta.x / js.w;
            int n = js.parts.Length;
            ui.loadingLogoParts = new RectTransform[n]; ui.loadingLogoRows = new int[n];
            for (int i = 0; i < n; i++)
            {
                var p = js.parts[i];
                var im = Img(p.name, ui.loadingLogo, Load<Sprite>(dir + p.name + ".png"), new Vector2(p.w, p.h) * k,
                    new Vector2((p.x - js.w / 2f) * k, (js.h / 2f - p.y) * k));
                ui.loadingLogoParts[i] = im.rectTransform; ui.loadingLogoRows[i] = p.row;
            }
        }

        static void BuildLoading(GameUi ui, Transform croot)
        {
            var root = Stretch("Loading", croot);
            ui.loading = root.gameObject.AddComponent<CanvasGroup>();
            var bgBack = Img("Back", root, null, Vector2.zero, Vector2.zero, null, true);   // blocks input while loading
            var brt = bgBack.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
            bgBack.color = new Color32(38, 20, 10, 255);
            ui.loadingBg = Img("Background", root, _art.loadingKeyArt, new Vector2(1024, 1536), Vector2.zero);
            var fit = ui.loadingBg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var ka = _art.loadingKeyArt;
            fit.aspectRatio = ka != null ? ka.rect.width / ka.rect.height : 1024f / 1536f;
            var bg = ui.loadingBg.rectTransform;
            // street cart art (user 2026-12-14: "the trolley a little right, the flower pot more visible"): on screens
            // narrower than the art the crop comes mostly off the RIGHT side (pivot x .1 of the spare width on the left);
            // GameController.CenterLoadingUi keeps the logo / bar / version centred on the screen
            if (ka != null && ka.name.StartsWith("street_")) bg.pivot = new Vector2(LoadingFocusX, .5f);
            BuildLoadingLayers(ui, bg);
            BuildLeafLayers(ui, bg);
            // steam + embers over the painted grill (normalised art coords, from the bottom-left)
            var steam = S("VFX/fx_steam.png");
            // beach art (user 2026-12-14: "real steam here as well"): 6 soft puffs rising off the food on the grill
            bool beach = _art.loadingKeyArt != null && _art.loadingKeyArt.name.StartsWith("beach_n2");
            var lay = LoadingLayers(out _);
            var steamSpots = lay?.steam ?? new Spot[0];   // street cart (2026-12-14): the pot + along the grill
            ui.loadingSteam = new Image[steamSpots.Length > 0 ? steamSpots.Length : beach ? 6 : 4];
            for (int i = 0; i < ui.loadingSteam.Length; i++)
            {
                var at = steamSpots.Length > 0 ? new Vector2(steamSpots[i].x / lay.w, 1f - steamSpots[i].y / lay.h)
                    : beach ? new Vector2(.27f + i * .1f, .37f) : new Vector2(.38f + i * .08f, .34f);
                ui.loadingSteam[i] = ImgH($"Steam{i}", bg, steam, steamSpots.Length > 0 ? 170 : beach ? 230 : 200, Vector2.zero, at);
                ui.loadingSteam[i].color = new Color(1, 1, 1, 0);
                ui.loadingSteam[i].enabled = beach || steamSpots.Length > 0;   // user 2026-12-04: Skewer Jam's still screen; the beach grill steams
            }
            var ember = S("Generated/glow.png");
            ui.loadingEmbers = new Image[12];
            for (int i = 0; i < ui.loadingEmbers.Length; i++)
            {
                ui.loadingEmbers[i] = Img($"Ember{i}", bg, ember, Vector2.one * (20 + (i * 7) % 18), Vector2.zero, new Vector2(.3f + (i * .037f) % .4f, .56f));
                ui.loadingEmbers[i].color = new Color(1f, .62f, .18f, 0f);
                ui.loadingEmbers[i].enabled = false;   // v2 calm loading (Skewer Jam): no embers
                if (lay?.grill != null && lay.grill.x1 > lay.grill.x0)
                {
                    // street cart (2026-12-14): little sparks rise off the grill
                    float gx = lay.grill.x0 + (lay.grill.x1 - lay.grill.x0) * ((i * .618f) % 1f);
                    var ert = ui.loadingEmbers[i].rectTransform;
                    ert.anchorMin = ert.anchorMax = new Vector2(gx / lay.w, 1f - lay.grill.y / lay.h);
                    ert.sizeDelta = Vector2.one * (10 + (i * 5) % 9);
                    ui.loadingEmbers[i].enabled = true;
                }
            }
            BuildLoadingLights(ui, bg);

            var content = Stretch("Content", root);
            content.gameObject.AddComponent<SafeArea>();
            var top = new Vector2(.5f, 1f); var bottom = new Vector2(.5f, 0f);

            ui.loadingRays = Img("Rays", content, S("Generated/rays.png"), new Vector2(1500, 1500), new Vector2(0, -400), top);
            ui.loadingRays.color = new Color(1f, .92f, .6f, .22f);   // subtle: the user found the screen too busy
            ui.loadingRays.enabled = false;   // v2 calm loading: no rays
            // logo_sss.png is 1509x970 (grill-lid topper over a two-line name); clear of the grill. The mascot stands in the
            // empty corner right of "Sort", under "Streak".
            // v2 (Skewer Jam): the logo alone, centred over the calm sky; no mascot
            // user 2026-12-04: "the proportion of each element should be the same as Skewer Jam": the logo and the bar are
            // anchored to the key art (normalised coords), so they keep Skewer Jam's places on every screen shape: logo
            // centred at 24.5% from the top (~66% of a phone's width), bar ON the table's front edge (86.5%), version under it
            ui.loadingLogo = Img("Logo", bg, _art.logo, _art.logo != null ? new Vector2(740, 740 * _art.logo.rect.height / _art.logo.rect.width) : new Vector2(700, 450), Vector2.zero, new Vector2(.5f, 1f - LoadingLogoY)).rectTransform;
            // the user's own size (2026-12-13, set by hand to 0.75; LayoutKeeper doesn't track this object, so it is built in)
            ui.loadingLogo.localScale = new Vector3(LoadingLogoScale, LoadingLogoScale, 1f);
            BuildLogoParts(ui);
            var mascotImg = Img("Mascot", content, _art.mascot, new Vector2(210, 346), new Vector2(370, -660), top);
            mascotImg.enabled = false;
            ui.loadingMascot = mascotImg.rectTransform;
            ui.loadingMascot.pivot = new Vector2(.5f, 0f);   // bounces / squashes from the feet
            var spark = S("VFX/fx_sparkle.png");
            var sparkSpots = new Vector2[] { new(-420, -260), new(400, -230), new(-360, -760), new(260, -820), new(-120, -170), new(120, -880) };
            ui.loadingSparkles = new Image[sparkSpots.Length];
            for (int i = 0; i < sparkSpots.Length; i++)
            {
                ui.loadingSparkles[i] = ImgW($"Sparkle{i}", content, spark, i % 2 == 0 ? 70 : 52, sparkSpots[i], top);
                ui.loadingSparkles[i].color = new Color(1, 1, 1, 0);
                ui.loadingSparkles[i].enabled = false;   // v2 calm loading
            }

            // v2 loading bar (Skewer Jam): a long rounded bar near the bottom, blue fill, the % inside, version under it
            // Skewer Jam's bar: thick orange frame, dark track, glossy blue fill, white % inside
            const float barW = 660f, barH = 76f;
            var bar = Sliced("Bar", bg, V("loading_frame.png"), new Vector2(barW, barH), Vector2.zero, new Vector2(.5f, 1f - LoadingBarY));
            var fillSprite = File.Exists(Art + V2UiKit + "bar_fill_green.png") ? V("bar_fill_green.png") : V("bar_fill_blue.png");   // S03: green fill
            var fill = Sliced("Fill", bar.transform, fillSprite, new Vector2(60, barH - 28), Vector2.zero);
            var frt = fill.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0, .5f); frt.pivot = new Vector2(0, .5f);
            frt.anchoredPosition = new Vector2(14, 0);
            ui.loadingBarFill = frt;
            ui.loadingBarMax = barW - 28f;
            // 2026-12-13 (reference + approved mockup): "Loading..." sits above the bar, no percentage
            // centred on the bar's centre line (anchor = the bar's middle), static text like the reference
            ui.loadingText = Text("Text", bar.transform, "Loading...", 52, Color.white, new Vector2(barW, 70), new Vector2(0, barH / 2 + 44), _matBrownOutline);
            ui.loadingText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.loadingText.alignment = TextAlignmentOptions.Center;
            // gentle snowfall over the winter key art (the reference's loading screen has drifting snow too)
            var flake = S("Generated/glow.png");
            bool winterArt = _art.loadingKeyArt != null && _art.loadingKeyArt.name.Contains("winter");   // no snow on the beach
            ui.loadingSnow = new Image[winterArt ? 22 : 0];
            for (int i = 0; i < ui.loadingSnow.Length; i++)
            {
                float sz = 14 + (i * 7) % 16;
                ui.loadingSnow[i] = Img($"Snow{i}", bg, flake, new Vector2(sz, sz), Vector2.zero, new Vector2(((i * .618f) % 1f) * .96f + .02f, 1f - ((i * .377f) % 1f)));
                ui.loadingSnow[i].color = new Color(1f, 1f, 1f, 0f);
                ui.loadingSnow[i].raycastTarget = false;
            }
            ui.loadingLogo.SetAsLastSibling();
            var ver = Text("Version", bg, "Version: " + PlayerSettings.bundleVersion, 32, Color.white, new Vector2(600, 50), new Vector2(0, -86), _matBrownOutline, new Vector2(.5f, 1f - LoadingBarY));
            ver.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // Tutorial hand (2026-11-21): a cartoon glove that shows the move (press on the piece, drag to the tray, release).
        // Pivot = the fingertip (Tools/ArtPipeline/cut_hand.py), so it points exactly at the target.
        // v4 glove (back of the hand, finger up-left at 45 degrees, like the client's FishUp! tap hand): fingertip pivot
        // from Tools/ArtPipeline/cut_hand.py
        static readonly Vector2 HandPivot = new Vector2(.078f, .9f);   // Pngtree glove (user pick), glow removed: Tools/ArtPipeline/cut_hand_pngtree.py

        static void BuildHand(GameUi ui, Transform croot)
        {
            var layer = Stretch("HandLayer", croot);
            ui.handLayer = layer;
            ui.handRing = Img("Ring", layer, S("Generated/glow.png"), new Vector2(150, 150), Vector2.zero);
            ui.handRing.color = new Color(1, 1, 1, 0);
            ui.handGhost = Img("Ghost", layer, _art.foods[0].grilled, new Vector2(150, 150), Vector2.zero);
            ui.handGhost.color = new Color(1, 1, 1, 0);
            // the glove: a soft shadow under it (it is white, and sits on light food), both faded by one CanvasGroup
            var hand = Rect("Hand", layer, new Vector2(GameController.HandSize, GameController.HandSize), Vector2.zero);
            hand.pivot = HandPivot;
            ui.handGroup = hand.gameObject.AddComponent<CanvasGroup>();
            ui.handGroup.blocksRaycasts = false; ui.handGroup.interactable = false;
            var sh = Img("Shadow", hand, S("UI/Icons/icon_hand.png"), new Vector2(GameController.HandSize, GameController.HandSize), new Vector2(8, -14));
            sh.color = new Color(.1f, .12f, .25f, .28f);
            ui.handImage = Img("Glove", hand, S("UI/Icons/icon_hand.png"), new Vector2(GameController.HandSize, GameController.HandSize), Vector2.zero);
            ui.hand = hand;
            ui.hand.gameObject.SetActive(false);
        }

        /// <summary>A small skewer (stick + one image per piece), see <see cref="SkewerStack"/>.</summary>
        static Sprite V2Fx(string file) => Load<Sprite>($"{Art}{V2}CookFx/{file}");

        /// <summary>A layer stretched over a food image (follows its size, pose and tilt), see-through until the cook show.</summary>
        static Image Overlay(string name, RectTransform food, Sprite sp)
        {
            var img = Img(name, food, sp, Vector2.zero, Vector2.zero);
            var r = img.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; r.anchoredPosition = Vector2.zero;
            img.color = new Color(1f, 1f, 1f, 0f);
            return img;
        }

        /// <summary>One flame tongue of the cook show (base at the pivot; GameController.CookShow places and bursts it).</summary>
        static Image CookFlame(Transform root, int k)
        {
            // code-drawn flame spikes (make_cook_fx.py): the user's pick 2026-12-07 over the painted Figma flames
            // (CookFx/flame_paint_*, kept on disk, unused)
            var f = Img($"CookFlame{k}", root, V2Fx(k % 2 == 0 ? "flame_spike_a.png" : "flame_spike_b.png"), GrillView.CookFlameSize, Vector2.zero);
            f.rectTransform.pivot = new Vector2(.5f, .04f);
            f.gameObject.SetActive(false);
            return f;
        }

        /// <summary>The skewer sprite as a vertical 9-slice drawn at the scale that maps its 97 px width onto
        /// <paramref name="width"/>: ring and point at their true shape, any length.</summary>
        static void SliceStick(Image img, float width)
        {
            if (img.sprite == null || img.sprite.border.w <= 0f) return;   // no border (old skewer art): plain stretch
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = img.sprite.rect.width / width * (100f / img.sprite.pixelsPerUnit);
        }

        static SkewerStack BuildSkewer(string name, Transform parent, Vector2 pos, int food)
        {
            var rt = Rect(name, parent, new Vector2(10, 10), pos);
            var sk = rt.gameObject.AddComponent<SkewerStack>();
            sk.rect = rt;
            sk.stick = Img("Stick", rt, _art.skewer, new Vector2(SkewerStack.StickWidth, 400), Vector2.zero);
            SliceStick(sk.stick, SkewerStack.StickWidth);
            sk.foods = new Image[LevelGenerator.MaxCapacity];
            sk.sears = new Image[sk.foods.Length]; sk.sauces = new Image[sk.foods.Length];
            for (int i = 0; i < sk.foods.Length; i++)
            {
                sk.foods[i] = Img($"Food{i}", rt, _art.foods[food].grilled, new Vector2(150, 150), Vector2.zero);
                sk.sears[i] = Overlay("Sear", sk.foods[i].rectTransform, _art.foods[food].sear);
                sk.sauces[i] = Overlay("Sauce", sk.foods[i].rectTransform, _art.foods[food].sauce);
            }
            sk.Set(_art.foods[food], 4, _art.foods[food].width);
            return sk;
        }

        /// <summary>
        /// Every popup is the Settings popup's frame (S08 mockup, user 2026-12-13: "make all the other popups exactly like
        /// this one"): the same window art (UI_S08/panel.png, 938 wide, 9-sliced at its native pixels so only the flat
        /// middle stretches for a shorter or taller popup), the same red plaque, title and close button at the same
        /// offsets from the window's top, the same pills (<see cref="S08Pill"/>), cream wells (<see cref="S08Well"/>),
        /// ink and text sizes. Content runs from the plaque's visible bottom (<see cref="S08PlaqueBottom"/> under the
        /// window top) to the face's bottom (<see cref="S08FaceBottom"/> over the window bottom) with
        /// <see cref="S08Gap"/> (the Settings gap under the plaque) between every block; <see cref="S08Height"/> sizes a
        /// popup from its content. <paramref name="width"/> is ignored (all popups are 938 wide).
        /// </summary>
        static (CanvasGroup group, RectTransform panel) Popup(string name, Transform parent, float width, string title, out TextMeshProUGUI titleText, float height = 0f)
        {
            var root = Stretch(name, parent);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            var dim = Img("Dim", root, null, Vector2.zero, Vector2.zero, null, true);
            var drt = dim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            dim.color = new Color(.05f, .02f, 0f, .8f);
            float h = height > 0f ? height : S08PanelH;
            // the Settings window's place on a 1080 x 1920 screen: left 67, centre y 982 (local -4, -22)
            var panel = Rect("Panel", root, new Vector2(S08W, h), new Vector2(-4f, -22f));
            var pimg = panel.gameObject.AddComponent<Image>(); pimg.sprite = V("panel.png"); pimg.raycastTarget = true;
            pimg.type = Image.Type.Sliced; pimg.pixelsPerUnitMultiplier = 1f;
            panel.localScale = Vector3.one * GameController.PopupScale;   // user 2026-12-13: every popup at 0.9 (OpenPopup tweens to it)
            var tabImg = Img("Header", panel, V("header_tab.png"), new Vector2(S08PlaqueW, 211f), new Vector2(8.5f, h / 2f - 67.5f));
            tabImg.type = Image.Type.Sliced; tabImg.pixelsPerUnitMultiplier = 1f;   // native size = the Settings plaque; wider titles stretch only its middle
            titleText = Text("Title", panel, title, S08TitleSize, Color.white, new Vector2(S08PlaqueW - 37f, 150f), Vector2.zero, _matS08Title);
            S08Text(titleText, panel, 0, 0, S08TitleSize, new Vector2(S08PlaqueW - 37f, 150f), _matS08Title, Color.white);
            titleText.rectTransform.anchoredPosition = new Vector2(.9f, h / 2f - 59.5f);
            titleText.fontSizeMin = 70f;
            // one plaque size on every popup (the Settings one): a long title shrinks (autosize, down to 70) to fit it
            root.gameObject.SetActive(false);
            return (cg, panel);
        }

        /// <summary>The red round close button, where it sits on the Settings window (150 x 148 sprite, 90 under the top).</summary>
        static UnityEngine.UI.Button CloseBtn(RectTransform panel)
        {
            var img = Img("Close", panel, V("close_red.png"), new Vector2(150f, 148f), new Vector2(400f, panel.sizeDelta.y / 2f - 90f), null, true);
            return Button(img);
        }

        // S08 frame, measured on the Settings popup at screen scale (UI_S08/layout.json + the sprites' visible edges):
        // window 938 x 1044; plaque 597 x 211 (visible bottom 160 under the window top); face bottom 32 over the window
        // bottom; the gap under the plaque 43; pills 373 x 186 visible, Restart / Continue centres at x -199 / +193.5;
        // the cream well 756 wide visible; label ink S08Ink at 50, small text 37, pill labels 63.5, title 106.
        const float S08W = 938f, S08PanelH = 1044f, S08PlaqueW = 598f, S08PlaqueBottom = 160f, S08FaceBottom = 32f, S08Gap = 43f,
            S08PillW = 373f, S08PillH = 186f, S08PillL = -199f, S08PillR = 193.5f, S08PillC = -2.75f, S08WellW = 756f,
            S08TitleSize = 106f, S08Label = 50f, S08PillText = 63.5f;
        // old names still used by a few layouts
        const float PlaqueH = 211f, PlaqueY = 40f, PlaqueBottom = S08PlaqueBottom, FaceInset = S08FaceBottom, TitleFaceY = 2f, PlaqueRaise = 0f;

        /// <summary>Window height for <paramref name="content"/> px of blocks: plaque bottom + gap + content + gap + face bottom.</summary>
        static float S08Height(float content) => S08PlaqueBottom + S08Gap + content + S08Gap + S08FaceBottom;

        /// <summary>Top of the content (one gap under the plaque), in the panel's local units.</summary>
        static float S08Top(RectTransform panel) => panel.sizeDelta.y / 2f - S08PlaqueBottom - S08Gap;

        /// <summary>The usable face: plaque bottom, face bottom, half the well width.</summary>
        static (float top, float bottom, float half) PopupInner(RectTransform panel)
        {
            float h = panel.sizeDelta.y;
            return (h / 2 - S08PlaqueBottom, -h / 2 + S08FaceBottom, S08WellW / 2f);
        }

        // The Settings grid, as distances DOWN from the window's top edge (user 2026-12-13: "the sizes and all the things
        // are not correct"): every popup copies it. Cream well (visible) from 203 down; inside it the tiles start 42 under
        // its top and the labels sit 294.9 under its top; the pills' visible centre 92.5 + 93 under the well; the band under
        // the pills is 185 (Restore 53.5 and Version 115.5 under the pills' visible bottom); with no band the window ends
        // 92.5 + 32 under the pills (the gap above them, then the face's bottom rim). Wide blocks (756) stay out of the
        // curved bottom corners this way, as on Settings.
        const float S08WellTop = 203f, S08WellH = 378f, S08TileIn = 42f, S08LabelIn = 294.9f, S08PillGap = 92f, S08Band = 185f,
            S08BandLine1 = 53.5f, S08BandLine2 = 115.5f, S08BandMid = 85f;

        /// <summary>Window height for a well of <paramref name="wellH"/> (visible), a pill row or not, a bottom band or not.</summary>
        static float S08H(float wellH, bool pills = true, bool band = true) =>
            S08WellTop + wellH + (pills ? S08PillGap + S08PillH : 0f) + (band ? S08Band : S08PillGap + S08FaceBottom);

        /// <summary>A distance down from the window top, as the panel's local y.</summary>
        static float Down(RectTransform panel, float d) => panel.sizeDelta.y / 2f - d;

        /// <summary>The Settings well (visible 756 x <paramref name="wellH"/>) at its Settings place; returns its top's local y.</summary>
        static float GridWell(RectTransform panel, Transform parent, float wellH, string name = "Well")
        {
            S08Well(name, parent, new Vector2(S08WellW, wellH), new Vector2(.5f, Down(panel, S08WellTop + wellH / 2f)));
            return Down(panel, S08WellTop);
        }

        /// <summary>The pills' visible-centre local y under a well of <paramref name="wellH"/>.</summary>
        static float GridPillY(RectTransform panel, float wellH) => Down(panel, S08WellTop + wellH + S08PillGap + S08PillH / 2f);

        /// <summary>A small band line (Restore / Version style) <paramref name="under"/> px under the block above the band.</summary>
        static TextMeshProUGUI BandLine(string name, Transform parent, RectTransform panel, string text, float blockBottom, float under)
        {
            var t = S08Copy(name, parent, text, TypeSmall, new Vector2(700f, 52f), new Vector2(0f, Down(panel, blockBottom + under)));
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        /// <summary>
        /// A Settings pill ("green" = Restart, "orange" = Continue, "red" = the orange pill turned red,
        /// make_s08_red.py) whose VISIBLE centre is <paramref name="vis"/>; the label sits 6 px above that centre (the
        /// darker lip is at the bottom), Fredoka with the pill's own outline, exactly as on Settings. Children placed
        /// with <see cref="PillLocal"/> use visible-centre coordinates too.
        /// </summary>
        static UnityEngine.UI.Button S08Pill(string name, Transform parent, string kind, string label, Vector2 vis, out TextMeshProUGUI text)
        {
            bool green = kind == "green";
            var img = Img(name, parent, V(green ? "btn_green.png" : kind == "red" ? "btn_red_s08.png" : "btn_orange.png"),
                green ? new Vector2(397f, 219f) : new Vector2(395f, 206f), vis + PillOff(kind), null, true);
            var mat = green ? _matS08Green : kind == "red" ? _matS08Red : _matS08Brown;
            text = Text("Label", img.transform, label, S08PillText, Color.white, new Vector2(S08PillW - 60f, 90f), PillLocal(kind, 0f, 6f), mat);
            text.alignment = TextAlignmentOptions.CenterGeoAligned;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true; text.fontSizeMin = 34f; text.fontSizeMax = S08PillText;
            return Button(img);
        }

        static Vector2 PillOff(string kind) => kind == "green" ? new Vector2(.5f, -1f) : new Vector2(-1f, -7f);   // sprite centre - visible centre

        /// <summary>A point given from the pill's visible centre, in the pill image's local units.</summary>
        static Vector2 PillLocal(string kind, float x, float y) => new Vector2(x, y) - PillOff(kind);

        /// <summary>The Settings cream well (9-sliced) with its VISIBLE box <paramref name="vis"/> centred at <paramref name="c"/>.</summary>
        static Image S08Well(string name, Transform parent, Vector2 vis, Vector2 c)
        {
            var w = Img(name, parent, V("well.png"), vis + new Vector2(10f, 18f), c + new Vector2(.5f, -3.5f));
            w.type = Image.Type.Sliced; w.pixelsPerUnitMultiplier = 1f;
            return w;
        }

        /// <summary>Popup copy: Fredoka, the Settings label ink, centred on its glyphs.</summary>
        static TextMeshProUGUI S08Copy(string name, Transform parent, string text, float size, Vector2 box, Vector2 pos)
        {
            var t = Text(name, parent, text, size, S08Ink, box, pos, _matPlain);
            t.alignment = TextAlignmentOptions.CenterGeoAligned;
            t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * .75f;
            return t;
        }

        /// <summary>
        /// S03 balance (user 2026-12-13: "the spacing from left, right, top and bottom should be equal"): moves a popup's
        /// content (every child but the plaque, title, close button and chef hat) up by <paramref name="dy"/> so the gap
        /// under the plaque equals the gap above the bottom rim. Visible area on the S03 panel: plaque bottom h/2-50 to
        /// rim -h/2+48. Each dy was measured in Play mode on the visible edges of the art (sprite padding excluded).
        /// </summary>
        static void ShiftContent(RectTransform panel, float dy)
        {
            foreach (RectTransform ch in panel)
            {
                if (ch.name == "Header" || ch.name == "Title" || ch.name == "Close" || ch.name == "ChefHat") continue;
                ch.anchoredPosition += new Vector2(0, dy + PlaqueRaise / 2f);
            }
        }

        static UnityEngine.UI.Button WideButton(string name, Transform parent, string sprite, string label, Vector2 size, Vector2 pos, out TextMeshProUGUI text)
        {
            var img = Sliced(name, parent, PB(sprite), size, pos, null, true);
            var mat = sprite.StartsWith("btn_green") ? _matGreenOutline : sprite.StartsWith("btn_red") ? _matRedOutline
                    : sprite.StartsWith("btn_blue") ? _matBlueOutline : _matBrownOutline;
            // label rule (user 2026-12-05, measured on the popup reference): the font is ~38% of the button height, centred
            // on the FACE (the bottom ~12% is the darker lip, so the label sits a little high), with at least ~0.45x the
            // height of free space at each end; long labels shrink, never touch the rim
            text = Text("Label", img.transform, label, size.y * ButtonFont, Color.white, new Vector2((size.x - 18f) * .8f, size.y * .6f), new Vector2(0, 8f * Mathf.Min(1f, size.y / 124f)), mat);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true; text.fontSizeMin = size.y * .30f; text.fontSizeMax = size.y * ButtonFont;
            return Button(img);
        }

        // Win screen, modelled on the client's FishUp! "Well Done!" (user 2026-11-21; their extras left out: no "Add Slot"
        // bar, no locked-level row, no ad banner; our old wooden panel and stars removed too). Full screen over the dimmed
        // level: our logo pops and bursts, "Well Done!" drops in, a glowing bubble of coins, a multiplier bar (x2 x3 x5 x3
        // x2) with the sausage mascot sliding along it, "Claim" and "Claim xN" (ad). Coins fly into the coin pill.

        // v2 win screen (2026-12-04, user: "win screen should be like Skewer Jam"): the finished level dimmed underneath,
        // a big yellow-orange "Level Completed!", an "Up next" booster track (the next booster to unlock and the wins
        // still needed), a coin pile with the reward, the X2 X3 X5 X3 X2 bar with a pink pointer, then a green
        // "Completed" (plain reward) and an orange "Claim" with a video tag (reward x pointer, rewarded ad). The banner
        // ad stays visible under it. Positions = the approved mockup (Docs/Mockups/V2-WinScreen.png), centre-relative.
        public static readonly float[] WinSegs = { .18f, .2f, .24f, .2f, .18f };   // mult_bar.png segment widths

        static void BuildWinPopup(GameUi ui, Transform parent)
        {
            var root = Stretch("WinPopup", parent);
            ui.winPopup = root.gameObject.AddComponent<CanvasGroup>();
            ui.winDim = Img("Dim", root, null, Vector2.zero, Vector2.zero, null, true);
            var drt = ui.winDim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            ui.winDim.color = new Color(.05f, .025f, .015f, .9f);   // linear colour space: ~.9 reads like the mockup's 80%

            var safe = Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            var content = Rect("Content", safe, new Vector2(1080, 1920), Vector2.zero);
            ui.winPanel = content;

            var word = Text("WellDone", content, "Level\nCompleted!", 140, Color.white, new Vector2(1060, 330), new Vector2(0, 630), _matBrownOutline);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            word.lineSpacing = -14f;
            word.enableVertexGradient = true;
            word.colorGradient = new VertexGradient(new Color32(255, 240, 110, 255), new Color32(255, 240, 110, 255), new Color32(255, 150, 30, 255), new Color32(255, 150, 30, 255));
            ui.winWord = word.rectTransform;

            // "Up next": the booster track (hidden once every booster is unlocked)
            var trk = Rect("UpNext", content, new Vector2(1080, 200), new Vector2(0, 340));
            ui.winTrack = trk;
            var un = Text("Title", trk, "Up next", 46, Color.white, new Vector2(400, 60), new Vector2(0, 62), _matBrownOutline);
            un.textWrappingMode = TextWrappingModes.NoWrap;
            var tr = Sliced("Track", trk, V("track_empty.png"), new Vector2(1080, 76), new Vector2(0, -30));
            tr.pixelsPerUnitMultiplier = 1f;
            var tf = Img("Fill", tr.transform, V("track_fill.png"), new Vector2(10, 52), Vector2.zero);
            var tfr = tf.rectTransform; tfr.anchorMin = tfr.anchorMax = new Vector2(0, .5f); tfr.pivot = new Vector2(0, .5f);
            tfr.anchoredPosition = new Vector2(0, 0);
            ui.winTrackFill = tfr; ui.winTrackFillMax = 1080f;
            ui.winTrackText = Text("Count", trk, "1/2", 42, Color.white, new Vector2(200, 60), new Vector2(0, -30), _matGreenOutline);
            ui.winTrackText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.winTrackIcons = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -340f : 340f;
                ImgW($"Frame{i}", trk, V("frame_square.png"), 150, new Vector2(x, -30));
                ui.winTrackIcons[i] = Img($"Icon{i}", trk, _art.boosterIcons[i == 0 ? 3 : 1], new Vector2(96, 96), new Vector2(x, -34));
                ui.winTrackIcons[i].preserveAspect = true;
            }
            ui.winTrackCheck = ImgW("Check", trk, S("UI/Icons/icon_check.png"), 76, new Vector2(-300, -70));

            // reward: warm glow + turning rays behind a pile of coins, the amount under it
            var bubble = Rect("Bubble", content, new Vector2(520, 360), new Vector2(0, 0));
            ui.winBubble = bubble;
            ui.winRays = Img("Rays", bubble, S("Generated/rays_hd.png"), new Vector2(820, 820), Vector2.zero);
            ui.winRays.color = new Color(1f, .86f, .42f, .35f);
            ui.winGlow = Img("Glow", bubble, S("Generated/glow_hd.png"), new Vector2(640, 460), Vector2.zero);
            ui.winGlow.color = new Color(1f, .8f, .32f, .75f);
            var coin = V("icon_coin.png");
            var pile = new (float x, float y, float w)[] { (-110, -70, 140), (110, -70, 140), (-60, -10, 140), (60, -14, 140), (0, -80, 150), (-20, 40, 140), (30, -40, 170) };
            foreach (var p in pile)
            {
                var c = Img("Coin", bubble, coin, new Vector2(p.w, p.w * .86f), new Vector2(p.x, p.y));
            }
            var spark = S("VFX/fx_sparkle.png");
            var spots = new Vector2[] { new(-230, 150), new(215, 170), new(-250, -110), new(240, -135), new(-70, 200), new(110, -190) };
            ui.winSparkles = new Image[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                ui.winSparkles[i] = ImgW($"Sparkle{i}", bubble, spark, i % 2 == 0 ? 70 : 50, spots[i]);
                ui.winSparkles[i].color = new Color(1, 1, 1, 0);
            }
            ui.winPileText = Text("Amount", content, "50", 70, Color.white, new Vector2(400, 90), new Vector2(0, -150), _matBlueOutline);
            ui.winPileText.textWrappingMode = TextWrappingModes.NoWrap;

            // bonus row (2026-12-16) between the title and the coins: [flame "5 Win Streak" +50%] [coin "Combo +12"],
            // each chip shown only when it pays something; GameController.Streak lays them out side by side
            var row = Rect("BonusRow", content, new Vector2(1000, 84), new Vector2(0, 222));
            ui.winBonusRow = row;
            var chip = Sliced("StreakChip", row, V("pill_hud.png"), new Vector2(420, 76), Vector2.zero);
            ui.winStreakChip = chip.rectTransform;
            ui.winStreakFlame = Img("Flame", chip.transform, Load<Sprite>(Art + V2 + "Streak/flame.png"), new Vector2(92, 92), new Vector2(-160, 10));
            ui.winStreakText = Text("Text", chip.transform, "5 Win Streak +50%", 40, Color.white, new Vector2(320, 70), new Vector2(40, 2), _matHudOutline);
            ui.winStreakText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.winStreakText.richText = true;
            var best = Sliced("NewBest", chip.transform, S("Generated/rounded.png"), new Vector2(170, 44), new Vector2(150, 50));
            best.pixelsPerUnitMultiplier = 2.4f;
            best.color = new Color32(215, 38, 61, 255);
            best.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            var bt = Text("Text", best.transform, "NEW BEST!", 28, Color.white, new Vector2(170, 44), new Vector2(0, 1), _matPlain);
            bt.fontStyle = FontStyles.Bold; bt.textWrappingMode = TextWrappingModes.NoWrap;
            ui.winStreakBest = best.rectTransform;
            var cchip = Sliced("ComboChip", row, V("pill_hud.png"), new Vector2(330, 76), Vector2.zero);
            ui.winComboChip = cchip.rectTransform;
            ImgW("Coin", cchip.transform, coin, 80, new Vector2(-120, 2));
            ui.winComboText = Text("Text", cchip.transform, "Combo +12", 40, Color.white, new Vector2(240, 70), new Vector2(30, 2), _matHudOutline);
            ui.winComboText.textWrappingMode = TextWrappingModes.NoWrap;
            row.gameObject.SetActive(false);

            // multiplier bar (labels on the uneven segments of mult_bar.png) and the pink gem pointer above it
            var bar = Rect("MultBar", content, new Vector2(820, 116), new Vector2(0, -285));
            ui.winMultBar = bar;
            ImgW("Frame", bar, V("mult_bar.png"), 820, Vector2.zero);
            float inner = 820f - 32f, acc = 0f;
            for (int i = 0; i < GameController.WinMults.Length; i++)
            {
                float cx = -inner / 2 + inner * (acc + WinSegs[i] / 2); acc += WinSegs[i];
                var lab = Text($"x{i}", bar, $"X{GameController.WinMults[i]}", 54, Color.white, new Vector2(150, 104), new Vector2(cx, 2), _matNavyOutline);
                lab.textWrappingMode = TextWrappingModes.NoWrap;
            }
            var ptr = ImgW("Pointer", bar, V("pointer.png"), 74, new Vector2(0, 73));
            ptr.rectTransform.pivot = new Vector2(.5f, .5f);
            ui.winPointer = ptr.rectTransform;

            var bsz = new Vector2(420, 160);
            ui.winNext = ClaimButton(content, "Claim", "btn_green", bsz, new Vector2(-240, -480), false, out var nextTitle, out var claimAmt);
            nextTitle.text = "Completed";
            ui.winDouble = ClaimButton(content, "ClaimX", "btn_orange", bsz, new Vector2(240, -480), true, out var dblTitle, out var dblAmt);
            ui.winCoins = claimAmt; ui.winDoubleLabel = dblTitle; ui.winDoubleAmount = dblAmt;

            // coin pill (same place as the HUD one, above the dim) that the coins fly into and that counts up
            var pill = Sliced("CoinPill", safe, V("pill_hud.png"), new Vector2(240, 64), new Vector2(-150, -92), new Vector2(1, 1));
            ui.winCoinPill = pill.rectTransform;
            ui.winCoinPillText = Text("Text", pill.transform, "250", 40, Color.white, new Vector2(170, 64), new Vector2(18, 2), _matPlain);
            ui.winCoinPillText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.winCoinPillIcon = ImgW("Coin", pill.transform, coin, 76, new Vector2(-112, 2)).rectTransform;

            ui.winFlyCoins = new RectTransform[14];
            for (int i = 0; i < ui.winFlyCoins.Length; i++)
            {
                var fc = ImgW($"FlyCoin{i}", root, coin, 72, Vector2.zero);
                ui.winFlyCoins[i] = fc.rectTransform;
                fc.gameObject.SetActive(false);
            }
            root.gameObject.SetActive(false);
        }

        // "Booster Unlocked" (v2, Skewer Jam): the booster's name in big yellow letters, its icon on a glow in a peach
        // well with a few foods around it, one line on what it does, and Claim (gives the free uses).
        static void BuildUnlockPopup(GameUi ui, Transform parent)
        {
            // S08 frame: a 756 x 420 well (the booster's name 68 under its top, icon + glow in the middle, the line under
            // them), then Claim (the Settings green pill), the Settings gap between every block
            // Settings grid: the well (name at the top, icon + foods where the tiles are, the line on the label row),
            // Claim on the pill row, one band line
            var (cg, panel) = Popup("UnlockPopup", parent, S08W, "Unlocked!", out _, S08H(S08WellH));
            ui.unlockPopup = cg; ui.unlockPanel = panel;
            float wt = GridWell(panel, panel, S08WellH), wc = wt - 168f;
            ui.unlockName = Text("Name", panel, "Shuffle", 70, Color.white, new Vector2(700, 90), new Vector2(0, wt - 70f), _matBrownOutline);
            ui.unlockName.textWrappingMode = TextWrappingModes.NoWrap;
            ui.unlockName.enableVertexGradient = true;
            ui.unlockName.colorGradient = new VertexGradient(new Color32(255, 242, 120, 255), new Color32(255, 242, 120, 255), new Color32(252, 196, 40, 255), new Color32(252, 196, 40, 255));
            var g = Img("Glow", panel, S("Generated/glow_hd.png"), new Vector2(330, 330), new Vector2(0, wc));
            g.color = new Color(1f, .93f, .62f, .9f);
            ui.unlockIcon = Img("Icon", panel, _art.boosterIcons[2], new Vector2(172, 172), new Vector2(0, wc));
            ui.unlockIcon.preserveAspect = true;
            var foods = new (float x, float y, string f)[] { (-235, 26, "tomato"), (235, 30, "halloumi"), (-175, -40, "chicken"), (175, -44, "bacon") };
            foreach (var f in foods) Img("Food", panel, _art.foods[FoodCatalog.Id(f.f)].grilled, new Vector2(84, 84), new Vector2(f.x, wc + f.y));
            ui.unlockDesc = S08Copy("Desc", panel, "Mix up all the food", S08Label, new Vector2(700, 64), new Vector2(0, wt - S08LabelIn));
            ui.unlockDesc.textWrappingMode = TextWrappingModes.NoWrap;
            ui.unlockClaim = S08Pill("Claim", panel, "green", "Claim", new Vector2(S08PillC, GridPillY(panel, S08WellH)), out _);
            float pb = S08WellTop + S08WellH + S08PillGap + S08PillH;
            BandLine("Hint", panel, panel, "Find it in the bottom bar", pb, S08BandMid);
        }

        // Banner ad strip (v2): the adaptive banner's place at the bottom of every screen, over popups and the win screen
        // (Skewer Jam). A placeholder creative until the ad SDK draws the real banner there; the red x = Remove Ads.
        static void BuildBanner(GameUi ui, Transform croot)
        {
            var root = Stretch("Banner", croot);
            ui.banner = root;
            // the home-bar zone under the safe area gets the strip colour too
            var under = Img("Under", root, null, new Vector2(0, BannerH + 120), Vector2.zero, new Vector2(.5f, 0f));
            var urt = under.rectTransform; urt.anchorMin = new Vector2(0, 0); urt.anchorMax = new Vector2(1, 0); urt.pivot = new Vector2(.5f, 0f);
            urt.sizeDelta = new Vector2(0, 120); urt.anchoredPosition = Vector2.zero;
            under.color = new Color32(92, 44, 22, 255);
            var safe = Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            var strip = Img("Strip", safe, V("banner_strip.png"), new Vector2(0, BannerH), Vector2.zero, null, true);   // blocks taps under the ad
            var srt = strip.rectTransform; srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(.5f, 0f);
            srt.sizeDelta = new Vector2(0, BannerH); srt.anchoredPosition = Vector2.zero;
            var ad = Sliced("Placeholder", strip.transform, S("Generated/rounded.png"), new Vector2(900, 140), new Vector2(0, 0));
            ad.color = new Color32(236, 240, 246, 255);
            ad.rectTransform.anchorMin = ad.rectTransform.anchorMax = new Vector2(.5f, .5f);
            ad.rectTransform.anchoredPosition = new Vector2(0, -6);
            ui.bannerPlaceholder = ad.gameObject;
            var at = Text("Text", ad.transform, "Ad", 40, new Color32(150, 160, 176, 255), new Vector2(600, 80), Vector2.zero, _matPlain);
            at.textWrappingMode = TextWrappingModes.NoWrap;
            var x = Img("RemoveAds", strip.transform, S("Generated/rounded.png"), new Vector2(46, 46), Vector2.zero, null, true);
            x.color = new Color32(220, 40, 40, 255);
            x.rectTransform.anchorMin = x.rectTransform.anchorMax = new Vector2(1, 1);
            x.rectTransform.anchoredPosition = new Vector2(-60, 4);
            var xt = Text("X", x.transform, "x", 36, Color.white, new Vector2(46, 46), new Vector2(0, 4), _matPlain);
            ui.bannerRemove = Button(x);
        }

        /// <summary>
        /// A claim button: [AD] title on top, coin + amount below. Each row is a HorizontalLayoutGroup that MEASURES its
        /// children (text preferred width, fixed icon width), so the coin never touches the number and every row stays
        /// centred whatever the amount. The two rows are centred on the button face (the sprite's 3D lip is at the bottom).
        /// </summary>
        static UnityEngine.UI.Button ClaimButton(Transform parent, string name, string sprite, Vector2 size, Vector2 pos, bool ad,
            out TextMeshProUGUI title, out TextMeshProUGUI amount)
        {
            var img = Sliced(name, parent, S("UI/Buttons/" + sprite + ".png"), size, pos, null, true);
            // measured on a capture: the coloured face is the top 120 px of the 160 px button (a darker 3D lip below), so its
            // centre is 10 px above the sprite centre. Content = title (cap ~26) + 8 gap + coin row (52) = ~86, giving
            // ~17 px above and below (user: top and bottom spacing must be equal).
            const float faceY = -3f;   // centred on the WHOLE pill as the eye sees it (incl. the 3D lip), checked visually
            RectTransform Row(string n, float y, float h, float spacing)
            {
                var r = Rect(n, img.transform, new Vector2(size.x - 40, h), new Vector2(0, y));
                var lg = r.gameObject.AddComponent<HorizontalLayoutGroup>();
                lg.childAlignment = TextAnchor.MiddleCenter; lg.spacing = spacing;
                lg.childControlWidth = true; lg.childControlHeight = false;
                lg.childForceExpandWidth = lg.childForceExpandHeight = false;
                return r;
            }
            void Fixed(Component c, float w) { var le = c.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.minWidth = w; }
            var top = Row("TitleRow", faceY + 30, 46, 10);
            if (ad) ImgW("VideoTag", img.transform, V("video_tag.png"), 92, new Vector2(-size.x / 2 + 30, size.y / 2 - 6));   // v2: Skewer Jam's video tag
            title = Text("Label", top, ad ? "Claim x2" : "Claim", 36, Color.white, new Vector2(10, 50), Vector2.zero, _matBrownOutline);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var bottom = Row("AmountRow", faceY - 17, 60, 12);
            var coin = ImgW("Coin", bottom, S("UI/Icons/icon_coin.png"), 60, Vector2.zero);
            Fixed(coin, 60);
            amount = Text("Amount", bottom, "40", 58, Color.white, new Vector2(10, 60), Vector2.zero, _matBrownOutline);
            amount.textWrappingMode = TextWrappingModes.NoWrap;
            return Button(img);
        }

        // Settings panel v2 (user 2026-11-22: "I need sliders for music and sfx which we can manage in game directly ...
        // match our design, increase the size of the setting page if needed"). Bigger panel (900 wide). Rows on the cream:
        // Music slider, Sound slider, Vibration on/off, Restore Purchases, Restart + Continue. Sliders: dark rounded track,
        // warm fill, cream knob with a brown ring, the value in % on the right.
        // Grid measured on popup_panel at 900 wide: cream area x -347..344, y +302..-351. Content column = cream minus a 40 px
        // margin each side (x -307..304, 610 wide, centre -1). Vertical: 42 px top margin, three 88 px setting rows 100 apart,
        // 40 px gap, Restore (108), 24 px gap, Restart + Continue (108), ~43 px bottom margin.
        const float SetCX = -1f, SetW = 610f, SetL = -307f, SetR = 304f, SetRowH = 88f;

        // Settings v2.1 (user 2026-12-04: "make the popup items look exactly like these ... no need for sliders"):
        // Skewer Jam layout. A peach well with three square toggle tiles (sound / music / vibration: green = on, grey +
        // red slash = off), then Restore Purchases (blue, full width), then Restart (red) + Continue (green), version line.
        static void BuildPausePopup(GameUi ui, Transform parent)
        {
            // Teal mockup grid (user 2026-12-13: "the shape and size everything should be exact like this"), measured on
            // ArtSource/V2/settings_final/S_teal_raw.png and scaled x1.111 (810 -> 900): window 900 x 970, well 736 x 369
            // with its centre 341 under the window top, three 192 tiles 232 apart, labels 445 under the top, Restart (green)
            // + Continue (orange) pills 359 x 173 with their centres 704 under the top. The mockup's empty band under the
            // buttons holds Restore Purchases + the version (iOS needs Restore), spaced evenly there.
            // S08 mockup, pixel for pixel (user 2026-12-13: "pixel by pixel exact same"): every image is a sprite cut from
            // the mockup's own render by Tools/ArtPipeline/cut_ui_s08.py at screen scale, drawn 1:1 at the rect the mockup
            // had on a 1080 x 1920 screen (UI_S08/layout.json, numbers copied below: left, top, width, height in screen
            // px). Texts are TMP Fredoka Bold (the mockup's lettering) at the measured centres and sizes.
            var (cg, panel) = Popup("PausePopup", parent, 938f, "Settings", out var pauseTitle, 1044f);
            Place(panel, 67, 460, 938, 1044, null);
            panel.GetComponent<Image>().type = Image.Type.Simple;
            ui.pausePopup = cg; ui.pausePanel = panel;
            var header = (RectTransform)panel.Find("Header");
            Place(header, 246, 422, 598, 211, panel);
            header.GetComponent<Image>().type = Image.Type.Simple;
            S08Text(pauseTitle, panel, 536.9f, 519.5f, 106f, new Vector2(560, 150), _matS08Title, Color.white);
            // iKame cheat spec: the debug menu opens after 8 taps on "Setting" (+ password); the title takes the taps
            pauseTitle.raycastTarget = true;
            ui.pauseTitleTap = pauseTitle.gameObject.AddComponent<UnityEngine.UI.Button>();
            ui.pauseTitleTap.transition = Selectable.Transition.None;
            var tnav = ui.pauseTitleTap.navigation; tnav.mode = Navigation.Mode.None; ui.pauseTitleTap.navigation = tnav;
            ui.pauseClose = CloseBtn(panel);
            var close = (RectTransform)ui.pauseClose.transform;
            Place(close, 861, 476, 150, 148, panel);
            close.GetComponent<Image>().preserveAspect = false;

            var well = Img("Toggles", panel, V("well.png"), Vector2.zero, Vector2.zero);
            Place(well.rectTransform, 154, 657, 766, 396, panel);
            ui.toggleOnSprite = null; ui.toggleOffSprite = null;   // each tile keeps its own sprite; "Off" covers it
            UnityEngine.UI.Button Tile(string n, string file, int x, int y, int w, int h, float tx, out Image img, out GameObject off)
            {
                img = Img(n, well.transform, V(file + ".png"), Vector2.zero, Vector2.zero, null, true);
                Place(img.rectTransform, x, y, w, h, well.rectTransform, panel);
                var offImg = Img("Off", img.transform, V(file + "_off.png"), new Vector2(w, h), Vector2.zero);
                Img("Slash", offImg.transform, V("toggle_slash.png"), new Vector2(184, 184), new Vector2(0, 4));
                off = offImg.gameObject; off.SetActive(false);
                var lab = Text("Label", well.transform, n, 48.5f, S08Ink, new Vector2(260, 70), Vector2.zero, _matPlain);
                S08Text(lab, well.rectTransform, tx, 957.9f, 50.2f, new Vector2(260, 70), _matPlain, S08Ink, panel);
                img.gameObject.AddComponent<PressScale>();
                return Button(img);
            }
            ui.pauseSound = Tile("Sound", "tile_sound", 194, 705, 205, 208, 295.1f, out ui.pauseSoundImage, out ui.pauseSoundOff);
            ui.pauseMusic = Tile("Music", "tile_music", 435, 704, 204, 209, 539.4f, out ui.pauseMusicImage, out ui.pauseMusicOff);
            ui.pauseHaptics = Tile("Vibration", "tile_vibrate", 676, 705, 203, 208, 772.3f, out ui.pauseHapticsImage, out ui.pauseHapticsOff);

            UnityEngine.UI.Button Pill(string n, string file, string label, int x, int y, int w, int h, float tx, Material mat)
            {
                var b = WideButton(n, panel, file, label, new Vector2(w, h), Vector2.zero, out var t);
                var rt = (RectTransform)b.transform;
                Place(rt, x, y, w, h, panel);
                rt.GetComponent<Image>().type = Image.Type.Simple;
                S08Text(t, rt, tx, 1220.2f, 63.5f, new Vector2(w - 60, 90), mat, Color.white, panel);
                return b;
            }
            ui.pauseRestart = Pill("Restart", "btn_green", "Restart", 139, 1118, 397, 219, 337.0f, _matS08Green);
            ui.pauseResume = Pill("Continue", "btn_orange", "Continue", 531, 1130, 395, 206, 734.2f, _matS08Brown);

            // the mockup's empty band under the pills (pill bottom 1324 .. face bottom 1484) holds Restore Purchases (iOS
            // needs it) and the version, the three gaps equal
            var restore = Text("Restore", panel, "Restore Purchases", TypeSmall, S08Ink, new Vector2(440, 52), Vector2.zero, _matPlain);
            S08Text(restore, panel, 540f, 1373f, TypeSmall, new Vector2(440, 52), _matPlain, S08Ink);
            restore.raycastTarget = true;
            ui.pauseRestore = restore.gameObject.AddComponent<UnityEngine.UI.Button>();
            ui.pauseRestore.transition = Selectable.Transition.None;
            var ver = Text("Version", panel, "Version " + PlayerSettings.bundleVersion, TypeSmall, S08Ink, new Vector2(440, 46), Vector2.zero, _matPlain);
            S08Text(ver, panel, 540f, 1435f, TypeSmall, new Vector2(440, 46), _matPlain, S08Ink);
            ver.textWrappingMode = TextWrappingModes.NoWrap;
        }

        static readonly Color32 S08Ink = new Color32(15, 31, 46, 255);   // the mockup's label ink

        /// <summary>Puts <paramref name="rt"/> on a screen rect (left, top, width, height in 1080 x 1920 px, y down). Its
        /// parent's own screen centre comes from <paramref name="parentRt"/> (null = the full-screen popup root).</summary>
        static void Place(RectTransform rt, float left, float top, float w, float h, RectTransform parentRt, RectTransform panelForParent = null)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = ScreenToLocal(left + w / 2f, top + h / 2f, parentRt, panelForParent);
        }

        /// <summary>Screen px (y down, 1080 x 1920) -> anchored position under <paramref name="parentRt"/> (the panel, or a
        /// child of the panel when <paramref name="panel"/> is given).</summary>
        static Vector2 ScreenToLocal(float sx, float sy, RectTransform parentRt, RectTransform panel = null)
        {
            var p = new Vector2(sx - 540f, 960f - sy);
            if (parentRt == null) return p;
            var origin = panel != null ? panel.anchoredPosition + parentRt.anchoredPosition : parentRt.anchoredPosition;
            return p - origin;
        }

        /// <summary>A popup text centred (on its glyphs) at a screen point, Fredoka at the mockup's measured size.</summary>
        static void S08Text(TextMeshProUGUI t, RectTransform parentRt, float sx, float sy, float size, Vector2 box, Material mat, Color color, RectTransform panel = null)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = box;
            rt.anchoredPosition = ScreenToLocal(sx, sy, parentRt, panel);
            t.fontSize = size; t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * .7f;
            t.alignment = TextAlignmentOptions.CenterGeoAligned;
            t.fontSharedMaterial = mat; t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>One volume row on the settings grid: icon (left edge) | slider | value (right-aligned to the right edge).</summary>
        static Slider VolumeRow(Transform panel, string name, string icon, float y, out TextMeshProUGUI value)
        {
            var row = Rect(name + "Row", panel, new Vector2(SetW, SetRowH), new Vector2(SetCX, y));
            ImgW("Icon", row, S($"UI/Icons/{icon}.png"), 64, new Vector2(SetL + 36 - SetCX, 0));
            // slider from x -220 to 180 (400 wide); value text right-aligned on the column's right edge
            const float sw = 400f, sx = -20f;
            var sl = Rect("Slider", row, new Vector2(sw, 66), new Vector2(sx - SetCX, 0));
            var slider = sl.gameObject.AddComponent<Slider>();
            var track = Sliced("Track", sl, S("Generated/rounded.png"), new Vector2(sw, 34), Vector2.zero, null, true);
            track.color = new Color32(92, 46, 18, 255);
            var inner = Sliced("Inner", sl, S("Generated/rounded.png"), new Vector2(sw - 8, 26), Vector2.zero);
            inner.color = new Color32(60, 28, 10, 255);
            var fillArea = Rect("FillArea", sl, new Vector2(sw - 8, 26), Vector2.zero);
            var fill = Sliced("Fill", fillArea, S("Generated/rounded.png"), new Vector2(0, 26), Vector2.zero);
            fill.color = new Color32(255, 176, 40, 255);
            var frt = fill.rectTransform; frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(0, 1); frt.sizeDelta = Vector2.zero; frt.anchoredPosition = Vector2.zero;
            var handleArea = Rect("HandleArea", sl, new Vector2(sw - 60, 66), Vector2.zero);
            var knob = Img("Handle", handleArea, S("Generated/disc.png"), new Vector2(60, 60), Vector2.zero, null, true);
            knob.color = new Color32(92, 46, 18, 255);
            var knobIn = Img("Inner", knob.transform, S("Generated/disc.png"), new Vector2(46, 46), Vector2.zero);
            knobIn.color = new Color32(255, 240, 205, 255);
            var hrt = knob.rectTransform; hrt.anchorMin = new Vector2(0, 0); hrt.anchorMax = new Vector2(0, 1); hrt.sizeDelta = new Vector2(60, 0);
            slider.fillRect = frt; slider.handleRect = hrt; slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0; slider.maxValue = 1; slider.value = .4f;
            slider.transition = Selectable.Transition.None;
            var nav = slider.navigation; nav.mode = Navigation.Mode.None; slider.navigation = nav;
            value = Text("Value", row, "40%", 40, Brown, new Vector2(100, SetRowH), new Vector2(SetR - 50 - SetCX, 2), _matPlain);
            value.alignment = TextAlignmentOptions.Right; value.textWrappingMode = TextWrappingModes.NoWrap;
            return slider;
        }

        // "Stuck" popup, built like the client's Mahjong / Screwdom "Continue?" (user 2026-11-22: the old 4-button list was
        // too basic). Two pages in one popup:
        //   Offer  : card with the rescue item (Extra tray, or Shuffle once the tray is used) "x1" + caption, then
        //            [coin price] and [AD Free]; small "Undo last move" link; red X -> Give up page.
        //   Give up: card "You'll restart this level", [Retry] [Keep Playing].
        // Grid on popup_panel at 860 wide: cream x -332..329, y +289..-335 (measured), 44 px margins.
        public const int StuckPrice = 150;

        static void BuildStuckPopup(GameUi ui, Transform parent)
        {
            // Settings grid on both pages. Offer: the well holds the rescue item (where the tiles are) and its caption
            // (label row); coin price | AD Free on the pill row; the band holds the reason and "Undo last move" where
            // Settings has Restore Purchases and the version. Give up: the well (heart + "You'll restart this level"),
            // Retry (red) | Resume (green), one band line.
            var (cg, panel) = Popup("StuckPopup", parent, S08W, "So Close!", out var title, S08H(S08WellH));
            ui.stuckPopup = cg; ui.stuckPanel = panel; ui.stuckTitle = title;
            float h = panel.sizeDelta.y;
            ui.stuckClose = CloseBtn(panel);
            float pillY = GridPillY(panel, S08WellH), pb = S08WellTop + S08WellH + S08PillGap + S08PillH;

            // ---- offer page (panel-sized, so its children use the panel's coordinates)
            var offer = Rect("Offer", panel, new Vector2(S08W, h), Vector2.zero);
            ui.stuckOffer = offer;
            float wt = GridWell(panel, offer, S08WellH, "Card"), ic = wt - S08TileIn - 104f;
            var tile = Sliced("Tile", offer, S("Generated/rounded.png"), new Vector2(208, 208), new Vector2(0, ic));
            tile.color = new Color32(214, 186, 140, 255);
            ui.stuckIcon = ImgW("Icon", offer, S("UI/Icons/icon_add_skewer.png"), 150, new Vector2(0, ic + 4f));
            var x1 = Text("x1", offer, "x1", 50, Color.white, new Vector2(100, 64), new Vector2(118f, ic - 76f), _matBrownOutline);
            x1.textWrappingMode = TextWrappingModes.NoWrap;
            ui.stuckCaption = S08Copy("Caption", offer, "Add 1 Tray and Continue", S08Label, new Vector2(S08WellW - 60f, 64f), new Vector2(0, wt - S08LabelIn));
            ui.stuckCaption.textWrappingMode = TextWrappingModes.NoWrap;
            // the streak at stake (2026-12-16): a flame badge with the count on the tile's top-left corner
            var stk = Rect("Streak", offer, new Vector2(120, 120), new Vector2(-118f, ic + 70f));
            ImgW("Flame", stk, Load<Sprite>(Art + V2 + "Streak/flame.png"), 112, Vector2.zero);
            ui.stuckStreakText = Text("Count", stk, "5", 46, Color.white, new Vector2(110, 64), new Vector2(0, -16), _matBrownOutline);
            ui.stuckStreakText.textWrappingMode = TextWrappingModes.NoWrap;
            stk.localRotation = Quaternion.Euler(0f, 0f, 10f);
            ui.stuckStreak = stk;
            stk.gameObject.SetActive(false);

            // [coin 150] on the green pill, [AD Free] on the orange one: icon + text measured as one centred group
            var buy = S08Pill("Buy", offer, "green", StuckPrice.ToString(), new Vector2(S08PillL, pillY), out var price);
            ImgW("Coin", buy.transform, S("UI/Icons/icon_coin.png"), 74, PillLocal("green", -60f, 6f));
            price.rectTransform.anchoredPosition = PillLocal("green", 42f, 6f);
            price.rectTransform.sizeDelta = new Vector2(150f, 90f);
            ui.stuckPrice = price;
            ui.stuckBuy = buy;
            var ad = S08Pill("Free", offer, "orange", "Free", new Vector2(S08PillR, pillY), out var free);
            free.rectTransform.anchoredPosition = PillLocal("orange", 48f, 6f);
            free.rectTransform.sizeDelta = new Vector2(160f, 90f);
            var tag = Sliced("AdTag", ad.transform, S("Generated/rounded.png"), new Vector2(84, 48), PillLocal("orange", -71f, 6f));
            tag.color = new Color32(214, 40, 40, 255);
            Text("Text", tag.transform, "AD", 30, Color.white, new Vector2(88, 52), new Vector2(0, 1), _matPlain);
            ui.stuckAd = ad;

            ui.stuckReason = BandLine("Reason", panel, panel, "These orders can't all be served now.", pb, S08BandLine1);
            var undo = BandLine("Undo", offer, panel, "Undo last move", pb, S08BandLine2);
            undo.rectTransform.sizeDelta = new Vector2(420f, 52f);
            undo.raycastTarget = true;
            ui.stuckUndo = undo.gameObject.AddComponent<UnityEngine.UI.Button>();
            ui.stuckUndo.transition = Selectable.Transition.None;

            // ---- give-up page (the reason line is hidden there)
            var quit = Rect("GiveUp", panel, new Vector2(S08W, h), Vector2.zero);
            ui.stuckGiveUp = quit;
            GridWell(panel, quit, S08WellH, "Card");
            ui.heartSprite = S("UI/Icons/icon_heart.png");
            ui.stuckQuitIcon = ImgW("Icon", quit, ui.heartSprite, 170, new Vector2(0, ic));
            ui.stuckQuitIcon.preserveAspect = true;
            var qt = S08Copy("Caption", quit, "You'll restart this level", S08Label, new Vector2(S08WellW - 60f, 64f), new Vector2(0, wt - S08LabelIn));
            qt.color = new Color32(200, 40, 30, 255);
            qt.textWrappingMode = TextWrappingModes.NoWrap;
            ui.stuckQuitCaption = qt;
            ui.stuckRetry = S08Pill("Retry", quit, "red", "Retry", new Vector2(S08PillL, pillY), out _);
            ui.stuckKeep = S08Pill("Keep", quit, "green", "Resume", new Vector2(S08PillR, pillY), out _);
            BandLine("Note", quit, panel, "Resume keeps your progress", pb, S08BandMid);
            quit.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ home screen (meta, 2026-11-23)
        // YOUR stall between levels (review: no reason to come back): the current theme's stall (background + counter,
        // cover-fit exactly like the game), two customers behind the counter, the sausage mascot on it, and the
        // decorations bought in "Decorate" placed in the art's own coordinates (px of the 1024x1536 source, y from the
        // top) so they stay on the stall on every aspect. Bottom: progress to the next stall + Play. Top: settings, coins,
        // Daily (left) and Decorate (right) with red dots when something is waiting.
        /// <summary>Decorations in the art's px (x, y of the bottom centre from the top, height), order = GameController.DecorNames.</summary>
        static readonly (string file, float x, float y, float h, bool hang)[] HomeDecor =
        {
            ("deco_lights", 512, 168, 108, true),    // string lights across the top of the stall (between Daily and Decorate)
            ("deco_plant", 205, 850, 250, false),    // left, on the sand
            ("deco_menu", 330, 970, 205, false),     // left front (kept clear of the stall card's top edge)
            ("deco_torch", 842, 800, 370, false),    // right, tall
            ("deco_smoker", 690, 975, 225, false),   // right front
            ("deco_sign", 512, 566, 124, true),      // the stall's badge on the middle of the counter front
        };

        static void BuildHome(GameUi ui, Transform croot)
        {
            var root = Stretch("Home", croot);
            ui.home = root.gameObject.AddComponent<CanvasGroup>();
            var back = Img("Back", root, null, Vector2.zero, Vector2.zero, null, true);   // blocks touches to the game
            var brt = back.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
            back.color = new Color32(38, 20, 10, 255);

            var theme = _art.themes[0];
            var stall = Rect("Stall", root, new Vector2(1024, 1536), Vector2.zero);
            var fit = stall.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1024f / 1536f;
            Image Full(string name, Sprite sp)
            {
                var im = Img(name, stall, sp, Vector2.zero, Vector2.zero);
                var rt = im.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                return im;
            }
            // the stall is drawn at 1.25x of the art (1280x1920 at 1080x1920): sizes below are in art px * 1.25
            const float k = 1.25f;
            Vector2 At(float x, float y) => new Vector2(x / 1024f, 1f - y / 1536f);
            ui.homeBg = Full("Background", theme.Back);
            ui.homeDecor = new Image[HomeDecor.Length];
            // hanging decorations go behind the customers? no: lights + sign hang above their heads, drawn first
            for (int i = 0; i < HomeDecor.Length; i++)
            {
                var d = HomeDecor[i];
                if (!d.hang || d.y > theme.counterTop || d.file == "deco_lights") continue;   // low items (the counter badge) go in front of the counter; the lights live in the safe area (below)
                ui.homeDecor[i] = DecorImg(stall, d, At(d.x, d.y), k);
            }
            ui.homeCustomers = new Image[2];
            float counterY = theme.counterTop;
            for (int i = 0; i < 2; i++)
            {
                var c = Img($"Customer{i}", stall, _art.customers[i * 3], new Vector2(270, 270), Vector2.zero, At(i == 0 ? 352 : 672, counterY));
                c.rectTransform.pivot = new Vector2(.5f, .1f);   // like the game: the bust's cut edge hidden ~20 px behind the counter top
                ui.homeCustomers[i] = c;
            }
            ui.homeFront = Full("Front", theme.front);
            var mascot = Img("Mascot", stall, _art.mascot, new Vector2(150, 247), new Vector2(0, -6), At(512, counterY));
            mascot.rectTransform.pivot = new Vector2(.5f, 0f);
            ui.homeMascot = mascot.rectTransform;
            for (int i = 0; i < HomeDecor.Length; i++)
            {
                var d = HomeDecor[i];
                if (d.hang && d.y <= theme.counterTop) continue;
                ui.homeDecor[i] = DecorImg(stall, d, At(d.x, d.y), k);
            }
            var spark = S("VFX/fx_sparkle.png");
            var spots = new (float x, float y)[] { (250, 610), (820, 560), (420, 930), (600, 880), (160, 420), (880, 420), (512, 690), (300, 300) };
            ui.homeSparkles = new Image[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                ui.homeSparkles[i] = ImgW($"Sparkle{i}", stall, spark, i % 2 == 0 ? 64 : 46, Vector2.zero, At(spots[i].x, spots[i].y));
                ui.homeSparkles[i].color = new Color(1, 1, 1, 0);
            }

            // ---- UI in the safe area
            var safe = Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeArea>();
            var top = new Vector2(.5f, 1f); var bottom = new Vector2(.5f, 0f);
            var hud = S("UI/Panels/bar_hud.png");
            // String lights: hung in screen space between the Daily and Decorate buttons, under the HUD. In the stall's art
            // space they were cropped wider than the screen on tall phones and ran across both buttons (user 2026-11-23).
            for (int i = 0; i < HomeDecor.Length; i++)
            {
                if (HomeDecor[i].file != "deco_lights") continue;
                var lights = Img("deco_lights", safe, S(MetaDir + "deco_lights.png"), Vector2.zero, Vector2.zero);
                var lrt = lights.rectTransform;
                lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(1f, 1f);
                lrt.pivot = new Vector2(.5f, 1f);
                lrt.offsetMin = new Vector2(212f, -300f); lrt.offsetMax = new Vector2(-212f, -158f);   // x: clear of the 150-wide side buttons + labels; y: under the coin pill
                lights.preserveAspect = true;
                lights.gameObject.SetActive(false);
                ui.homeDecor[i] = lights;
            }
            ui.homeSettings = Button(ImgW("Settings", safe, S("UI/Buttons/btn_settings.png"), 112, new Vector2(92, -106), new Vector2(0, 1), true));
            var coinPill = Sliced("CoinPill", safe, hud, new Vector2(250, 78), new Vector2(-180, -100), new Vector2(1, 1));
            ui.homeCoinText = Text("Text", coinPill.transform, "250", 44, Brown, new Vector2(170, 78), new Vector2(18, 2), _matPlain);
            ui.homeCoinText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.homeCoinIcon = ImgW("Coin", coinPill.transform, S("UI/Icons/icon_coin.png"), 86, new Vector2(-110, 2)).rectTransform;

            // side buttons under the HUD: Daily (left), Decorate (right), each a round tile with a label and a red dot
            ui.homeDaily = SideButton(safe, "Daily", MetaDir + "icon_daily.png", "Daily", new Vector2(112, -300), new Vector2(0, 1), out ui.homeDailyDot, out _);
            ui.homeDecorate = SideButton(safe, "Decorate", MetaDir + "icon_decorate.png", "Decorate", new Vector2(-112, -300), new Vector2(1, 1), out ui.homeDecorateDot, out ui.homeDecorCount);

            // stall progress card + Play. A rounded card (not the HUD pill: its round ends and thick rim left no room, so the
            // name and the "Next stall" line touched the rim, user 2026-11-23): name, bar and next line with equal gaps.
            const float cardW = 820f, cardH = 310f, cardPad = 22f + 26f;   // rim + inner padding
            var card = Sliced("WorldCard", safe, S("Generated/card_cream.png"), new Vector2(cardW, cardH), new Vector2(0, 530), bottom);
            card.pixelsPerUnitMultiplier = 1f;
            float inTop = cardH / 2 - cardPad, inBottom = -cardH / 2 + cardPad;
            const float nameH = 50f, nextH = 36f;
            ui.homeWorldName = Text("Name", card.transform, theme.displayName, 44, Brown, new Vector2(cardW - 2 * cardPad, nameH), new Vector2(0, inTop - nameH / 2), _matPlain);
            ui.homeWorldName.textWrappingMode = TextWrappingModes.NoWrap;
            float barW = 520f, bk = barW / 842f;
            float barY = ((inTop - nameH) + (inBottom + nextH)) / 2;   // centred between the name and the next line
            var track = Img("Bar", card.transform, S("Generated/bar_track_clean.png"), new Vector2(barW, 185 * bk), new Vector2(0, barY));
            var fill = Sliced("Fill", track.transform, S("Generated/" + BarFill), new Vector2(200, 106 * bk), Vector2.zero);
            var frt = fill.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0, .5f); frt.pivot = new Vector2(0, .5f);
            frt.anchoredPosition = new Vector2(43 * bk, (92.5f - 91.5f) * bk);
            ui.homeWorldFill = frt; ui.homeWorldFillMax = (842 - 86) * bk;
            ui.homeWorldNext = Text("Next", card.transform, "Next stall", 30, new Color32(96, 50, 18, 255), new Vector2(cardW - 2 * cardPad, nextH), new Vector2(0, inBottom + nextH / 2), _matPlain);
            ui.homeWorldNext.textWrappingMode = TextWrappingModes.NoWrap;

            var play = Sliced("Play", safe, S("UI/Buttons/btn_green.png"), new Vector2(600, 190), new Vector2(0, 250), bottom, true);
            ui.homePlayText = Text("Label", play.transform, "Level 1", 76, Color.white, new Vector2(540, 150), new Vector2(0, 8), _matBrownOutline);
            ui.homePlayText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.homePlay = Button(play);
            root.gameObject.SetActive(false);
        }

        static Image DecorImg(RectTransform stall, (string file, float x, float y, float h, bool hang) d, Vector2 anchor, float k)
        {
            var im = ImgH(d.file, stall, S(MetaDir + d.file + ".png"), d.h * k, Vector2.zero, anchor);
            im.rectTransform.pivot = d.hang ? new Vector2(.5f, .5f) : new Vector2(.5f, 0f);
            im.gameObject.SetActive(false);
            return im;
        }

        static UnityEngine.UI.Button SideButton(Transform parent, string name, string icon, string label, Vector2 pos, Vector2 anchor, out Image dot, out TMP_Text count)
        {
            var bg = Img(name, parent, S("Generated/disc.png"), new Vector2(150, 150), pos, anchor, true);
            bg.color = new Color32(255, 246, 225, 255);
            var ring = Img("Ring", bg.transform, S("Generated/disc.png"), new Vector2(136, 136), Vector2.zero);
            ring.color = new Color32(255, 214, 120, 255);
            ImgW("Icon", bg.transform, S(icon), 112, new Vector2(0, 4));
            var lab = Text("Label", bg.transform, label, 34, Color.white, new Vector2(220, 50), new Vector2(0, -92), _matBrownOutline);
            lab.textWrappingMode = TextWrappingModes.NoWrap;
            dot = Img("Dot", bg.transform, S("Generated/badge.png"), new Vector2(46, 46), new Vector2(52, 52));
            count = null;
            if (name == "Decorate")
            {
                var pill = Sliced("Count", bg.transform, S("Generated/rounded.png"), new Vector2(84, 40), new Vector2(0, -136));
                pill.color = new Color32(92, 46, 18, 220);
                count = Text("Text", pill.transform, "0/6", 28, Color.white, new Vector2(84, 40), new Vector2(0, 1), _matPlain);
                count.textWrappingMode = TextWrappingModes.NoWrap;
            }
            return Button(bg);
        }

        // Meta popups: the S08 frame and the Settings grid like every popup (well 203 under the top, pills, band).
        static (CanvasGroup, RectTransform) MetaPopup(string name, string title, float height, Transform parent) =>
            Popup(name, parent, S08W, title, out _, height);

        static UnityEngine.UI.Button PopupClose(RectTransform panel) => CloseBtn(panel);

        // Daily reward: 7 equal tiles (4 + 3, centred) in the Settings well, today glows and pulses, claimed days get a
        // check; Claim on the pill row; one band line.
        static void BuildDailyPopup(GameUi ui, Transform parent)
        {
            var tileSize = new Vector2(160, 206);
            const float gapX = 14f, gapY = 16f;
            float wellH = S08TileIn * 2f + tileSize.y * 2f + gapY;
            var (cg, panel) = MetaPopup("DailyPopup", "Daily Gift", S08H(wellH), parent);
            ui.dailyPopup = cg; ui.dailyPanel = panel;
            ui.dailyClose = PopupClose(panel);
            float wt = GridWell(panel, panel, wellH);
            string[] icons = { "reward_coins_small", "reward_coins_small", "reward_gift", "reward_coins_big", "reward_gift", "reward_coins_big", "reward_chest" };
            int n = icons.Length;
            ui.dailyTiles = new Image[n]; ui.dailyIcons = new Image[n]; ui.dailyChecks = new Image[n];
            ui.dailyAmounts = new TMP_Text[n]; ui.dailyDays = new TMP_Text[n];
            var check = S("UI/Icons/icon_check.png");
            float stepX = tileSize.x + gapX;
            float row1Y = wt - S08TileIn - tileSize.y / 2, row2Y = row1Y - tileSize.y - gapY;
            for (int i = 0; i < n; i++)
            {
                bool row1 = i < 4;
                float x = row1 ? (i - 1.5f) * stepX : (i - 5) * stepX;
                var tile = Sliced($"Day{i + 1}", panel, S("Generated/rounded.png"), tileSize, new Vector2(x, row1 ? row1Y : row2Y));
                tile.color = new Color32(238, 220, 186, 255);
                ui.dailyTiles[i] = tile;
                float ty = tileSize.y / 2;
                ui.dailyDays[i] = Text("Day", tile.transform, $"Day {i + 1}", 30, S08Ink, new Vector2(tileSize.x - 16, 38), new Vector2(0, ty - 16 - 19), _matPlain);
                ui.dailyDays[i].textWrappingMode = TextWrappingModes.NoWrap;
                ui.dailyIcons[i] = Img("Icon", tile.transform, S(MetaDir + icons[i] + ".png"), new Vector2(112, 92), new Vector2(0, 2));
                ui.dailyIcons[i].preserveAspect = true;
                var amt = Text("Amount", tile.transform, GameController.DailyTileLabel(i), 32, S08Ink, new Vector2(tileSize.x - 16, 42), new Vector2(0, -ty + 16 + 21), _matPlain);
                amt.textWrappingMode = TextWrappingModes.NoWrap;
                amt.enableAutoSizing = true; amt.fontSizeMin = 22; amt.fontSizeMax = 32;
                ui.dailyAmounts[i] = amt;
                ui.dailyChecks[i] = ImgW("Check", tile.transform, check, 64, new Vector2(tileSize.x / 2 - 20, -ty + 24));
                ui.dailyChecks[i].gameObject.SetActive(false);
            }
            ui.dailyClaim = S08Pill("Claim", panel, "green", "Claim!", new Vector2(S08PillC, GridPillY(panel, wellH)), out var ct);
            ct.fontSizeMin = 26f;   // "Come back tomorrow!" fits the pill
            ui.dailyClaimText = ct;
            BandLine("Note", panel, panel, "A new gift every day", S08WellTop + wellH + S08PillGap + S08PillH, S08BandMid);
        }

        // Decorate ("My Stall"): the Settings well holds one equal row per decoration (picture on a round plate | name |
        // [coin price] on a small Settings green pill, or a check); the band holds "Stall built: x / 6".
        static void BuildDecorPopup(GameUi ui, Transform parent)
        {
            int n = HomeDecor.Length;
            const float rowH = 104f, gap = 10f, pad = 28f;
            float wellH = pad * 2f + n * rowH + (n - 1) * gap;
            var (cg, panel) = MetaPopup("DecorPopup", "My Stall", S08H(wellH, false), parent);
            ui.decorPopup = cg; ui.decorPanel = panel;
            ui.decorClose = PopupClose(panel);
            float wt = GridWell(panel, panel, wellH);
            float rowW = S08WellW - pad * 2f, inset = 14f;
            ui.decorProgress = BandLine("Progress", panel, panel, "Stall built: 0 / 6", S08WellTop + wellH, S08BandMid);
            ui.decorBuy = new UnityEngine.UI.Button[n]; ui.decorPrice = new TMP_Text[n]; ui.decorBuilt = new Image[n];
            for (int i = 0; i < n; i++)
            {
                float y = wt - pad - rowH / 2 - i * (rowH + gap);
                var row = Sliced($"Row{i}", panel, S("Generated/rounded.png"), new Vector2(rowW, rowH), new Vector2(.5f, y));
                row.color = new Color32(238, 220, 186, 255);
                float plateX = -rowW / 2 + inset + 40;
                var plate = Img("Plate", row.transform, S("Generated/disc.png"), new Vector2(80, 80), new Vector2(plateX, 0));
                plate.color = new Color32(255, 250, 238, 255);
                var pic = Img("Pic", row.transform, S(MetaDir + HomeDecor[i].file + ".png"), new Vector2(66, 66), new Vector2(plateX, 0));
                pic.preserveAspect = true;
                // the Settings green pill at 0.47 (visible ~175 x 87)
                const float k = .47f, buyVisW = S08PillW * k;
                float buyX = rowW / 2 - inset - buyVisW / 2;
                float nameL = plateX + 40 + 22, nameR = buyX - buyVisW / 2 - 16;
                var name = Text("Name", row.transform, GameController.DecorNames[i], 40, S08Ink, new Vector2(nameR - nameL, rowH), new Vector2((nameL + nameR) / 2, 2), _matPlain);
                name.alignment = TextAlignmentOptions.Left; name.textWrappingMode = TextWrappingModes.NoWrap;
                var buy = Img("Buy", row.transform, V("btn_green.png"), new Vector2(397f, 219f) * k, new Vector2(buyX, 0) + new Vector2(.5f, -1f) * k, null, true);
                ImgW("Coin", buy.transform, S("UI/Icons/icon_coin.png"), 46, new Vector2(-38, 4));
                ui.decorPrice[i] = Text("Price", buy.transform, GameController.DecorCost[i].ToString(), 38, Color.white, new Vector2(100, 56), new Vector2(26, 5), _matS08Green);
                ui.decorPrice[i].textWrappingMode = TextWrappingModes.NoWrap;
                ui.decorBuy[i] = Button(buy);
                ui.decorBuilt[i] = ImgW("Built", row.transform, S("UI/Icons/icon_check.png"), 66, new Vector2(buyX, 0));
                ui.decorBuilt[i].gameObject.SetActive(false);
            }
        }

        static void BuildMessagePopup(GameUi ui, Transform parent)
        {
            // Settings grid: the body in the well (up to 4 lines at the Settings label size), OK on the pill row; no band,
            // so the window ends one pill gap + the rim under OK
            var (cg, panel) = Popup("MessagePopup", parent, S08W, "Hello", out var title, S08H(S08WellH, true, false));
            ui.messagePopup = cg; ui.messagePanel = panel; ui.messageTitle = title;
            float wt = GridWell(panel, panel, S08WellH);
            ui.messageBody = S08Copy("Body", panel, "Message", S08Label, new Vector2(S08WellW - 80f, S08WellH - 60f), new Vector2(0, wt - S08WellH / 2f));
            ui.messageBody.lineSpacing = 6f;
            ui.messageOk = S08Pill("Ok", panel, "green", "OK", new Vector2(S08PillC, GridPillY(panel, S08WellH)), out _);
        }

        // Restart warning (2026-12-16, Sort Streak's "Restarting will end it!"): Settings grid, a big flame with the count
        // in the well, the line on the label row, Restart (red) | Keep Playing (green), one band line.
        static void BuildStreakPopup(GameUi ui, Transform parent)
        {
            var (cg, panel) = Popup("StreakPopup", parent, S08W, "Restart?", out _, S08H(S08WellH));
            ui.streakPopup = cg; ui.streakPanel = panel;
            float wt = GridWell(panel, panel, S08WellH), ic = wt - S08TileIn - 104f;
            var g = Img("Glow", panel, S("Generated/glow_hd.png"), new Vector2(330, 300), new Vector2(0, ic));
            g.color = new Color(1f, .78f, .4f, .8f);
            ImgW("Flame", panel, Load<Sprite>(Art + V2 + "Streak/flame.png"), 200, new Vector2(0, ic + 8f));
            ui.streakBody = S08Copy("Body", panel, "You'll lose your 5-win streak!", S08Label, new Vector2(S08WellW - 60f, 64f), new Vector2(0, wt - S08LabelIn));
            ui.streakBody.textWrappingMode = TextWrappingModes.NoWrap;
            ui.streakBody.enableAutoSizing = true; ui.streakBody.fontSizeMin = 28; ui.streakBody.fontSizeMax = ui.streakBody.fontSize;
            float by = GridPillY(panel, S08WellH);
            ui.streakRestart = S08Pill("Restart", panel, "red", "Restart", new Vector2(S08PillL, by), out _);
            ui.streakKeep = S08Pill("Keep", panel, "green", "Keep Playing", new Vector2(S08PillR, by), out var kt);
            kt.enableAutoSizing = true; kt.fontSizeMin = 30; kt.fontSizeMax = kt.fontSize;
            BandLine("Note", panel, panel, "Win levels in a row for bonus coins", S08WellTop + S08WellH + S08PillGap + S08PillH, S08BandMid);
        }

        // Force update (iKame QA checklist + Aaron 2026-12-11): Remote Config "min_version_code" above the installed
        // version code -> this popup. "Update" opens the store page, "Later" skips it (skippable for now, per Aaron).
        static void BuildUpdatePopup(GameUi ui, Transform parent)
        {
            // Settings grid: the well (logo where the tiles are, "A new version is ready!" on the label row), Later
            // (orange) | Update (green) where Settings has Restart | Continue, one band line
            var (cg, panel) = Popup("UpdatePopup", parent, S08W, "Update!", out _, S08H(S08WellH));
            ui.updatePopup = cg; ui.updatePanel = panel;
            float wt = GridWell(panel, panel, S08WellH), lc = wt - S08TileIn - 104f;
            var g = Img("Glow", panel, S("Generated/glow_hd.png"), new Vector2(330, 300), new Vector2(0, lc));
            g.color = new Color(1f, .93f, .62f, .8f);
            if (_art.logo != null)
            {
                float lh = 200f, lw = lh * _art.logo.rect.width / _art.logo.rect.height;
                if (lw > 600f) { lh *= 600f / lw; lw = 600f; }
                Img("Logo", panel, _art.logo, new Vector2(lw, lh), new Vector2(0, lc)).preserveAspect = true;
            }
            S08Copy("Body", panel, "A new version is ready!", S08Label, new Vector2(S08WellW - 60f, 64f), new Vector2(0, wt - S08LabelIn)).textWrappingMode = TextWrappingModes.NoWrap;
            float by = GridPillY(panel, S08WellH);
            ui.updateLater = S08Pill("Later", panel, "orange", "Later", new Vector2(S08PillL, by), out _);
            ui.updateNow = S08Pill("Update", panel, "green", "Update", new Vector2(S08PillR, by), out _);
            BandLine("Note", panel, panel, "Get the newest fixes and features", S08WellTop + S08WellH + S08PillGap + S08PillH, S08BandMid);
        }
        // PC creative build (iKame Workspace > "PC Build" tab, 2026-12-09): the F12 cheat menu for recording ads.
        // Phones (iKame "In-Game Debug & Cheat Menu" spec, 2026-12-11): the same panel, opened by tapping the Settings
        // title 8 times + password, with Win Level and the SDK debugger. A plain dark debug panel (not player-facing).
        // Logic: GameController.Cheats.cs.
        static void BuildCheatPanel(GameUi ui, Transform croot)
        {
            const float W = 1000f, H = 1554f, rowH = 92f, step = 106f, labelX = -380f, ctrlL = -250f, ctrlR = 470f;
            var root = Stretch("CheatMenu", croot);
            ui.cheatPanel = root.gameObject.AddComponent<CanvasGroup>();
            var block = Img("Blocker", root, null, Vector2.zero, Vector2.zero, null, true);   // the game can't be touched under it
            var brt = block.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
            block.color = new Color(0f, 0f, 0f, .35f);
            var round = S("Generated/rounded.png");
            var panel = Sliced("Panel", root, round, new Vector2(W, H), Vector2.zero, null, true);
            panel.color = new Color32(18, 26, 48, 245);
            panel.pixelsPerUnitMultiplier = 1f;   // small round corners (the default scale-to-height made one big stepped blob)
            var pt = panel.transform;
            Color32 btnCol = new Color32(70, 84, 120, 255), goCol = new Color32(46, 160, 90, 255), white = new Color32(255, 255, 255, 255);

            var title = Text("Title", pt, "Creative Menu  (F12)", 50, white, new Vector2(800, 80), new Vector2(-60, H / 2 - 62), _matPlain);
            title.fontStyle = FontStyles.Bold; title.textWrappingMode = TextWrappingModes.NoWrap;
            UnityEngine.UI.Button Btn(string name, Transform parent, string label, float x0, float x1, float y, Color32 col, out TMP_Text text, out Image img)
            {
                img = Sliced(name, parent, round, new Vector2(x1 - x0, rowH), new Vector2((x0 + x1) / 2f, y), null, true);
                img.color = col;
                text = Text("Label", img.transform, label, 34, white, new Vector2(x1 - x0 - 16, rowH), new Vector2(0, 2), _matPlain);
                text.textWrappingMode = TextWrappingModes.NoWrap; text.enableAutoSizing = true; text.fontSizeMin = 20; text.fontSizeMax = 34;
                return Button(img);
            }
            UnityEngine.UI.Button B(string name, string label, float x0, float x1, float y, out TMP_Text text) => Btn(name, pt, label, x0, x1, y, btnCol, out text, out _);
            UnityEngine.UI.Button G(string name, string label, float x0, float x1, float y) => Btn(name, pt, label, x0, x1, y, goCol, out _, out _);
            TMP_InputField Field(string name, string placeholder, float x0, float x1, float y, TMP_InputField.ContentType type)
            {
                var bg = Sliced(name, pt, round, new Vector2(x1 - x0, rowH), new Vector2((x0 + x1) / 2f, y), null, true);
                bg.color = white;
                var area = Rect("TextArea", bg.transform, new Vector2(x1 - x0 - 36, rowH - 12), Vector2.zero);
                area.gameObject.AddComponent<RectMask2D>();
                var ph = Text("Placeholder", area, placeholder, 30, new Color32(140, 150, 170, 255), new Vector2(x1 - x0 - 36, rowH - 12), Vector2.zero, _matPlain, null, TextAlignmentOptions.Left);
                ph.textWrappingMode = TextWrappingModes.NoWrap; ph.fontStyle = FontStyles.Italic;
                var tx = Text("Text", area, "", 32, Navy, new Vector2(x1 - x0 - 36, rowH - 12), Vector2.zero, _matPlain, null, TextAlignmentOptions.Left);
                tx.textWrappingMode = TextWrappingModes.NoWrap;
                var f = bg.gameObject.AddComponent<TMP_InputField>();
                f.textViewport = area; f.textComponent = tx; f.placeholder = ph; f.fontAsset = UiKit.Font; f.pointSize = 32;
                f.contentType = type; f.lineType = TMP_InputField.LineType.SingleLine; f.targetGraphic = bg;
                f.transition = Selectable.Transition.None;
                var nav = f.navigation; nav.mode = Navigation.Mode.None; f.navigation = nav;
                return f;
            }
            void Label(string text, float y)
            {
                var t = Text("Label", pt, text, 34, new Color32(190, 200, 225, 255), new Vector2(220, rowH), new Vector2(labelX, y), _matPlain, null, TextAlignmentOptions.Left);
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }

            var x = Sliced("Close", pt, round, new Vector2(84, 84), new Vector2(W / 2 - 62, H / 2 - 62), null, true);
            x.color = new Color32(220, 50, 50, 255);
            Text("X", x.transform, "X", 42, white, new Vector2(84, 84), new Vector2(0, 2), _matPlain).fontStyle = FontStyles.Bold;
            ui.cheatClose = Button(x);

            float y = H / 2 - 170f;
            float mid = (ctrlL + ctrlR) / 2f, third = (ctrlR - ctrlL) / 3f, g = 8f;
            Label("Audio", y);
            ui.cheatMusic = B("Music", "Music: ON", ctrlL, mid - g, y, out ui.cheatMusicText);
            ui.cheatSfx = B("Sfx", "SFX: ON", mid + g, ctrlR, y, out ui.cheatSfxText);
            y -= step; Label("Screen", y);
            ui.cheatHideUi = B("HideUi", "Hide UI: OFF", ctrlL, mid - g, y, out ui.cheatHideUiText);
            ui.cheatAds = B("Ads", "Ads: ON", mid + g, ctrlR, y, out ui.cheatAdsText);
            y -= step; Label("Level", y);
            ui.cheatLevelInput = Field("LevelInput", "Level #", ctrlL, ctrlL + 220, y, TMP_InputField.ContentType.IntegerNumber);
            ui.cheatLevelGo = G("Go", "Go", ctrlL + 236, ctrlL + 400, y);
            ui.cheatLevelPrev = B("Prev", "< Prev", ctrlL + 416, ctrlL + 566, y, out _);
            ui.cheatLevelNext = B("Next", "Next >", ctrlL + 582, ctrlR, y, out _);
            y -= step; Label("Test", y);
            {   // three equal buttons: Win Level | Update Popup (force-update check) | SDK Debugger
                float tw = (ctrlR - ctrlL - 32f) / 3f;
                ui.cheatWin = G("WinLevel", "Win Level", ctrlL, ctrlL + tw, y);
                ui.cheatUpdatePopup = B("UpdatePopup", "Update Popup", ctrlL + tw + 16f, ctrlL + 2f * tw + 16f, y, out _);
                ui.cheatSdkDebugger = B("SdkDebugger", "SDK Debugger", ctrlR - tw, ctrlR, y, out _);
            }
            y -= step; Label("Mode", y);
            ui.cheatMode = B("Mode", "Mode: Normal", ctrlL, ctrlR, y, out ui.cheatModeText);
            y -= step; Label("Cheats", y);
            ui.cheatUnlock = B("Unlock", "Unlock all", ctrlL, ctrlL + third - g, y, out _);
            ui.cheatCoins = B("Coins", "+1,000,000 coins", ctrlL + third + g / 2, ctrlL + 2 * third - g / 2, y, out _);
            ui.cheatBoosters = B("Boosters", "+10 boosters", ctrlL + 2 * third + g, ctrlR, y, out _);
            y -= step; Label("Customers", y);
            ui.cheatFacePrev = B("FacePrev", "<", ctrlL, ctrlL + 100, y, out _);
            var fn = Sliced("FaceName", pt, round, new Vector2(ctrlR - ctrlL - 232, rowH), new Vector2(mid, y)); fn.color = new Color32(32, 42, 70, 255);
            ui.cheatFaceText = Text("Text", fn.transform, "Mixed", 32, white, new Vector2(ctrlR - ctrlL - 250, rowH), new Vector2(0, 2), _matPlain);
            ui.cheatFaceText.textWrappingMode = TextWrappingModes.NoWrap;
            ui.cheatFaceNext = B("FaceNext", ">", ctrlR - 100, ctrlR, y, out _);
            y -= step; Label("Background", y);
            ui.cheatBgGame = Btn("BgGame", pt, "Game", ctrlL, ctrlL + third - g, y, btnCol, out _, out ui.cheatBgGameImg);
            ui.cheatBgColour = Btn("BgColour", pt, "Colour", ctrlL + third + g / 2, ctrlL + 2 * third - g / 2, y, btnCol, out _, out ui.cheatBgColourImg);
            ui.cheatBgImage = Btn("BgImage", pt, "Image", ctrlL + 2 * third + g, ctrlR, y, btnCol, out _, out ui.cheatBgImageImg);
            y -= step; Label("Colour", y);
            ui.cheatHexInput = Field("HexInput", "#00FF00", ctrlL, ctrlR - 200, y, TMP_InputField.ContentType.Standard);
            ui.cheatHexApply = G("HexApply", "Apply", ctrlR - 184, ctrlR, y);
            y -= step; Label("Image file", y);
            ui.cheatPathInput = Field("PathInput", "Paste full path: C:\\...\\bg.png", ctrlL, ctrlR - 200, y, TMP_InputField.ContentType.Standard);
            ui.cheatPathLoad = G("PathLoad", "Load", ctrlR - 184, ctrlR, y);
            y -= step; Label("Play", y);
            ui.cheatAutoPlay = B("AutoPlay", "Auto-play level", ctrlL, mid - g, y, out _);
            ui.cheatRestart = B("Restart", "Restart level", mid + g, ctrlR, y, out _);
            y -= step;
            ui.cheatStatus = Text("Status", pt, "", 30, new Color32(255, 214, 120, 255), new Vector2(W - 80, 70), new Vector2(0, y), _matPlain);
            ui.cheatStatus.textWrappingMode = TextWrappingModes.NoWrap; ui.cheatStatus.enableAutoSizing = true; ui.cheatStatus.fontSizeMin = 18; ui.cheatStatus.fontSizeMax = 30;
            var foot = Text("Footer", pt, "PC: F12 open / close, Alt+Enter fullscreen   -   Phone: tap the Settings title 8 times", 26,
                new Color32(150, 160, 190, 255), new Vector2(W - 80, 60), new Vector2(0, -H / 2 + 50), _matPlain);
            foot.textWrappingMode = TextWrappingModes.NoWrap; foot.enableAutoSizing = true; foot.fontSizeMin = 16; foot.fontSizeMax = 26;
            root.gameObject.SetActive(false);

            // password gate (phones): asked before the menu opens (spec: "Password Requirements (Default): 20252026")
            const float GW = 760f, GH = 420f;
            var gate = Stretch("CheatGate", croot);
            ui.cheatGate = gate.gameObject.AddComponent<CanvasGroup>();
            var gb = Img("Blocker", gate, null, Vector2.zero, Vector2.zero, null, true);
            var gbr = gb.rectTransform; gbr.anchorMin = Vector2.zero; gbr.anchorMax = Vector2.one; gbr.offsetMin = gbr.offsetMax = Vector2.zero;
            gb.color = new Color(0f, 0f, 0f, .5f);
            var gp = Sliced("Panel", gate, round, new Vector2(GW, GH), Vector2.zero, null, true);
            gp.color = new Color32(18, 26, 48, 250); gp.pixelsPerUnitMultiplier = 1f;
            var gt = gp.transform;
            var gtt = Text("Title", gt, "Debug menu password", 44, white, new Vector2(GW - 80, 70), new Vector2(0, GH / 2 - 70), _matPlain);
            gtt.fontStyle = FontStyles.Bold; gtt.textWrappingMode = TextWrappingModes.NoWrap;
            var fbg = Sliced("PasswordInput", gt, round, new Vector2(GW - 120, rowH), new Vector2(0, 10), null, true);
            fbg.color = white;
            var farea = Rect("TextArea", fbg.transform, new Vector2(GW - 156, rowH - 12), Vector2.zero);
            farea.gameObject.AddComponent<RectMask2D>();
            var fph = Text("Placeholder", farea, "Password", 32, new Color32(140, 150, 170, 255), new Vector2(GW - 156, rowH - 12), Vector2.zero, _matPlain, null, TextAlignmentOptions.Center);
            fph.fontStyle = FontStyles.Italic;
            var ftx = Text("Text", farea, "", 36, Navy, new Vector2(GW - 156, rowH - 12), Vector2.zero, _matPlain, null, TextAlignmentOptions.Center);
            var pf = fbg.gameObject.AddComponent<TMP_InputField>();
            pf.textViewport = farea; pf.textComponent = ftx; pf.placeholder = fph; pf.fontAsset = UiKit.Font; pf.pointSize = 36;
            pf.contentType = TMP_InputField.ContentType.Pin; pf.lineType = TMP_InputField.LineType.SingleLine; pf.targetGraphic = fbg;
            pf.transition = Selectable.Transition.None; pf.characterLimit = 12;
            var pnav = pf.navigation; pnav.mode = Navigation.Mode.None; pf.navigation = pnav;
            ui.cheatGateInput = pf;
            float bw = (GW - 140) / 2f;
            ui.cheatGateCancel = Btn("Cancel", gt, "Cancel", -GW / 2 + 60, -GW / 2 + 60 + bw, -GH / 2 + 80, btnCol, out _, out _);
            ui.cheatGateOk = Btn("Ok", gt, "OK", GW / 2 - 60 - bw, GW / 2 - 60, -GH / 2 + 80, goCol, out _, out _);
            gate.gameObject.SetActive(false);
        }
    }
}
