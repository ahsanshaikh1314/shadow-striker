using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Spirit: never alone.

    public sealed class AfterimageCard : Card
    {
        private static float Lasts(int rank) => 1.5f + 1.5f * rank;

        public override string Text(int rank) => $"Dashing leaves a decoy for {Seconds(Lasts(rank))}";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed) => Run.Decoy(from, Lasts(Rank));
    }

    public sealed class EchoChime : Card
    {
        private static readonly float[] Every = { 14f, 10f, 6f };

        private float _clock;

        public override string Text(int rank) => $"Gain a chime every {Seconds(Every[rank - 1])}";

        public override void Tick(float deltaTime)
        {
            _clock += deltaTime;
            if (_clock < Every[Rank - 1]) return;
            _clock = 0f;
            Run.Player.GetComponent<PlayerAbilities>()?.AddCharge();
        }
    }

    public sealed class ShadowTwin : Card
    {
        private const float Reach = 6f;
        private static float Share(int rank) => 0.5f + 0.25f * rank;

        public override string Text(int rank) => $"A shadow hits a 2nd guard for {Percent(Share(rank))} damage";

        public override void Landed(in Blow blow)
        {
            List<GuardBase> near = Run.Near(Run.Player.transform.position, Reach, blow.Guard);
            if (near.Count == 0) return;
            Vector3 at = near[0].transform.position;
            CharacterVfxHelper.SpawnSmokePuff(at + Vector3.up, new Color(0.75f, 0.6f, 1f, 1f), 8, 0.5f);
            CharacterVfxHelper.SpawnSlashArc(at, Quaternion.LookRotation(at - Run.Player.transform.position), new Color(0.75f, 0.6f, 1f, 1f), 1.4f);
            using var tag = DamageTag.As("SHADOW TWIN");
            near[0].Jolt(Mathf.RoundToInt(blow.Damage * Share(Rank)), Run.Player.transform.position, Loadout.JoltSeconds);
        }
    }

    public sealed class Crow : Card
    {
        private const float Reach = 10f;
        private const float Look = 0.25f;
        private static float More(int rank) => 0.2f + 0.3f * rank;

        private float _wait;

        /// <summary>The guard the crow is over.</summary>
        public GuardBase Marked { get; private set; }

        public override string Text(int rank) => $"A crow marks a guard: +{Percent(More(rank))} damage to it";

        public override void Tick(float deltaTime)
        {
            // While the killing blow lands the mark stays put, so that the kill still counts as the crow's.
            if (Marked != null && Marked.CurrentState != GuardState.Dead && Marked.IsKilledOrDying)
            {
                Run.Mark(Marked);
                return;
            }
            _wait -= deltaTime;
            if (_wait <= 0f)
            {
                _wait = Look;
                Marked = null;
                foreach (GuardBase guard in Run.Near(Run.Player.transform.position, Reach))
                {
                    if (Marked == null || Danger(guard) > Danger(Marked)) Marked = guard;
                }
            }
            if (Marked != null && (Marked.CurrentState == GuardState.Dead || !Marked.isActiveAndEnabled)) Marked = null;
            Run.Mark(Marked);
        }

        private static int Danger(GuardBase guard) => guard.HitsLeft + (guard.IsBoss ? 1000000 : guard.IsElite ? 100000 : 0);

        public override void Swinging(ref Blow blow)
        {
            if (blow.Guard == Marked) blow.Power *= 1f + More(Rank);
        }

        public override void Drop()
        {
            Marked = null;
            Run.Mark(null);
        }
    }

    public sealed class SoulHarvest : Card
    {
        private const int Every = 5;

        private int _kills;

        public override string Text(int rank) => $"Every {Number(Every)}th kill fills your super";

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (++_kills < Every) return;
            _kills = 0;
            Run.Player.GetComponent<PlayerAbilities>()?.FillMeter();
        }

        public override int Kept => _kills;
        public override void Resume(int kept) => _kills = kept;
        public override int StatusKey => _kills + 1;
        public override string Status => $"SOULS {_kills}/{Every}";
    }

    /// <summary>Spirit's mastery.</summary>
    public sealed class Procession : Card
    {
        public override string Text(int rank) => "Your decoys lure and attack guards";
        public override void Apply(RunModifiers mods) => mods.DecoysStrike = true;
    }
}
