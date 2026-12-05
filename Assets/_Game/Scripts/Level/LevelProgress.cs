using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Persists the highest unlocked level index in PlayerPrefs.
    /// </summary>
    public static class LevelProgress
    {
        private const string UnlockedLevelKey = "ShadowStrike_UnlockedLevel";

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

        public static void ResetProgress()
        {
            PlayerPrefs.SetInt(UnlockedLevelKey, 1);
            PlayerPrefs.Save();
        }
    }
}
