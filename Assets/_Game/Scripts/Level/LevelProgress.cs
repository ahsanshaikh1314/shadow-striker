using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Persists the unlocked level index plus per-level stars and best times in PlayerPrefs.
    /// </summary>
    public static class LevelProgress
    {
        public const int StarClear = 1;
        public const int StarAllGuards = 2;
        public const int StarGhost = 4;

        private const string UnlockedLevelKey = "ShadowStrike_UnlockedLevel";
        private const string StarsKey = "ShadowStrike_Stars_";
        private const string BestTimeKey = "ShadowStrike_BestTime_";
        private const int MaxStoredLevels = 50;

        public static int GetUnlockedLevel()
        {
            return Mathf.Max(1, PlayerPrefs.GetInt(UnlockedLevelKey, 1));
        }

        public static void UnlockUpTo(int levelNumber, int maxLevels)
        {
            int clamped = Mathf.Clamp(levelNumber, 1, Mathf.Max(1, maxLevels));
            int current = GetUnlockedLevel();
            if (clamped > current)
            {
                PlayerPrefs.SetInt(UnlockedLevelKey, clamped);
                PlayerPrefs.Save();
            }
        }

        public static int GetStars(int levelNumber) => PlayerPrefs.GetInt(StarsKey + levelNumber, 0);

        public static int CountStars(int mask)
        {
            int count = 0;
            if ((mask & StarClear) != 0) count++;
            if ((mask & StarAllGuards) != 0) count++;
            if ((mask & StarGhost) != 0) count++;
            return count;
        }

        /// <summary>Merges the earned stars and returns only the ones earned for the first time.</summary>
        public static int AddStars(int levelNumber, int mask)
        {
            int previous = GetStars(levelNumber);
            int newlyEarned = mask & ~previous;
            if (newlyEarned != 0)
            {
                PlayerPrefs.SetInt(StarsKey + levelNumber, previous | mask);
                PlayerPrefs.Save();
            }
            return newlyEarned;
        }

        /// <summary>Best clear time in seconds, or 0 if the level has never been cleared.</summary>
        public static float GetBestTime(int levelNumber) => PlayerPrefs.GetFloat(BestTimeKey + levelNumber, 0f);

        public static bool SubmitTime(int levelNumber, float seconds)
        {
            float best = GetBestTime(levelNumber);
            if (best > 0f && seconds >= best)
            {
                return false;
            }

            PlayerPrefs.SetFloat(BestTimeKey + levelNumber, seconds);
            PlayerPrefs.Save();
            return true;
        }

        public static void ResetProgress()
        {
            PlayerPrefs.SetInt(UnlockedLevelKey, 1);
            for (int level = 1; level <= MaxStoredLevels; level++)
            {
                PlayerPrefs.DeleteKey(StarsKey + level);
                PlayerPrefs.DeleteKey(BestTimeKey + level);
            }
            Wallet.Reset();
        }
    }
}
