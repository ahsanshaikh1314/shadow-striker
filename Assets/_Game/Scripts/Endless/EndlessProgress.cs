using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>Endless mode's records, the only thing kept between runs.</summary>
    public static class EndlessProgress
    {
        // Numbered anew when the rooms were rebuilt: distances from the old corridors do not compare.
        private const string Prefix = "ShadowStrike_Endless2_";
        private const string BestDistanceKey = Prefix + "BestDistance";
        private const string BestHardKey = Prefix + "BestHard";
        private const string BestKillsKey = Prefix + "BestKills";
        private const string BestBossesKey = Prefix + "BestBosses";
        private const string BestZoneKey = Prefix + "BestZone";
        private const string BossKey = Prefix + "Fastest_";
        private const string WeaponKey = Prefix + "Weapon_";
        private const string NightmareVisitsKey = Prefix + "NightmareVisits_";
        private const string NightmareBossesKey = Prefix + "NightmareBosses_";

        /// <summary>The bosses' names, as their arenas announce them.</summary>
        public static readonly string[] Bosses = { "IRON SHOGUN", "CRESCENT TWINS", "BELL ABBESS", "STORM CALLER", "PUPPETEER" };

        public static int BestDistance => PlayerPrefs.GetInt(BestDistanceKey, 0);
        /// <summary>The furthest a run in hard mode has gone. Such a run counts toward the other records too.</summary>
        public static int BestHardDistance => PlayerPrefs.GetInt(BestHardKey, 0);
        public static int BestKills => PlayerPrefs.GetInt(BestKillsKey, 0);
        public static int BestBosses => PlayerPrefs.GetInt(BestBossesKey, 0);
        public static int BestZone => PlayerPrefs.GetInt(BestZoneKey, 0);
        /// <summary>Seconds the quickest fight with a boss took; zero if it has never fallen.</summary>
        public static float FastestKill(string boss) => PlayerPrefs.GetFloat(BossKey + boss, 0f);
        public static int BestWith(Weapon weapon) => PlayerPrefs.GetInt(WeaponKey + weapon.Name, 0);

        /// <summary>The deepest rank of Nightmare ever reached; 0 if none.</summary>
        public static int DeepestNightmare
        {
            get
            {
                int deepest = EndlessZones.NightmareRank(BestZone);
                // A rank entered in a run that has not ended yet counts too.
                for (int rank = Nightmares.Told; rank > deepest; rank--) if (NightmareVisits(rank) > 0) return rank;
                return deepest;
            }
        }
        // Counted by the ranks that are told apart, so every rank past the last shares its figures.
        public static int NightmareVisits(int rank) => PlayerPrefs.GetInt(NightmareVisitsKey + Nightmares.Index(rank), 0);
        public static int NightmareBosses(int rank) => PlayerPrefs.GetInt(NightmareBossesKey + Nightmares.Index(rank), 0);

        public static void RecordNightmare(int rank)
        {
            if (rank <= 0) return;
            PlayerPrefs.SetInt(NightmareVisitsKey + Nightmares.Index(rank), NightmareVisits(rank) + 1);
            PlayerPrefs.Save();
        }

        public static void RecordNightmareBoss(int rank)
        {
            if (rank <= 0) return;
            PlayerPrefs.SetInt(NightmareBossesKey + Nightmares.Index(rank), NightmareBosses(rank) + 1);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            foreach (string key in new[] { BestDistanceKey, BestHardKey, BestKillsKey, BestBossesKey, BestZoneKey }) PlayerPrefs.DeleteKey(key);
            foreach (string boss in Bosses) PlayerPrefs.DeleteKey(BossKey + boss);
            foreach (Weapon weapon in Weapon.All) PlayerPrefs.DeleteKey(WeaponKey + weapon.Name);
            for (int i = 0; i < Nightmares.Told; i++)
            {
                PlayerPrefs.DeleteKey(NightmareVisitsKey + i);
                PlayerPrefs.DeleteKey(NightmareBossesKey + i);
            }
            PlayerPrefs.Save();
        }

        /// <summary>True if that was the quickest yet.</summary>
        public static bool RecordBoss(string boss, float seconds)
        {
            float best = FastestKill(boss);
            if (best > 0f && seconds >= best) return false;
            PlayerPrefs.SetFloat(BossKey + boss, seconds);
            PlayerPrefs.Save();
            return true;
        }

        public static bool RecordRun(int distance, int kills, int bosses, int zone, Weapon weapon)
        {
            bool newRecord = distance > BestDistance;
            Raise(BestDistanceKey, distance);
            Raise(BestKillsKey, kills);
            Raise(BestBossesKey, bosses);
            Raise(BestZoneKey, zone);
            if (weapon != null) Raise(WeaponKey + weapon.Name, distance);
            PlayerPrefs.Save();
            return newRecord;
        }

        public static void RecordHard(int distance)
        {
            Raise(BestHardKey, distance);
            PlayerPrefs.Save();
        }

        private static void Raise(string key, int value)
        {
            if (value > PlayerPrefs.GetInt(key, 0)) PlayerPrefs.SetInt(key, value);
        }
    }
}
