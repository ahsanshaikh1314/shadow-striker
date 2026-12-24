using System.Collections.Generic;
using UnityEngine;

namespace ShadowStrike.Endless
{
    [CreateAssetMenu(menuName = "Shadow Strike/Endless/Mode Config")]
    public class EndlessModeConfig : ScriptableObject
    {
        [Header("Streaming & Cadence")]
        public float standardChunkLength = 24f;
        public float bossChunkLength = 28f;
        public int chunksPerBossMilestone = 5;
        public float originShiftThresholdZ = 480f;
        public float visionCullDistanceZ = 22f;

        [Header("Shadow Storm")]
        public float stormStartZ = -8f;
        public float stormBaseSpeed = 1.6f;
        public float stormTierSpeedBonus = 0.18f;
        public float stormMaxSpeed = 3.1f;
        public float stormCatchupGap = 18f;
        public float stormCatchupMult = 1.35f;
        public float stormMercyGap = 4f;
        public float stormMercyMult = 0.85f;
        public float stormKillStallSeconds = 1.0f;
        public float stormPostBossStallSeconds = 5.0f;
        public float stormLethalDepth = 5.0f;
        public float sentinelSurgeStormLurch = 3.0f;

        [Header("XP & Streak")]
        public int xpPerSentinel = 20;
        public int xpPerGunner = 30;
        public int xpPerBoss = 120;
        public float streakWindowSeconds = 4.0f;
        public int feverStreakThreshold = 3;
        public float feverDurationSeconds = 6.0f;

        [Header("Catalogs")]
        public List<EndlessBuffDefinition> buffCatalog = new List<EndlessBuffDefinition>();
        public List<EndlessChunkDefinition> chunkCatalog = new List<EndlessChunkDefinition>();
        public EndlessChunkDefinition bossArenaDefinition;

        public static int GetXPRequiredForLevel(int level)
        {
            int n = Mathf.Max(0, level - 1);
            return 40 + 25 * n + 8 * n * n;
        }
    }
}

