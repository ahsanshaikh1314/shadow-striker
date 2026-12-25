using System;
using UnityEngine;

namespace ShadowStrike.Core
{
    public enum BuffEffectType
    {
        None = 0,
        ChainBlink = 1,
        SmokeShroud = 2,
        BladeDeflect = 3,
        ShadowSurge = 4,
        StormLeech = 5,
        EmpStep = 6
    }

    public sealed class RunModifiers
    {
        public static RunModifiers Active { get; private set; } = new RunModifiers();

        // Mode toggles (all false by default for the 10-level campaign)
        public bool IsEndlessMode;

        // Player modifiers
        public float MoveSpeedMultiplier = 1f;
        public float TempSpeedBonus = 0f;
        public float HitInvincibilityBonus = 0f;

        // Stealth / Combat modifiers
        public float KillRangeBonus = 0f;
        public float BackArcDotBonus = 0f;
        public float KillWindUpMultiplier = 1f;
        public float VisionRangeMultiplier = 1f;
        public float SentinelFillRateMultiplier = 1f;

        // Progression & Storm modifiers
        public float XpMultiplier = 1f;
        public float BonusStormStall = 0f;
        public float StormPushbackOnKill = 0f;

        // Growth in endless mode. The campaign counts hits instead and enemies do their written damage.
        public const float BaseStrike = 100f;
        public const float BaseAmbush = 2f;
        public float StrikeBonus = 0f;                 // from levels and cards, added together
        public float AmbushMultiplier = BaseAmbush;    // against a guard that has not noticed the player
        public int HealOnKill = 0;
        public float EnemyDamageMultiplier = 1f;       // set for the room the player is in

        /// <summary>What a strike takes off a guard: hits in the campaign, health points in endless mode.</summary>
        public int StrikeDamage(int hits, bool ambush) => !IsEndlessMode
            ? hits
            : Mathf.Max(1, Mathf.RoundToInt(BaseStrike * (1f + StrikeBonus) * (ambush ? AmbushMultiplier : 1f) * hits));

        // Difficulty tier scaling (applied to Endless guards at runtime)
        public float GuardPatrolSpeedMultiplier = 1f;
        public float GuardFireIntervalMultiplier = 1f;

        // Special buff ranks & values (indexed by (int)BuffEffectType)
        private readonly int[] _effectStacks = new int[7];
        private readonly float[] _effectValues = new float[7];

        // Callbacks hooked by ShadowStrike.Endless without Core referencing Endless
        public static Func<Vector3, Vector3, bool> TryConsumeBladeDeflect;

        public float EffectiveMoveSpeedMultiplier => Mathf.Max(0.5f, MoveSpeedMultiplier + TempSpeedBonus);

        public int GetEffectStacks(BuffEffectType type) => _effectStacks[(int)type];
        public float GetEffectValue(BuffEffectType type) => _effectValues[(int)type];

        public void SetEffect(BuffEffectType type, int stacks, float totalValue)
        {
            int idx = (int)type;
            _effectStacks[idx] = Mathf.Max(0, stacks);
            _effectValues[idx] = totalValue;
        }

        public void ResetToNeutral()
        {
            IsEndlessMode = false;

            MoveSpeedMultiplier = 1f;
            TempSpeedBonus = 0f;
            HitInvincibilityBonus = 0f;

            KillRangeBonus = 0f;
            BackArcDotBonus = 0f;
            KillWindUpMultiplier = 1f;
            VisionRangeMultiplier = 1f;
            SentinelFillRateMultiplier = 1f;

            XpMultiplier = 1f;
            BonusStormStall = 0f;
            StormPushbackOnKill = 0f;

            StrikeBonus = 0f;
            AmbushMultiplier = BaseAmbush;
            HealOnKill = 0;
            EnemyDamageMultiplier = 1f;

            GuardPatrolSpeedMultiplier = 1f;
            GuardFireIntervalMultiplier = 1f;

            Array.Clear(_effectStacks, 0, _effectStacks.Length);
            Array.Clear(_effectValues, 0, _effectValues.Length);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Active = new RunModifiers();
            TryConsumeBladeDeflect = null;
        }
    }
}

