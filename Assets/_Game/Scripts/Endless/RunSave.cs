using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A run put by so that it can be taken up again: it starts at the door of the room the player was in, with
    /// what they carried. One is kept, and it goes when the run ends.
    /// </summary>
    [System.Serializable]
    public sealed class RunSave
    {
        private const string Key = "ShadowStrike_Endless_Run";
        private const int Version = 1;

        public int version = Version;
        public bool hard;         // strikes only from behind

        // The world
        public int room;
        public string roomId;
        public bool mirrored;
        public float entranceX;
        public float shift;       // how far north of the first door this room begins
        public int[] themes;      // the zones dealt so far
        public float stormClock;
        public int stormStage;

        // The player
        public int distance;
        public int zone = 1;
        public int health;
        public int maxHealth;
        public int charges;
        public int meter;
        public string weapon;
        public string[] cards = new string[0];
        public int[] ranks = new int[0];
        public int[] kept = new int[0]; // what a card remembers from one room to the next

        // Levelling
        public int level = 1;
        public int xp;
        public int kills;
        public int bosses;
        public int rerolls;
        public int[] pending = new int[0]; // hands still owed
        public bool rareNext;
        public int schoolNext = -1;

        /// <summary>Set by the menu when the next run is to be this one.</summary>
        public static bool Resume;

        public static bool Exists => Load() != null;

        public static RunSave Load()
        {
            string text = PlayerPrefs.GetString(Key, string.Empty);
            if (text.Length == 0) return null;
            RunSave save = JsonUtility.FromJson<RunSave>(text);
            return save != null && save.version == Version && !string.IsNullOrEmpty(save.roomId) ? save : null;
        }

        public void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Resume = false;
    }
}
