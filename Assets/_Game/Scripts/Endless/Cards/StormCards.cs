using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Storm: turn what hunts you on your enemies.

    public sealed class StaticBlade : Card
    {
        private const float Share = 0.6f;
        private const float Reach = 5f;

        public override string Text(int rank) => $"Strikes zap {Number(rank + 1)} more guards";

        public override void Landed(in Blow blow)
        {
            Vector3 from = blow.Guard.transform.position;
            List<GuardBase> near = Run.Near(from, Reach, blow.Guard);
            int damage = Mathf.RoundToInt(blow.Damage * Share);
            for (int i = 0; i < near.Count && i <= Rank; i++)
            {
                Run.Lightning.Arc(from, near[i].transform.position);
                using (DamageTag.As("STATIC")) near[i].Jolt(damage, Run.Player.transform.position, Loadout.JoltSeconds);
            }
        }
    }

    public sealed class EyeOfTheStorm : Card
    {
        private const float Reach = 5f;
        private const float Speed = 0.15f;
        private static readonly float[] Strike = { 0.4f, 0.7f, 1f };

        private bool Inside => Run.Storm.Distance <= Reach;

        public override string Text(int rank) => $"Near the storm: +{Percent(Strike[rank - 1])} damage, move faster";

        public override void Live(ref float speed, ref float strike)
        {
            if (!Inside) return;
            speed += Speed;
            strike += Strike[Rank - 1];
        }

        public override int StatusKey => Inside ? 1 : 0;
        public override string Status => $"STORM RAGE  +{Mathf.RoundToInt(Strike[Rank - 1] * 100f)}%";
    }

    public sealed class StormLeech : Card
    {
        private static int Push(int rank) => 2 + 2 * rank;
        private static int Heal(int rank) => 2 + 4 * rank;

        public override string Text(int rank) => $"Kills heal {Number(Heal(rank))} and push the storm back {Number($"{Push(rank)} m")}";

        public override void Killed(GuardBase guard, bool ambush)
        {
            Run.Storm.PushBack(Push(Rank));
            Run.Player.Heal(Heal(Rank));
        }
    }

    public sealed class ThunderStep : Card
    {
        private static float Share(int rank) => 0.8f + 0.7f * rank;

        public override string Text(int rank) => $"Dashing calls lightning ({Percent(Share(rank))} damage)";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            Run.Bolt(from, Share(Rank));
            Run.Bolt(to, Share(Rank));
        }
    }

    public sealed class Conductor : Card
    {
        private const float Share = 2.5f;

        public override string Text(int rank) => "Lightning strikes guards and spares you";
        public override void Apply(RunModifiers mods) => mods.BoltsSparePlayer = true;
        public override void StormBolt(Vector3 at) => Run.Blast(at, Loadout.BoltRadius, Share);
    }

    /// <summary>Storm's mastery.</summary>
    public sealed class BlackSky : Card
    {
        private const float Every = 4f;
        private const float Reach = 9f;
        private const float Share = 3.5f;

        private float _wait = Every;

        public override string Text(int rank) => $"Lightning hits the toughest guard every {Seconds(Every)}";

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
