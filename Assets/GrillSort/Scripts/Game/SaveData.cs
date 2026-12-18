using UnityEngine;

namespace GrillSort
{
    /// <summary>Player progress in PlayerPrefs (fine for the prototype).</summary>
    public static class SaveData
    {
        const string K = "gs.";
        public static int Level
        {
            get => PlayerPrefs.GetInt(K + "level", 1);
            set
            {
                bool unlocked = value > PlayerPrefs.GetInt(K + "level", 1);
                PlayerPrefs.SetInt(K + "level", value); PlayerPrefs.Save();
                if (unlocked) Sdk.SetLevelUnlock(value);   // iKame SDK: the highest unlocked level (level ad rules read it)
            }
        }
        public static int Coins
        {
            get => PlayerPrefs.GetInt(K + "coins", 250);
            set { PlayerPrefs.SetInt(K + "coins", value); PlayerPrefs.Save(); Sdk.SetCoinBalance(value); }   // iKame SDK: balance user property
        }
        public static bool Sound { get => PlayerPrefs.GetInt(K + "sound", 1) == 1; set { PlayerPrefs.SetInt(K + "sound", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool Music { get => PlayerPrefs.GetInt(K + "music", 1) == 1; set { PlayerPrefs.SetInt(K + "music", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>Volume sliders, 0..1 (user 2026-11-22). Both default to 40%.</summary>
        public static float MusicVol { get => PlayerPrefs.GetFloat(K + "musicVol", .4f); set { PlayerPrefs.SetFloat(K + "musicVol", value); PlayerPrefs.Save(); } }
        public static float SfxVol { get => PlayerPrefs.GetFloat(K + "sfxVol", .4f); set { PlayerPrefs.SetFloat(K + "sfxVol", value); PlayerPrefs.Save(); } }
        public static int MusicTrack { get => PlayerPrefs.GetInt(K + "track", 0); set { PlayerPrefs.SetInt(K + "track", value); PlayerPrefs.Save(); } }
        public static bool Haptic { get => PlayerPrefs.GetInt(K + "haptic", 1) == 1; set { PlayerPrefs.SetInt(K + "haptic", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static int LastTheme { get => PlayerPrefs.GetInt(K + "theme", 0); set { PlayerPrefs.SetInt(K + "theme", value); PlayerPrefs.Save(); } }

        // ---- meta (2026-11-23): stall decorations (bit i = decoration i built), daily reward streak
        public static int Decor { get => PlayerPrefs.GetInt(K + "decor", 0); set { PlayerPrefs.SetInt(K + "decor", value); PlayerPrefs.Save(); } }
        public static bool HasDecor(int i) => (Decor & (1 << i)) != 0;
        /// <summary>Next daily reward to claim (0..6), and the day (yyyymmdd) the last one was claimed.</summary>
        public static int DailyIndex { get => PlayerPrefs.GetInt(K + "dailyIdx", 0); set { PlayerPrefs.SetInt(K + "dailyIdx", value); PlayerPrefs.Save(); } }
        public static int DailyLast { get => PlayerPrefs.GetInt(K + "dailyLast", 0); set { PlayerPrefs.SetInt(K + "dailyLast", value); PlayerPrefs.Save(); } }
        public static int Today { get { var d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; } }
        public static bool DailyReady => DailyLast != Today;

        // ---- win streak + DDA (2026-12-16, GameController.Streak.cs)
        /// <summary>Levels won in a row (Restart / Retry ends it), and the best run ever.</summary>
        public static int Streak { get => PlayerPrefs.GetInt(K + "streak", 0); set { PlayerPrefs.SetInt(K + "streak", value); PlayerPrefs.Save(); } }
        public static int BestStreak { get => PlayerPrefs.GetInt(K + "bestStreak", 0); set { PlayerPrefs.SetInt(K + "bestStreak", value); PlayerPrefs.Save(); } }
        /// <summary>A streak that just ended (shown once on the next level as a kind word + the flame going out); 0 = none.</summary>
        public static int StreakLost { get => PlayerPrefs.GetInt(K + "streakLost", 0); set { PlayerPrefs.SetInt(K + "streakLost", value); PlayerPrefs.Save(); } }
        /// <summary>Failed attempts (Retry / Restart) on <see cref="FailLevel"/>; a win clears it.</summary>
        public static int FailLevel { get => PlayerPrefs.GetInt(K + "failLevel", 0); set { PlayerPrefs.SetInt(K + "failLevel", value); PlayerPrefs.Save(); } }
        public static int FailCount { get => PlayerPrefs.GetInt(K + "failCount", 0); set { PlayerPrefs.SetInt(K + "failCount", value); PlayerPrefs.Save(); } }
        public static int FailsOn(int level) => FailLevel == level ? FailCount : 0;

        static readonly int[] DefaultBoosters = { 3, 2, 1, 1 };
        public static int Booster(int i) => PlayerPrefs.GetInt(K + "boost" + i, DefaultBoosters[i]);
        /// <summary>v2: the "Booster Unlocked" card was shown for booster i.</summary>
        public static bool BoosterSeen(int i) => PlayerPrefs.GetInt(K + "boostSeen" + i, 0) == 1;
        public static void SetBoosterSeen(int i) { PlayerPrefs.SetInt(K + "boostSeen" + i, 1); PlayerPrefs.Save(); }
        public static void SetBooster(int i, int v) { PlayerPrefs.SetInt(K + "boost" + i, Mathf.Max(0, v)); PlayerPrefs.Save(); }
    }
}
