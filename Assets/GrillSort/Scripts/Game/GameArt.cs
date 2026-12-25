using System;
using UnityEngine;

namespace GrillSort
{
    /// <summary>Every sprite/clip the game swaps at runtime, wired by "Grill Sort > Run Full Setup" (no Resources folder).</summary>
    [CreateAssetMenu(menuName = "Grill Sort/Game Art")]
    public sealed class GameArt : ScriptableObject
    {
        [Serializable]
        public sealed class FoodArt
        {
            public string name;
            public Sprite grilled, medium, raw;
            public Sprite shadow, shadowRaw;
            /// <summary>Cook show layers drawn over this food (Tools/ArtPipeline/make_cook_fx.py): the fire's sear, the sauce.</summary>
            public Sprite sear, sauce;
            /// <summary>Display width in design px at 1080p (from the mockup).</summary>
            public float width = 150f;
            /// <summary>Share of the sprite's height the food really covers (alpha bounds; GrillSortSetup measures it). On a tray
            /// every food is drawn at ONE visible height, so the gaps between pieces are equal (user 2026-12-09).</summary>
            public float visibleH = 0f;
            /// <summary>Visible height in design px at <see cref="width"/>.</summary>
            public float VisibleHeight => width * (visibleH > 0f ? visibleH : .87f);
        }

        [Serializable]
        public sealed class ThemeDef
        {
            public string name;
            public string displayName;
            public Sprite background, backgroundCalm, front;
            /// <summary>The background continued upward (same width), shown above it when a tall screen brings the stage
            /// down (StageLayout.backgroundTop). Null = the stage stays at the top.</summary>
            public Sprite backgroundTop;
            /// <summary>Counter top in px of the 1024x1536 source image.</summary>
            public float counterTop = 528f;
            /// <summary>Bottom of the counter front / curtain in px of the source (0 = unknown: fixed gap).</summary>
            public float counterBottom;
            public int unlockLevel = 1;
            /// <summary>Optional loading scene for this theme (or a season); empty = <see cref="GameArt.loadingKeyArt"/>.</summary>
            public Sprite loadingArt;
            /// <summary>Theme kit (user 2026-12-04: "themes everything should be identical according to the theme"):
            /// this world's own trays. Null = the GameArt defaults (grill / grillDark / grillHelper).</summary>
            public Sprite tray, trayLit, trayHelper;
            public Sprite Back => backgroundCalm != null ? backgroundCalm : background;
        }

        /// <summary>The theme of the level being played (set by GameController.ApplyTheme; runtime only).</summary>
        [System.NonSerialized] public ThemeDef activeTheme;

        /// <summary>The tray sprite for the active theme: helper (free tray), lit (finished) or normal.</summary>
        public Sprite TraySprite(bool lit, bool helper)
        {
            var t = activeTheme;
            if (helper)
            {
                if (t != null && t.trayHelper != null) return t.trayHelper;
                if (grillHelper != null) return grillHelper;
            }
            if (lit) return t != null && t.trayLit != null ? t.trayLit : grill;
            return t != null && t.tray != null ? t.tray : grillDark;
        }

        public FoodArt[] foods;
        /// <summary>Customer faces (waiting), and the same people delighted / impatient (CustomersPeople_v3, one drawing per person).</summary>
        public Sprite[] customers;
        public Sprite[] customersHappy, customersAngry;
        /// <summary>Cut-out rig (Aaron 2026-12-07, Tools/ArtPipeline/rig_people.py): per person a body and a head layer on
        /// the same 512 canvas as <see cref="customers"/>, and the neck pivot of the head (0..1, from the bottom-left).
        /// Empty = no rig, the single drawing is used.</summary>
        public Sprite[] customerBodies, customerHeads;
        public Vector2[] customerNecks;
        /// <summary>Blink overlays for the rig head (v5 set, Tools/ArtPipeline/cut_people5.py): 3 per person (half shut,
        /// nearly shut, shut) at [person * 3 + frame], all in one rect per person (x, y, w, h in the 512 sprite, y from the
        /// top). Empty = the set has no blink art.</summary>
        public Sprite[] customerBlinks;
        public Vector4[] customerBlinkRects;
        [Header("Customer emotes")]
        public Sprite emoteHeart;
        public Sprite emoteSweat, emoteAngry, emoteYummy;
        public ThemeDef[] themes;

        [Header("Board")]
        public Sprite grill;
        public Sprite grillDark;
        /// <summary>The glowing coal bed, drawn UNDER <see cref="grill"/> / <see cref="grillDark"/> (which have the glow cut out) so it can flicker.</summary>
        public Sprite grillGlow;
        public Sprite grillDarkGlow;
        /// <summary>Shimmer layers over the glow bed (different random patches, pulsed out of step): lit / normal grill.</summary>
        public Sprite grillHotA, grillHotB, grillDarkHotA, grillDarkHotB;
        [Header("Loading screen")]
        /// <summary>Painted full-screen loading scene, used unless the current theme has its own <see cref="ThemeDef.loadingArt"/>.</summary>
        public Sprite loadingKeyArt;
        public Sprite logo, mascot;
        /// <summary>Helper tray (no customer): steel frame instead of red enamel, drawn over <see cref="grillDarkGlow"/>.</summary>
        public Sprite grillHelper;
        public Sprite skewer;
        /// <summary>Wrapped "?" food (foil) and the chains over a locked tray (demo mechanics 2026-11-26).</summary>
        public Sprite foilWrap, lockChains, iconLock;

        [Header("UI swaps")]
        public Sprite iconAddTray, iconShuffle;
        /// <summary>Booster icons by index (undo, hint, shuffle, extra tray): the "Booster Unlocked" card shows them.</summary>
        public Sprite[] boosterIcons;
        /// <summary>Bottom bar while the boosters are off: sound, music, vibration, restart (Tools/ArtPipeline/make_bar_tiles.py
        /// = clean copies of the Settings tiles), the grey "off" look of the first three, and the red slash over it.</summary>
        public Sprite[] barIcons, barIconsOff;
        public Sprite barSlash;
        public Sprite starOn;
        public Sprite starOff;

        [Header("Audio")]
        public AudioClip pick;
        public AudioClip drop, invalid, sizzle, serve, coin, win, click;
        /// <summary>CC0 sound set (2026-11-21, Tools/ArtPipeline/make_audio.py, licences in ArtSource/Audio/LICENSES.md).</summary>
        public AudioClip[] drops;
        public AudioClip star, whoosh, pop, fail, sizzleLoop, music;
        public AudioClip popup;
        /// <summary>Praise voice lines, in GameController.PraiseWords order, and the Hard card's "Good luck!" (Kokoro, calm).</summary>
        public AudioClip[] praiseVoice;
        public AudioClip goodLuckVoice;   // a popup opens (2026-12-05)
        /// <summary>Background music choices (index 0 = <see cref="music"/>); the pause menu's Music button cycles them.</summary>
        public AudioClip[] musicTracks;
        public string[] musicNames;

        public ThemeDef ThemeForLevel(int level)
        {
            ThemeDef best = themes[0];
            foreach (var t in themes) if (t.unlockLevel <= level && t.unlockLevel >= best.unlockLevel) best = t;
            return best;
        }
    }
}
