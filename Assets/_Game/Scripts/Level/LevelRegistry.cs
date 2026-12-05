using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Level
{
    [Serializable]
    public struct LevelEntry
    {
        public int levelNumber;
        public string sceneName;
        public string displayTitle;
        [TextArea(1, 3)] public string hintText;
    }

    /// <summary>
    /// Ordered catalog of playable levels used by Level Select and GameManager progression.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelRegistry", menuName = "Shadow Strike/Level Registry")]
    public class LevelRegistry : ScriptableObject
    {
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private List<LevelEntry> levels = new List<LevelEntry>();

        public string MainMenuSceneName => mainMenuSceneName;
        public IReadOnlyList<LevelEntry> Levels => levels;
        public int LevelCount => levels.Count;

        public bool TryGetLevel(int levelNumber, out LevelEntry entry)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].levelNumber == levelNumber)
                {
                    entry = levels[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public void SetLevels(List<LevelEntry> entries)
        {
            levels = entries ?? new List<LevelEntry>();
        }
    }
}
