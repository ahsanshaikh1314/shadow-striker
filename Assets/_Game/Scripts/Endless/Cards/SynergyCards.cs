using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Cards that feed one another. Dash: more dashes, back sooner, each worth more. Chime: the stone as a weapon.
    // Grit: fight hurt and stay standing. The fusions at the end reward going all the way with two of them.

    // ------------------------------------------------------------------------------------ dash

    public sealed class SpareStep : Card
    {
        public override string Text(int rank) => $"{Number($"+{rank}")} dash charge{(rank > 1 ? "s" : string.Empty)}";
        public override void Apply(RunModifiers mods) => mods.ExtraDashes += Rank;
    }

    public sealed class Momentum : Card
    {
        private const int Most = 4;
        private const float Lasts = 5f;
        private static float Step(int rank) => 0.1f + 0.08f * rank;

        private int _stacks;
        private float _left;

        public bool Full => _stacks >= Most;

        public override string Text(int rank) => $"Each dash: +{Percent(Step(rank))} damage (max {Number(Most)} times)";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            _stacks = Mathf.Min(Most, _stacks + 1);
            _left = Lasts;
        }

        public override void Tick(float deltaTime)
        {
            if (_stacks == 0) return;
            _left -= deltaTime;
            if (_left <= 0f) _stacks = 0;
        }

        public override void Live(ref float speed, ref float strike) => strike += Step(Rank) * _stacks;
        public override int StatusKey => _stacks;
        public override string Status => $"MOMENTUM x{_stacks}";
    }

    public sealed class KillingStep : Card
    {
        private static readonly float[] Cut = { 0.4f, 0.7f, 1f };

        public override string Text(int rank) => $"Each kill recharges {Percent(Cut[rank - 1])} of your dash";
        public override void Killed(GuardBase guard, bool ambush) => Run.Dash.Shorten(1f - Cut[Rank - 1]);
    }

    // ------------------------------------------------------------------------------------ chime

    public sealed class Resonance : Card
    {
        private const float Reach = 4f;
        private static float Share(int rank) => 0.4f + 0.7f * rank;

        public override string Text(int rank) => $"Your chime blasts guards for {Percent(Share(rank))} damage";

        public override void Chimed(Vector3 point, float radius)
        {
            CharacterVfxHelper.SpawnSmokePuff(point + Vector3.up * 0.5f, new Color(0.5f, 0.86f, 1f, 1f), 14, Reach * 0.5f);
            Run.Blast(point, Reach, Share(Rank));
        }
    }

    public sealed class StormBell : Card
    {
        private const float Reach = 6f;
        private const float Share = 1.4f;

        public override string Text(int rank) => $"Your chime calls {Number(rank + 1)} lightning bolts";

        public override void Chimed(Vector3 point, float radius)
        {
            Run.Bolt(point, Share);
            List<GuardBase> near = Run.Near(point, Reach);
            for (int i = 0; i < near.Count && i < Rank; i++) Run.Bolt(near[i].transform.position, Share);
        }
    }

    // ------------------------------------------------------------------------------------ grit

    public sealed class LastStand : Card
    {
        internal const float Below = 0.45f;
        private static float More(int rank) => 0.2f + 0.4f * rank;

        public bool Holding => Run.Player.CurrentHP <= Run.Player.MaxHP * Below;

        public override string Text(int rank) => $"Below {Percent(Below)} health: +{Percent(More(rank))} damage";

        public override void Live(ref float speed, ref float strike)
        {
            if (Holding) strike += More(Rank);
        }

        public override int StatusKey => Holding ? 1 : 0;
        public override string Status => "LAST STAND";
    }

    public sealed class Thorns : Card
    {
        private const float Reach = 3.5f;
        private const float Again = 0.6f;
        private static float Share(int rank) => 0.5f + 0.8f * rank;

        private float _wait;

        public override string Text(int rank) => $"When hit, damage everyone near you ({Percent(Share(rank))})";
        public override void Tick(float deltaTime) => _wait -= deltaTime;

        public override void Struck()
        {
            if (_wait > 0f) return;
            _wait = Again;
            Vector3 here = Run.Player.transform.position;
            CharacterVfxHelper.SpawnSlashArc(here, Run.Player.transform.rotation, new Color(0.45f, 0.9f, 0.55f, 1f), Reach);
            Run.Blast(here, Reach, Share(Rank));
        }
    }

    public sealed class Bulwark : Card
    {
        private static int Shield(int rank) => 10 + 15 * rank;

        private int _shield;

        public override string Text(int rank) => $"{Number(Shield(rank))} shield in every room";
        public override void Gained() => _shield = Shield(Rank);
        public override void RoomEntered() => _shield = Shield(Rank);

        public override int Soak(int damage)
        {
            int taken = Mathf.Min(_shield, damage);
            _shield -= taken;
            return damage - taken;
        }

        public override int Kept => _shield;
        public override void Resume(int kept) => _shield = kept;
        public override int StatusKey => _shield;
        public override string Status => $"BULWARK {_shield}";
    }

    // ------------------------------------------------------------------------------------ one for each school

    public sealed class LuckyEdge : Card
    {
        private static float Chance(int rank) => 0.08f + 0.1f * rank;

        public override string Text(int rank) => $"{Percent(Chance(rank))} chance to deal {Number("x3")} damage";

        public override void Swinging(ref Blow blow)
        {
            if (Random.value < Chance(Rank)) blow.Power *= 3f;
        }
    }

    public sealed class GlassCannon : Card
    {
        public override string Text(int rank) => $"{Number("x2")} damage, but take {Percent(0.4f)} more";

        public override void Apply(RunModifiers mods)
        {
            mods.StrikeBonus += 1f;
            mods.DamageTaken *= 1.4f;
        }
    }

    public sealed class WindRunner : Card
    {
        private static float PerSpeed(int rank) => 1f + rank;

        public override string Text(int rank) => $"Each 1% extra speed adds {Number($"{PerSpeed(rank):0}%")} damage";

        public override void Live(ref float speed, ref float strike)
        {
            float faster = RunModifiers.Active.MoveSpeedMultiplier - 1f + RunModifiers.Active.LiveSpeed; // all of it, in any order of cards
            if (faster > 0f) strike += faster * PerSpeed(Rank);
        }
    }

    public sealed class Predator : Card
    {
        private const int Most = 8;
        private static float Step(int rank) => 0.06f + 0.06f * rank;

        private int _stacks;

        public override string Text(int rank) => $"+{Percent(Step(rank))} damage per ambush kill, until hit";

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (ambush) _stacks = Mathf.Min(Most, _stacks + 1);
        }

        public override int Soak(int damage)
        {
            _stacks = 0;
            return damage;
        }

        public override void Live(ref float speed, ref float strike) => strike += Step(Rank) * _stacks;
        public override int Kept => _stacks;
        public override void Resume(int kept) => _stacks = kept;
        public override int StatusKey => _stacks;
        public override string Status => $"PREDATOR x{_stacks}";
    }

    public sealed class Virulence : Card
    {
        private static float More(int rank) => 0.15f + 0.3f * rank;

        public override string Text(int rank) => $"+{Percent(More(rank))} damage to poisoned guards";

        public override void Swinging(ref Blow blow)
        {
            if (blow.Guard.IsPoisoned) blow.Power *= 1f + More(Rank);
        }
    }

    public sealed class LightningRod : Card
    {
        private const float Reach = 7f;
        private const float Again = 1.2f; // so that one bolt's kill cannot call the next for ever
        private static float Share(int rank) => 0.6f + 0.5f * rank;

        private float _wait;

        public override string Text(int rank) => $"Kills call lightning nearby ({Percent(Share(rank))} damage)";
        public override void Tick(float deltaTime) => _wait -= deltaTime;

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (_wait > 0f) return;
            List<GuardBase> near = Run.Near(guard.transform.position, Reach, guard);
            if (near.Count == 0) return;
            _wait = Again;
            Run.Bolt(near[0].transform.position, Share(Rank));
        }
    }

    public sealed class GraveWard : Card
    {
        private static float Lasts(int rank) => 1f + rank;

        public override string Text(int rank) => $"Kills leave a decoy for {Seconds(Lasts(rank))}";
        public override void Killed(GuardBase guard, bool ambush) => Run.Decoy(guard.transform.position, Lasts(Rank));
    }

    // ------------------------------------------------------------------------------------ fusions

    public sealed class StormDancer : Card
    {
        private const float Reach = 5f;
        private const float Share = 0.9f;

        public override string Text(int rank) => "Dashing zaps every guard nearby";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            foreach (GuardBase guard in Run.Near(to, Reach)) Run.Lightning.Arc(to, guard.transform.position);
            Run.Blast(to, Reach, Share);
        }
    }

    public sealed class BladeCyclone : Card
    {
        private const float Reach = 2.8f;
        private const float Share = 1.8f;

        public override string Text(int rank) => "At full Momentum, your dash ends in a spin";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            var momentum = Run.Find<Momentum>();
            if (momentum == null || !momentum.Full) return;
            Quaternion facing = Run.Player.transform.rotation;
            Color edge = new Color(0.1f, 1f, 0.86f, 1f);
            CharacterVfxHelper.SpawnSlashArc(to, facing, edge, Reach, CharacterVfxHelper.PlayerBlade);
            CharacterVfxHelper.SpawnSlashArc(to, facing * Quaternion.Euler(0f, 180f, 0f), edge, Reach, CharacterVfxHelper.PlayerBlade);
            int damage = RunModifiers.Active.StrikeDamage(Share, false);
            using var tag = DamageTag.As("CYCLONE");
            foreach (GuardBase guard in Run.Near(to, Reach)) guard.Jolt(damage, to, Loadout.JoltSeconds);
        }
    }

    public sealed class VenomTrail : Card
    {
        private const float Share = 1.6f;
        private const float Stays = 4f;

        public override string Text(int rank) => "Your dash leaves poison at both ends";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            int dose = RunModifiers.Active.StrikeDamage(Share, false);
            foreach (Vector3 at in new[] { from, to }) Run.Patch(at, 1.8f, Stays, spikes: false, g => g.Poison(dose, EnvenomedEdge.Lasts));
        }
    }

    public sealed class WarBell : Card
    {
        private const int Every = 2;

        private int _kills;

        public override string Text(int rank) => $"Every {Number(Every)}nd kill gives you a chime";

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (++_kills < Every) return;
            _kills = 0;
            Run.Player.GetComponent<PlayerAbilities>()?.AddCharge();
        }
    }

    public sealed class Undying : Card
    {
        private const int Heal = 14;

        public override string Text(int rank) => $"Below {Percent(LastStand.Below)} health, kills heal {Number(Heal)}";

        public override void Killed(GuardBase guard, bool ambush)
        {
            var stand = Run.Find<LastStand>();
            if (stand != null && stand.Holding) Run.Player.Heal(Heal);
        }
    }
}
