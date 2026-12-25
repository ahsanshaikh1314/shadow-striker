using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Fusions: offered once both of their cards are held.

    public sealed class BloodFog : Card
    {
        private const float Share = 1.5f;

        public override string Text(int rank) => "Your smoke is poisonous.";

        public override void Killed(GuardBase guard, bool ambush)
        {
            var shroud = Run.Find<SmokeShroud>();
            if (shroud == null) return;
            int dose = RunModifiers.Active.StrikeDamage(Share, false);
            Run.Patch(Run.Player.transform.position, 2f, 2.5f + 1.5f * shroud.Rank, spikes: false, g => g.Poison(dose, EnvenomedEdge.Lasts));
        }
    }

    public sealed class GhostLightning : Card
    {
        private const float Radius = 4f;
        private const float Share = 2f;

        private bool _was;

        public override string Text(int rank) => $"As you reappear from Vanish, lightning strikes everyone within {Number("4 m")} for {Percent(Share)} of a strike.";

        public override void Tick(float deltaTime)
        {
            var vanish = Run.Find<Vanish>();
            bool now = vanish != null && vanish.StatusKey != 0;
            if (_was && !now)
            {
                Vector3 here = Run.Player.transform.position;
                foreach (GuardBase guard in Run.Near(here, Radius)) Run.Lightning.Arc(here, guard.transform.position);
                Run.Blast(here, Radius, Share);
            }
            _was = now;
        }

        public override void Drop() => _was = false;
    }

    public sealed class MirrorCounter : Card
    {
        public override string Text(int rank) => "A guard that goes for your afterimage is countered for triple.";
        public override void Apply(RunModifiers mods) => mods.MirrorCounter = true;
    }

    public sealed class RollingThunder : Card
    {
        private const float Window = 4f;
        private const float Left = 0.55f;

        private float _left;

        public override string Text(int rank) => $"Each strike within {Seconds(Window)} of the last brings your dash back sooner.";

        public override void Landed(in Blow blow)
        {
            if (_left > 0f) Run.Dash.Shorten(Left);
            _left = Window;
        }

        public override void Tick(float deltaTime) => _left -= deltaTime;
    }

    public sealed class PlagueCrow : Card
    {
        private const float Reach = 12f;

        public override string Text(int rank) => "Killing the guard the crow has marked poisons everyone in the room.";

        public override void Killed(GuardBase guard, bool ambush)
        {
            var crow = Run.Find<Crow>();
            if (crow == null || crow.Marked != guard) return;
            int dose = RunModifiers.Active.StrikeDamage(2f, false);
            foreach (GuardBase other in GuardBase.All)
            {
                if ((other.transform.position - guard.transform.position).sqrMagnitude <= Reach * Reach) other.Poison(dose, EnvenomedEdge.Lasts);
            }
            CharacterVfxHelper.SpawnSmokePuff(guard.transform.position + Vector3.up, new Color(0.6f, 0.95f, 0.25f, 1f), 20, 2.5f);
        }
    }

    public sealed class RedHarvest : Card
    {
        private const int Heal = 6;
        private const int MostShield = 60;

        private int _shield;

        public override string Text(int rank) => $"Every hit heals {Number(Heal)}. Healing you have no room for becomes a shield, up to {Number(MostShield)}.";

        public override void Landed(in Blow blow)
        {
            int room = Run.Player.MaxHP - Run.Player.CurrentHP;
            if (room > 0) Run.Player.Heal(Mathf.Min(Heal, room));
            _shield = Mathf.Min(MostShield, _shield + Mathf.Max(0, Heal - room));
        }

        public override int Soak(int damage)
        {
            int taken = Mathf.Min(_shield, damage);
            _shield -= taken;
            return damage - taken;
        }

        public override void Drop() => _shield = 0;
        public override int StatusKey => _shield;
        public override string Status => $"SHIELD {_shield}";
    }
}
