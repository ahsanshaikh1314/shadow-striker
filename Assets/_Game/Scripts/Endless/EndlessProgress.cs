using System.Text;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>Endless mode's records, the only thing kept between runs.</summary>
    public static class EndlessProgress
    {
        // Numbered anew when the rooms were rebuilt: distances from the old corridors do not compare.
        private const string Prefix = "ShadowStrike_Endless2_";
        private const string BestDistanceKey = Prefix + "BestDistance";
        private const string BestKillsKey = Prefix + "BestKills";
        private const string BestBossesKey = Prefix + "BestBosses";
        private const string BestZoneKey = Prefix + "BestZone";
        private const string BossKey = Prefix + "Fastest_";
        private const string WeaponKey = Prefix + "Weapon_";

        /// <summary>The bosses' names, as their arenas announce them.</summary>
        public static readonly string[] Bosses = { "IRON SHOGUN", "CRESCENT TWINS", "BELL ABBESS", "STORM CALLER", "PUPPETEER" };

        public static int BestDistance => PlayerPrefs.GetInt(BestDistanceKey, 0);
        public static int BestKills => PlayerPrefs.GetInt(BestKillsKey, 0);
        public static int BestBosses => PlayerPrefs.GetInt(BestBossesKey, 0);
        public static int BestZone => PlayerPrefs.GetInt(BestZoneKey, 0);
        /// <summary>Seconds the quickest fight with a boss took; zero if it has never fallen.</summary>
        public static float FastestKill(string boss) => PlayerPrefs.GetFloat(BossKey + boss, 0f);
        public static int BestWith(Weapon weapon) => PlayerPrefs.GetInt(WeaponKey + weapon.Name, 0);

        public static void Reset()
        {
            foreach (string key in new[] { BestDistanceKey, BestKillsKey, BestBossesKey, BestZoneKey }) PlayerPrefs.DeleteKey(key);
            foreach (string boss in Bosses) PlayerPrefs.DeleteKey(BossKey + boss);
            foreach (Weapon weapon in Weapon.All) PlayerPrefs.DeleteKey(WeaponKey + weapon.Name);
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

        private static void Raise(string key, int value)
        {
            if (value > PlayerPrefs.GetInt(key, 0)) PlayerPrefs.SetInt(key, value);
        }

        /// <summary>One figure of a run beside the record it had to beat.</summary>
        public static string Against(string what, int now, int best, string unit)
        {
            string standing = now > best ? "<color=#F2C94C>NEW RECORD</color>"
                : best > now ? $"<color=#8A97B5>{best - now}{unit} short of {best}{unit}</color>"
                : "<color=#8A97B5>equals your best</color>";
            return $"{what}  {now}{unit}    {standing}";
        }

        /// <summary>The records page.</summary>
        public static string Describe()
        {
            var text = new StringBuilder();
            text.Append("<color=#F2C94C>FURTHEST RUN</color>\n")
                .Append(BestDistance > 0 ? $"{BestDistance} m, zone {Mathf.Max(1, BestZone)}" : "no run yet")
                .Append($"\nmost kills {BestKills}, most bosses {BestBosses}\n\n");
            text.Append("<color=#F2C94C>BY WEAPON</color>\n");
            foreach (Weapon weapon in Weapon.All) text.Append(weapon.Name).Append("  ").Append(BestWith(weapon) > 0 ? $"{BestWith(weapon)} m" : "-").Append('\n');
            text.Append("\n<color=#F2C94C>FASTEST KILLS</color>\n");
            foreach (string boss in Bosses) text.Append(boss).Append("  ").Append(FastestKill(boss) > 0f ? $"{FastestKill(boss):0.0} s" : "-").Append('\n');
            return text.ToString();
        }
    }
}
