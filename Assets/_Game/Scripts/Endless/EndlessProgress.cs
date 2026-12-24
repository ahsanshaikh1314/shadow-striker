using UnityEngine;

namespace ShadowStrike.Endless
{
    public static class EndlessProgress
    {
        private const string BestDistanceKey = "ShadowStrike_Endless_BestDistance";
        private const string BestKillsKey = "ShadowStrike_Endless_BestKills";
        private const string BestBossesKey = "ShadowStrike_Endless_BestBosses";

        public static int BestDistance => PlayerPrefs.GetInt(BestDistanceKey, 0);
        public static int BestKills => PlayerPrefs.GetInt(BestKillsKey, 0);
        public static int BestBosses => PlayerPrefs.GetInt(BestBossesKey, 0);

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(BestDistanceKey);
            PlayerPrefs.DeleteKey(BestKillsKey);
            PlayerPrefs.DeleteKey(BestBossesKey);
            PlayerPrefs.Save();
        }

        public static bool RecordRun(int distance, int kills, int bosses)
        {
            bool newRecord = false;
            if (distance > BestDistance)
            {
                PlayerPrefs.SetInt(BestDistanceKey, distance);
                newRecord = true;
            }
            if (kills > BestKills)
                PlayerPrefs.SetInt(BestKillsKey, kills);
            if (bosses > BestBosses)
                PlayerPrefs.SetInt(BestBossesKey, bosses);

            PlayerPrefs.Save();
            return newRecord;
        }
    }
}

