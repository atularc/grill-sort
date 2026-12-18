using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GrillSort
{
    /// <summary>References to every authored UI element (filled by the scene builder).</summary>
    public sealed class GameUi : MonoBehaviour
    {
        [Header("Stage")]
        public Image background;
        public Image front;
        /// <summary>The theme's background continued upward (StageLayout.backgroundTop).</summary>
        public Image backgroundTop;
        /// <summary>Top band sign: this level's foods (GameController.FillTopSign).</summary>
        public Image[] topSignFoods;
        public TextMeshProUGUI topSignText;
        public StageLayout layout;
        public GrillView[] grills;
        public CustomerView[] customers;
        public RectTransform flyLayer;
        public RectTransform[] flyers;
        public Image[] flyerFoods;
        /// <summary>Difficulty tag under the level pill (EASY ... SUPER HARD, or HARD on Hard levels).</summary>
        public Image tierTag;
        public TMPro.TextMeshProUGUI tierTagText;
        /// <summary>Foil over a flying piece that is still wrapped.</summary>
        public Image[] flyerFoils;
        public Image[] flyerShadows;
        /// <summary>The small skewer a finished order flies up to its customer on (same layout as the bubble skewers).</summary>
        public SkewerStack serveSkewer;

        [Header("HUD")]
        public Button pauseButton;
        public TMP_Text levelText;
        public TMP_Text coinText;
        public RectTransform coinIcon;
        public TMP_Text ordersText;
        public RectTransform ordersFill;
        public float ordersFillMax = 300f;

        /// <summary>v2 HUD: the small skewer on the orders pill (shows the level's first order food).</summary>
        public SkewerStack ordersIcon;

        [Header("Boosters (undo, hint, shuffle, extra)")]
        public Button[] boosters;
        public TMP_Text[] boosterCounts;
        /// <summary>v2: disc + icon + count badge per booster, and the lock (padlock + "Lv.N") while it is still locked.</summary>
        public Image[] boosterDiscs, boosterIcons, boosterBadges;
        public RectTransform[] boosterLocks;
        public TMP_Text[] boosterLockText;
        public Sprite boosterDiscOn, boosterDiscLocked, badgeCount, badgePlus;

        [Header("Banner ad strip (v2)")]
        public RectTransform banner;
        public GameObject bannerPlaceholder;
        public Button bannerRemove;

        [Header("Booster Unlocked popup (v2)")]
        public CanvasGroup unlockPopup;
        public RectTransform unlockPanel;
        public TMP_Text unlockName, unlockDesc;
        public Image unlockIcon;
        public Button unlockClaim;

        [Header("Tips / toast")]
        [Header("Hard start card")]
        public CanvasGroup hardCard;
        public RectTransform hardBand, hardBadge, hardPanel;
        public TMP_Text hardTitle, hardLine, hardGoodLuck;
        public CanvasGroup tip;
        public TMP_Text tipText;
        public CanvasGroup toast;
        public TMP_Text toastText;

        [Header("Win screen (FishUp!-style Well Done)")]
        public CanvasGroup winPopup;
        public RectTransform winPanel;
        public Image winDim;
        public RectTransform winWord, winBubble, winMultBar, winPointer;
        public Image winGlow, winRays;
        public Image[] winSparkles;
        public Button winNext, winDouble;
        public TMP_Text winCoins, winDoubleLabel, winDoubleAmount;
        public RectTransform winCoinPill, winCoinPillIcon;
        public TMP_Text winCoinPillText;
        public RectTransform[] winFlyCoins;
        /// <summary>v2 (Skewer Jam): "Up next" booster track and the reward amount under the coin pile.</summary>
        public RectTransform winTrack, winTrackFill;
        public float winTrackFillMax = 1080f;
        public TMP_Text winTrackText, winPileText;
        public Image[] winTrackIcons;
        public Image winTrackCheck;

        [Header("Pause popup")]
        public CanvasGroup pausePopup;
        public RectTransform pausePanel;
        public Button pauseResume, pauseRestart, pauseHaptics, pauseClose, pauseRestore;
        public TMP_Text pauseHapticsText;
        public Image pauseHapticsImage;
        public Sprite hapticsOnSprite, hapticsOffSprite;
        /// <summary>Volume sliders (0..1) and their % labels.</summary>
        public Slider musicSlider, sfxSlider;   // unused since v2.1 (toggle tiles; user: "no need for sliders")
        // v2.1 order queue on screen: the next customers wait at the left with a mini order bubble + "people waiting" pill
        public RectTransform[] queueFigures;
        public Image[] queueBodies, queueFoods;
        public RectTransform[] queueBubbles;
        public GameObject waitingPill;
        public TMP_Text waitingText;
        public Button pauseSound, pauseMusic;
        public Image pauseSoundImage, pauseMusicImage;
        public GameObject pauseSoundOff, pauseMusicOff, pauseHapticsOff;
        public Sprite toggleOnSprite, toggleOffSprite;
        public TMP_Text musicValue, sfxValue;

        [Header("Stuck popup")]
        public CanvasGroup stuckPopup;
        public RectTransform stuckPanel;
        public TMP_Text stuckTitle, stuckCaption, stuckPrice, stuckReason;
        public Image stuckIcon;
        public RectTransform stuckOffer, stuckGiveUp;
        public Button stuckClose, stuckBuy, stuckAd, stuckUndo, stuckRetry, stuckKeep;

        [Header("Loading screen (game start)")]
        public CanvasGroup loading;
        /// <summary>Full-screen painted scene, cover-fit (sprite set at runtime: theme override or the default key art).</summary>
        public Image loadingBg;
        public RectTransform loadingLogo, loadingMascot;
        [Tooltip("The logo's letters / foods over its backing (rows: 0 SIZZLE, 1 STREAK, 2 SORT foods), animated in by GameController.LogoBuild")]
        public RectTransform[] loadingLogoParts; public int[] loadingLogoRows;
        public Image loadingRays;
        public Image[] loadingSteam, loadingEmbers, loadingSparkles;
        /// <summary>Snow drifting over the winter loading art (2026-12-13).</summary>
        public Image[] loadingSnow;
        [Tooltip("The loading hero on her own layer (behind the table layer); breathes gently. Null = painted into the art.")]
        public RectTransform loadingHero;
        [Tooltip("Palm-leaf clusters over the beach loading art, swayed by the wind (2026-12-14). Empty = none.")]
        public RectTransform[] loadingLeaves;
        [Tooltip("True when the hero rises in from behind a table layer (kitchen art); false = she only breathes in place.")]
        public bool loadingHeroRises;
        [Tooltip("Warm glows over the string-light bulbs of the street loading art, twinkling (2026-12-14). Empty = none.")]
        public Image[] loadingLights;
        public RectTransform loadingBarFill;
        public float loadingBarMax = 500f;
        public TMP_Text loadingText;

        [Header("Tutorial hand")]
        public RectTransform handLayer;
        public RectTransform hand;
        public Image handImage;
        public Image handRing;
        /// <summary>Fades the glove and its soft shadow together.</summary>
        public CanvasGroup handGroup;
        /// <summary>A see-through copy of the piece the hand drags, so the move is obvious.</summary>
        public Image handGhost;

        [Header("Home screen (meta, 2026-11-23)")]
        public CanvasGroup home;
        /// <summary>The stall: theme background + counter front, cover-fit like the game; decorations sit in its normalised coordinates.</summary>
        public Image homeBg, homeFront;
        public Image[] homeDecor;
        public Image[] homeCustomers;
        public RectTransform homeMascot;
        public Image[] homeSparkles;
        public Button homePlay, homeDaily, homeDecorate, homeSettings;
        public TMP_Text homePlayText, homeWorldName, homeWorldNext, homeCoinText, homeDecorCount;
        public RectTransform homeCoinIcon, homeWorldFill;
        public float homeWorldFillMax = 400f;
        public Image homeDailyDot, homeDecorateDot;

        [Header("Daily reward popup")]
        public CanvasGroup dailyPopup;
        public RectTransform dailyPanel;
        public Image[] dailyTiles, dailyIcons, dailyChecks;
        public TMP_Text[] dailyAmounts, dailyDays;
        public Button dailyClaim, dailyClose;
        public TMP_Text dailyClaimText;

        [Header("Decorate popup")]
        public CanvasGroup decorPopup;
        public RectTransform decorPanel;
        public Button[] decorBuy;
        public TMP_Text[] decorPrice;
        public Image[] decorBuilt;
        public TMP_Text decorProgress;   // "Stall built: 3 / 6" under the ribbon
        public Button decorClose;

        /// <summary>The wooden shelf the booster tiles stand on.</summary>
        public Image boosterShelf;

        [Header("PC creative build: F12 cheat menu (iKame PC Build tab)")]
        /// <summary>Full-screen custom background for ad recording (solid colour / local image), under the World.</summary>
        public RawImage customBg;
        public CanvasGroup cheatPanel;
        public Button cheatClose, cheatMusic, cheatSfx, cheatHideUi, cheatAds, cheatLevelGo, cheatLevelPrev, cheatLevelNext,
            cheatMode, cheatUnlock, cheatCoins, cheatBoosters, cheatFacePrev, cheatFaceNext,
            cheatBgGame, cheatBgColour, cheatBgImage, cheatHexApply, cheatPathLoad, cheatAutoPlay, cheatRestart,
            cheatWin, cheatUpdatePopup, cheatSdkDebugger, cheatGateOk, cheatGateCancel, pauseTitleTap;
        public TMP_Text cheatMusicText, cheatSfxText, cheatHideUiText, cheatAdsText, cheatModeText, cheatFaceText,
            cheatStatus;
        public Image cheatBgGameImg, cheatBgColourImg, cheatBgImageImg;
        public TMP_InputField cheatLevelInput, cheatHexInput, cheatPathInput, cheatGateInput;
        /// <summary>Phones: the password asked before the debug menu opens (iKame cheat spec).</summary>
        public CanvasGroup cheatGate;

        [Header("Message popup")]
        public CanvasGroup messagePopup;
        public RectTransform messagePanel;
        public TMP_Text messageTitle, messageBody;
        public Button messageOk;

        [Header("Win streak + Sizzle combo (2026-12-16, GameController.Streak.cs)")]
        /// <summary>HUD: flame + streak count under the coin pill (mirrors the people-waiting pill).</summary>
        public RectTransform streakPill;
        public Image streakFlame;
        public TMP_Text streakText;
        public Sprite flameOn, flameOut;
        /// <summary>HUD: "Combo x3" under the streak pill with a bar that drains until the combo window closes.</summary>
        public CanvasGroup comboMeter;
        public TMP_Text comboText;
        public Image comboFlame;
        public RectTransform comboFill;
        public float comboFillMax = 180f;
        /// <summary>Win screen: streak chip (flame, "5 Win Streak", "+50%"), combo chip ("Combo bonus +12"), "New Best!" tag.</summary>
        public RectTransform winBonusRow, winStreakChip, winComboChip, winStreakBest;
        public Image winStreakFlame;
        public TMP_Text winStreakText, winComboText;
        /// <summary>Stuck popup: the streak at stake (flame badge on the rescue tile), the give-up page's caption and icon.</summary>
        public RectTransform stuckStreak;
        public TMP_Text stuckStreakText, stuckQuitCaption;
        public Image stuckQuitIcon;
        public Sprite heartSprite;
        /// <summary>"Restart?" warning when a streak would end (Settings > Restart).</summary>
        public CanvasGroup streakPopup;
        public RectTransform streakPanel;
        public TMP_Text streakBody;
        public Button streakRestart, streakKeep;

        [Header("Force update (iKame Remote Config min_version_code)")]
        public CanvasGroup updatePopup;
        public RectTransform updatePanel;
        public Button updateNow, updateLater;
    }
}
