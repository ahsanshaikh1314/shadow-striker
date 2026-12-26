using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Venom: let it work.

    public sealed class EnvenomedEdge : Card
    {
        public const float Lasts = 4f;
        private static float Share(int rank) => 0.5f + 0.5f * rank;

        public override string Text(int rank) => $"Strikes poison for {Percent(Share(rank))} extra damage";

        public override void Landed(in Blow blow) => blow.Guard.Poison(Mathf.RoundToInt(blow.Damage * Share(Rank)), Lasts);
    }

    public sealed class Caltrops : Card
    {
        private const float Slow = 0.6f;
        private const float SlowSeconds = 2.5f;
        private const float Share = 0.9f;
        private const float Stays = 6f;
        private static readonly float[] Every = { 2.5f, 2f, 1.5f };

        private float _wait;

        public override string Text(int rank) => $"Drop slowing spikes every {Seconds(Every[rank - 1])}";

        public override void Tick(float deltaTime)
        {
            _wait -= deltaTime;
            if (_wait > 0f || !Run.Player.IsMoving) return;
            _wait = Every[Rank - 1];
            int dose = RunModifiers.Active.StrikeDamage(Share, false);
            Run.Patch(Run.Player.transform.position, 0.9f, Stays, spikes: true, guard =>
            {
                guard.Slow(Slow, SlowSeconds);
                guard.Poison(dose, EnvenomedEdge.Lasts);
            });
        }
    }

    public sealed class Paralytic : Card
    {
        private static readonly float[] Slower = { 0.35f, 0.5f, 0.65f };

        public override string Text(int rank) => $"Poisoned guards are {Percent(Slower[rank - 1])} slower";
        public override void Apply(RunModifiers mods) => mods.PoisonSlow = Slower[Rank - 1];
    }

    public sealed class Plague : Card
    {
        private static float Reach(int rank) => 2.5f + 0.5f * rank;

        public override string Text(int rank) => $"Poisoned kills spread poison within {Number($"{Reach(rank):0.#} m")}";

        public override void Killed(GuardBase guard, bool ambush)
        {
            if (!guard.IsPoisoned && !guard.HurtByPoison) return; // the last drop of a dose counts too
            CharacterVfxHelper.SpawnSmokePuff(guard.transform.position + Vector3.up, new Color(0.6f, 0.95f, 0.25f, 1f), 14, Reach(Rank) * 0.6f);
            foreach (GuardBase other in Run.Near(guard.transform.position, Reach(Rank), guard)) other.Poison(guard.PoisonDose, EnvenomedEdge.Lasts);
        }
    }

    public sealed class ToxicChime : Card
    {
        private const float Share = 2.2f;
        private const float Radius = 3f;
        private const float Stays = 4f;

        public override string Text(int rank) => "Your chime leaves a poison cloud";

        public override void Chimed(Vector3 point, float radius)
        {
            int dose = RunModifiers.Active.StrikeDamage(Share, false);
            Run.Patch(point, Radius, Stays, spikes: false, guard => guard.Poison(dose, EnvenomedEdge.Lasts));
            CharacterVfxHelper.SpawnSmokePuff(point + Vector3.up * 0.5f, new Color(0.6f, 0.95f, 0.25f, 1f), 16, Radius * 0.7f);
        }
    }

    /// <summary>Venom's mastery.</summary>
    public sealed class BlackLotus : Card
    {
        public override string Text(int rank) => $"{Number("x3")} poison damage to unaware guards";
        public override void Apply(RunModifiers mods) => mods.PoisonOnUnaware = 3f;
    }
}
