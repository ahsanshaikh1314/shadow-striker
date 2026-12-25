using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Blade: win the open fight.

    public sealed class KeenEdge : Card
    {
        private static float More(int rank) => 0.2f * rank;

        public override string Text(int rank) => $"Every strike does {Percent(More(rank))} more damage.";
        public override void Apply(RunModifiers mods) => mods.StrikeBonus += More(Rank);
    }

    public sealed class Flow : Card
    {
        private const float Step = 0.1f;
        private const float Window = 4f;
        private static readonly int[] Most = { 5, 8, 12 };

        private int _hits;
        private float _left;

        public override string Text(int rank) =>
            $"Each hit within {Seconds(Window)} of the last adds {Percent(Step)} damage, up to {Number(Most[rank - 1])} hits.";

        public override void Landed(in Blow blow)
        {
            _hits = Mathf.Min(_hits + 1, Most[Rank - 1]);
            _left = Window;
        }

        public override void Tick(float deltaTime)
        {
            if (_hits == 0) return;
            _left -= deltaTime;
            if (_left <= 0f) _hits = 0;
        }

        public override void Live(ref float speed, ref float strike) => strike += Step * _hits;

        public override int StatusKey => _hits;
        public override string Status => $"FLOW x{_hits}  +{Mathf.RoundToInt(Step * _hits * 100f)}%";
    }

    public sealed class Cleave : Card
    {
        private const float Share = 0.6f;
        private static float Reach(int rank) => 1.2f + 0.6f * rank;

        public override string Text(int rank) => $"Strikes also cut everyone within {Number($"{Reach(rank):0.#} m")} of you for {Percent(Share)}.";

        public override void Landed(in Blow blow)
        {
            Vector3 here = Run.Player.transform.position;
            List<GuardBase> near = Run.Near(here, Reach(Rank), blow.Guard);
            if (near.Count == 0) return;
            CharacterVfxHelper.SpawnSlashArc(here, Run.Player.transform.rotation * Quaternion.Euler(0f, 180f, 0f), new Color(1f, 0.45f, 0.3f, 0.9f), Reach(Rank));
            int damage = Mathf.RoundToInt(blow.Damage * Share);
            using var tag = DamageTag.As("CLEAVE");
            foreach (GuardBase guard in near) guard.Jolt(damage, here, Loadout.JoltSeconds);
        }
    }

    public sealed class Relentless : Card
    {
        public override string Text(int rank) =>
            $"A guard that survives is not thrown clear. It reels, open to {Number(rank)} more {(rank == 1 ? "strike" : "strikes")} from any side.";
        public override void Apply(RunModifiers mods) => mods.ExtraStrikes = Rank;
    }

    public sealed class Counter : Card
    {
        private const float Window = 2.5f;
        private const float Power = 2f;

        private float _left;

        public override string Text(int rank) =>
            $"For {Seconds(Window)} after a dash, your next strike works from the front too and does {Number("double")} damage.";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed) => _left = Window;
        public override void Tick(float deltaTime) => _left = Mathf.Max(0f, _left - deltaTime);
        public override bool OpensAnySide(GuardBase guard) => _left > 0f;

        public override void Swinging(ref Blow blow)
        {
            if (_left <= 0f) return;
            _left = 0f;
            blow.Power *= Power;
        }

        public override int StatusKey => _left > 0f ? 1 : 0;
        public override string Status => "COUNTER READY";
    }

    /// <summary>Blade's mastery.</summary>
    public sealed class Executioner : Card
    {
        private const float Share = 0.35f;

        public override string Text(int rank) => $"Any hit that leaves a guard under {Percent(Share)} health kills it. Kills ready your dash.";
        public override void Apply(RunModifiers mods) => mods.ExecuteShare = Share;
        public override void Killed(GuardBase guard, bool ambush) => Run.Dash.Refresh();
    }
}
