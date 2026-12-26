using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>The colours of a zone, in the same order as EndlessZones.Themes.</summary>
    [System.Serializable]
    public sealed class ZoneLook
    {
        public Material rooms;  // walls, crates and gates
        public Material ground; // floors
        public Material accent; // lanterns and trims
        public Material outside; // the land round the rooms
        public Color light = Color.white;
        public Color background = Color.black;
    }

    /// <summary>
    /// Every number that shapes an endless run. The builder resets the asset to the values written
    /// here, so this file is the place to tune them. Who fills a room is worked out in RoomFiller, and the
    /// order of rooms in RoomDeck. Reasoning: docs/endless-plan.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Shadow Strike/Endless/Mode Config")]
    public class EndlessModeConfig : ScriptableObject
    {
        [Header("Rooms")]
        public float originShiftThresholdZ = 480f;
        public float visionCullDistanceZ = 22f;

        [Header("Storm: it crosses a room in the room's best unseen time multiplied by the slack")]
        public float stormStartZ = -8f;
        public float[] stormSlack = { 2.4f, 2.2f, 2.0f, 1.85f, 1.7f, 1.6f };      // by zone; the last one repeats
        public float[] stormLeash = { 10f, 9.5f, 9f, 8.5f, 8f, 7.5f };            // furthest it falls behind, metres
        public float[] stormStageSeconds = { 45f, 80f, 115f };                     // into the zone: Downpour, Black Lightning, The Maw
        public float stormStageWarning = 8f;
        public int stormDamage = 10;                                               // each half second inside it
        public float stormKillPushback = 2f;
        public float stormAmbushPushback = 3f;
        public float stormElitePushback = 6f;
        public float stormAlarmLurch = 3f;
        public float stormHoldAfterBoss = 5f;

        [Header("Storm bolts")]
        public int boltDamage = 20;
        public float boltRadius = 1.3f;
        public float boltWarning = 0.9f;
        public float downpourInterval = 1.6f;
        public float lightningInterval = 3f;
        public float surgeInterval = 8f;
        public float surgeWarning = 1.5f;
        public float surgeMetres = 4f;

        [Header("Storm ring round a boss fight")]
        public float ringStartRadius = 16f;
        public float ringEndRadius = 5.5f;
        public float ringSeconds = 75f;

        [Header("Growth, compounding with every room")]
        public float enemyHealthGrowth = 1.07f;
        public float bossHealthGrowth = 1.05f;
        public float bossHealthScale = 2.5f; // over what each boss is built with
        public float enemyDamageGrowth = 1.035f;
        [Tooltip("Endless throws more at the player than a level does, so its first room is a little softer.")]
        public float enemyDamageStart = 0.8f;
        public float armouredHealth = 1.6f;
        public float eliteHealth = 2.5f;

        [Header("Levels")]
        public int xpFirstLevel = 130;
        public int xpPerLevel = 60;
        public float xpGrowthPerRoom = 0.05f;
        public int xpPerRoom = 30;
        [Tooltip("Added share of a room's experience for each stamp: unseen, swift and untouched.")]
        public float xpPerStamp = 0.25f;
        [Tooltip("Swift means within the room's best time multiplied by this.")]
        public float swiftSlack = 1.6f;
        public float xpArmoured = 1.5f;
        public float xpElite = 3f;
        public float strikePerLevel = 0.06f;
        public int healthPerLevel = 6;
        public int healPerLevel = 20;
        public float bossHealFraction = 0.3f;

        [Header("Cards")]
        [Tooltip("Free second looks at a hand, given at the start and again in every zone.")]
        public int rerollsPerZone = 1;
        public int mostRerolls = 3;
        public int healPerSkip = 20;

        [Header("Prizes and shrines")]
        [Tooltip("Share of full health.")]
        public float rewardHeal = 0.4f;
        [Tooltip("Share of what the next level costs.")]
        public float rewardExperience = 0.6f;
        public float shrineSeconds = 10f;

        [Header("Streak")]
        public float streakWindowSeconds = 4.0f;
        public int feverStreakThreshold = 3;
        public float feverDurationSeconds = 6.0f;

        [Header("Catalogs")]
        public List<EndlessChunkDefinition> chunkCatalog = new List<EndlessChunkDefinition>();
        public ZoneLook[] zoneLooks = new ZoneLook[0];

        /// <summary>Zones count from 1; rooms from 0.</summary>
        public int ZoneOf(int room) => RoomDeck.ZoneOf(room);
        public bool IsBossRoom(int room) => room % RoomDeck.RoomsPerZone == RoomDeck.RoomsPerZone - 1;

        public float StormSlack(int zone) => ForZone(stormSlack, zone);
        public float StormLeash(int zone) => ForZone(stormLeash, zone);
        private static float ForZone(float[] values, int zone) => values[Mathf.Clamp(zone - 1, 0, values.Length - 1)];

        public int EnemyHealth(int kindHealth, bool armoured, bool elite, int room) =>
            Mathf.RoundToInt(kindHealth * (elite ? eliteHealth : armoured ? armouredHealth : 1f) * Mathf.Pow(enemyHealthGrowth, room));
        public int BossHealth(int kindHealth, int room) => Mathf.RoundToInt(kindHealth * bossHealthScale * Mathf.Pow(bossHealthGrowth, room));
        public float EnemyDamage(int room) => enemyDamageStart * Mathf.Pow(enemyDamageGrowth, room);
        public int StormDamage(int room) => Mathf.RoundToInt(stormDamage * Mathf.Pow(enemyDamageGrowth, room));

        public int XpToLevelUp(int level) => xpFirstLevel + xpPerLevel * Mathf.Max(0, level - 1);
        public float XpWorth(int room) => 1f + xpGrowthPerRoom * room;
    }
}
