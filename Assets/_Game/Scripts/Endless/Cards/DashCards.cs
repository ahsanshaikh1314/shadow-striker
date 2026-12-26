using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Dash forms: only a shrine gives one, and only one is held at a time.

    public sealed class SmokeStep : Card
    {
        public override string Text(int rank) => "Your dash leaves hiding smoke";
        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed) => Run.Smoke(from, 4f);
    }

    public sealed class BladeStep : Card
    {
        private const float Share = 1.3f;

        public override string Text(int rank) => "Your dash cuts guards you pass through";

        public override void Dashed(Vector3 from, Vector3 to, IReadOnlyList<GuardBase> passed)
        {
            int damage = RunModifiers.Active.StrikeDamage(Share, false);
            using var tag = DamageTag.As("BLADE STEP");
            foreach (GuardBase guard in passed)
            {
                if (guard.CurrentState != GuardState.Dead) guard.Jolt(damage, from, Loadout.JoltSeconds);
            }
        }
    }

    public sealed class TwinStep : Card
    {
        public override string Text(int rank) => $"{Number("+1")} dash charge";
        public override void Apply(RunModifiers mods) => mods.ExtraDashes += 1;
    }

    public sealed class PhaseStep : Card
    {
        public override string Text(int rank) => "Dash through inner walls and glass";
        public override void Apply(RunModifiers mods) => mods.PhaseDash = true;
    }
}
