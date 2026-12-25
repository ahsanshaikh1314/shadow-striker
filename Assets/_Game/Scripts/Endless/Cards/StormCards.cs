using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Storm: turn what hunts you on your enemies.

    public sealed class StaticBlade : Card
    {
        private const float Share = 0.35f;
        private const float Reach = 5f;

        public override string Text(int rank) =>
            $"Strikes arc to {Number(rank)} more {(rank == 1 ? "guard" : "guards")} nearby for {Percent(Share)}.";

        public override void Landed(in Blow blow)
        {
            Vector3 from = blow.Guard.transform.position;
            List<GuardBase> near = Run.Near(from, Reach, blow.Guard);
            int damage = Mathf.RoundToInt(blow.Damage * Share);
            for (int i = 0; i < near.Count && i < Rank; i++)
            {
                Run.Lightning.Arc(from, near[i].transform.position);
                using (DamageTag.As("STATIC")) near[i].Jolt(damage, Run.Player.transform.position, Loadout.JoltSeconds);
            }
        }
    }

    public sealed class EyeOfTheStorm : Card
    {
        private const float Reach = 5f;
        private const float Speed = 0.1f;
        private static readonly float[] Strike = { 0.2f, 0.35f, 0.5f };

        private bool Inside => Run.Storm.Distance <= Reach;

        public override string Text(int rank) =>
            $"Within {Number("5 m")} of the storm you do {Percent(Strike[rank - 1])} more damage and run {Percent(Speed)} faster.";

        public override void Live(ref float speed, ref float strike)
        {
            if (!Inside) return;
            speed += Speed;
            strike += Strike[Rank - 1];
        }

        public override int StatusKey => Inside ? 1 : 0;
        public override string Status => $"EYE OF THE STORM  +{Mathf.RoundToInt(Strike[Rank - 1] * 100f)}%";
    }

    public sealed class StormLeech : Card
    {
        private static int Push(int rank) => 1 + rank;
        private static int Heal(int rank) => 1 + 2 * rank;

        public override string Text(int rank) => $"Kills push the storm {Number($"{Push(rank)} m")} further back and heal {Number(Heal(rank))}.";

        public override void Killed(GuardBase guard, bool ambush)
        {
            Run.Storm.PushBack(Push(Rank));
            Run.Player.Heal(Heal(Rank));
        }
    }

    public sealed class ThunderStep : Card
    {
        private static float Share(int rank) => 0.4f + 0.4f * rank;

        public override string Text(int rank) => $"A dash calls lightning where it starts and where it ends, for {Percent(Share(rank))} of a strike.";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            Run.Bolt(from, Share(Rank));
            Run.Bolt(to, Share(Rank));
        }
    }

    public sealed class Conductor : Card
    {
        private const float Share = 1.5f;

        public override string Text(int rank) => $"The storm's lightning spares you and strikes guards for {Percent(Share)} of a strike.";
        public override void Apply(RunModifiers mods) => mods.BoltsSparePlayer = true;
        public override void StormBolt(Vector3 at) => Run.Blast(at, Loadout.BoltRadius, Share);
    }

    /// <summary>Storm's mastery.</summary>
    public sealed class BlackSky : Card
    {
        private const float Every = 5f;
        private const float Reach = 8f;
        private const float Share = 2f;

        private float _wait = Every;

        public override string Text(int rank) =>
            $"Every {Seconds(Every)} lightning strikes the toughest guard in sight within {Number("8 m")} for {Percent(Share)} of a strike.";

        public override void Tick(float deltaTime)
        {
            _wait -= deltaTime;
            if (_wait > 0f) return;
            GuardBase toughest = null;
            foreach (GuardBase guard in Run.Near(Run.Player.transform.position, Reach))
            {
                if (toughest == null || guard.HitsLeft > toughest.HitsLeft) toughest = guard;
            }
            if (toughest == null)
            {
                _wait = 0.25f; // it keeps until there is someone to strike
                return;
            }
            _wait = Every;
            Run.Bolt(toughest.transform.position, Share);
        }
    }
}
