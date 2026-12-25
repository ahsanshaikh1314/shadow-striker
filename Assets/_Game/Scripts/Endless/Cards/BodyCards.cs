using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Level;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Body: useful whatever the build.

    public sealed class IronWill : Card
    {
        private const int Health = 50;

        public override string Text(int rank) => $"{Number($"+{Health}")} full health, and heals as much.";
        public override void Gained() => Run.Player.ApplyMaxHPDelta(Health, healDelta: true);
    }

    public sealed class SwiftSteps : Card
    {
        private static float More(int rank) => 0.12f * rank;

        public override string Text(int rank) => $"You run {Percent(More(rank))} faster.";
        public override void Apply(RunModifiers mods) => mods.MoveSpeedMultiplier += More(Rank);
    }

    public sealed class ThickSkin : Card
    {
        private static readonly float[] Less = { 0.15f, 0.27f, 0.36f };

        public override string Text(int rank) => $"You take {Percent(Less[rank - 1])} less damage.";
        public override void Apply(RunModifiers mods) => mods.DamageTaken *= 1f - Less[Rank - 1];
    }

    public sealed class BloodOath : Card
    {
        private static int Heal(int rank) => 4 + 5 * rank;

        public override string Text(int rank) => $"Every kill heals {Number(Heal(rank))}.";
        public override void Killed(GuardBase guard, bool ambush) => Run.Player.Heal(Heal(Rank));
    }

    public sealed class QuickFeet : Card
    {
        private static readonly float[] Sooner = { 0.25f, 0.42f, 0.55f };

        public override string Text(int rank) => $"Your dash is ready {Percent(Sooner[rank - 1])} sooner.";
        public override void Apply(RunModifiers mods) => mods.DashCooldown *= 1f - Sooner[Rank - 1];
    }

    public sealed class BladeDeflect : Card
    {
        private static readonly float[] Every = { 1f, 0.6f, 0.3f };

        private float _wait;

        public override string Text(int rank) => $"While you move, a shot that would hit you flies back at the shooter, once every {Seconds(Every[rank - 1])}.";
        public override void Tick(float deltaTime) => _wait -= deltaTime;

        public override bool Deflects()
        {
            if (_wait > 0f || !Run.Player.IsMoving) return false;
            _wait = Every[Rank - 1];
            return true;
        }
    }

    // Supers: the run begins with Shadow Dash. Taking one of these swaps it.

    public sealed class WhirlwindSuper : Card
    {
        public override string Text(int rank) => "Your super becomes a spin that cuts everyone within " + Number("3.5 m") + " for three strikes each.";
        public override void Apply(RunModifiers mods) => mods.Super = SuperType.Whirlwind;
    }

    public sealed class FlurrySuper : Card
    {
        public override string Text(int rank) => "Your super becomes a flurry: " + Number("four") + " guards within 7 m, five strikes each.";
        public override void Apply(RunModifiers mods) => mods.Super = SuperType.ShadowFlurry;
    }
}
