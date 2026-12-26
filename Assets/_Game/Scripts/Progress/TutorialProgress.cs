using UnityEngine;

namespace ShadowStrike.Progress
{
    /// <summary>Whether the player has been shown the ropes, or has been let off them.</summary>
    public static class TutorialProgress
    {
        public const string Scene = "Tutorial";
        private const string Key = "ShadowStrike_TutorialDone";

        public static bool Done => PlayerPrefs.GetInt(Key, 0) != 0;

        public static void MarkDone()
        {
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
        }

        public static void Reset() => PlayerPrefs.DeleteKey(Key);
    }
}
