using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Core
{
    public enum SuperType { ShadowDash, Whirlwind, ShadowFlurry }

    /// <summary>
    /// Everything a run changes about the rules: how the player and the enemies have grown, and what the blade
    /// does. Neutral in the tutorial and the menu.
    /// </summary>
    public sealed class RunModifiers
    {
        public const float BaseStrike = 100f;
        public const float BaseAmbush = 2f;

        public static RunModifiers Active { get; private set; } = new RunModifiers();

        public bool IsEndlessMode;

        // The player
        public float MoveSpeedMultiplier;
        public float LiveSpeed;         // comes and goes: fever, or a card near the storm
        public float DamageTaken;
        public float DashCooldown;
        public SuperType Super;         // cards change it

        // The blade. The tutorial counts hits instead of damage.
        public IBlade Blade;            // the weapon and cards; null outside a run
        public float WeaponDamage;
        public float StrikeBonus;       // from levels and cards, added together
        public float LiveStrike;        // comes and goes with some cards
        public float AmbushMultiplier;  // against a guard that has not noticed the player
        public float KillRangeBonus;
        public bool AnySide;            // strikes land from the front as well as from behind
        public float KillWindUpMultiplier;
        public float RecoveryMultiplier; // how long a guard that survives cannot be hurt again
        public int ExtraStrikes;        // blows a surviving guard takes on the spot before it is thrown clear
        public float ExecuteShare;      // any hit that leaves a guard with less than this share of its health kills it
        public bool BoltsSparePlayer;
        public float PoisonSlow;        // how much slower a poisoned guard acts
        public float PoisonOnUnaware;   // poison on a guard that has not noticed anyone
        public bool DecoysStrike;       // afterimages cut back, and draw every guard
        public bool MirrorCounter;      // whoever goes for an afterimage is struck
        public bool PhaseDash;          // the dash passes inner walls and glass
        public int ExtraChoices;        // more cards to choose from
        public int ExtraDashes;         // dashes held in store beyond the first

        // What guards notice
        public float VisionRangeMultiplier;
        public float SentinelFillRateMultiplier;

        // The enemy, for the zone or the room the player is in
        public float EnemyDamageMultiplier;
        public float GuardPatrolSpeedMultiplier;
        public float GuardFireIntervalMultiplier;

        // What endless mode's Nightmare adds on top, rank by rank
        public int ExtraShots;          // bullets or arrows in a volley
        public int ExtraBombs;          // bombs in a throw
        public int ExtraLunges;         // dashes chained one after another
        public float ProjectileSpeedMultiplier;
        public float WindUpMultiplier;  // how long a shooter takes to aim

        private RunModifiers() => ResetToNeutral();

        public float EffectiveMoveSpeedMultiplier => Mathf.Max(0.5f, MoveSpeedMultiplier + LiveSpeed);

        /// <summary>What a strike takes off a guard: health points in a run, hits in the tutorial.</summary>
        public int StrikeDamage(float hits, bool ambush) => !IsEndlessMode
            ? Mathf.RoundToInt(hits)
            : Mathf.Max(1, Mathf.RoundToInt(BaseStrike * WeaponDamage * (1f + StrikeBonus + LiveStrike) * (ambush ? AmbushMultiplier : 1f) * hits));

        /// <summary>Undoes everything the player has grown, ready for it to be added up afresh.</summary>
        public void ResetGrowth()
        {
            MoveSpeedMultiplier = 1f;
            DamageTaken = 1f;
            DashCooldown = 1f;
            Super = SuperType.ShadowDash;

            WeaponDamage = 1f;
            StrikeBonus = 0f;
            AmbushMultiplier = BaseAmbush;
            KillRangeBonus = 0f;
            KillWindUpMultiplier = 1f;
            RecoveryMultiplier = 1f;
            ExtraStrikes = 0;
            ExecuteShare = 0f;
            BoltsSparePlayer = false;
            PoisonSlow = 0f;
            PoisonOnUnaware = 1f;
            DecoysStrike = false;
            MirrorCounter = false;
            PhaseDash = false;
            ExtraChoices = 0;
            ExtraDashes = 0;

            VisionRangeMultiplier = 1f;
            SentinelFillRateMultiplier = 1f;
        }

        public void ResetToNeutral()
        {
            ResetGrowth();
            IsEndlessMode = false;
            AnySide = false;
            Blade = null;
            LiveSpeed = 0f;
            LiveStrike = 0f;
            EnemyDamageMultiplier = 1f;
            GuardPatrolSpeedMultiplier = 1f;
            GuardFireIntervalMultiplier = 1f;
            ExtraShots = ExtraBombs = ExtraLunges = 0;
            ProjectileSpeedMultiplier = 1f;
            WindUpMultiplier = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Active = new RunModifiers();
    }
}
