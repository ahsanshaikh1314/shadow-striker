using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    // Relics: spoils of a boss. One rank each, and never dealt with the ordinary cards.

    public sealed class ShogunsCrest : Card
    {
        private bool _ready;

        public override string Text(int rank) => "Block the first hit in each room";
        public override void Gained() => _ready = true;
        public override void RoomEntered() => _ready = true;

        public override int Soak(int damage)
        {
            if (!_ready) return damage;
            _ready = false;
            CharacterVfxHelper.SpawnSmokePuff(Run.Player.transform.position, new Color(1f, 0.8f, 0.3f, 1f), 10, 0.7f);
            return 0;
        }

        public override int StatusKey => _ready ? 1 : 0;
        public override string Status => "CREST READY";
    }

    public sealed class TwinMoons : Card
    {
        private const float Share = 0.8f;
        private const float Later = 0.12f; // long enough to see two cuts

        private readonly List<(GuardBase guard, int damage, float wait)> _second = new List<(GuardBase, int, float)>();

        public override string Text(int rank) => "Every strike lands twice";

        public override void Landed(in Blow blow) => _second.Add((blow.Guard, Mathf.RoundToInt(blow.Damage * Share), Later));

        public override void Tick(float deltaTime)
        {
            for (int i = _second.Count - 1; i >= 0; i--)
            {
                (GuardBase guard, int damage, float wait) = _second[i];
                if (wait - deltaTime > 0f)
                {
                    _second[i] = (guard, damage, wait - deltaTime);
                    continue;
                }
                _second.RemoveAt(i);
                if (guard != null && guard.isActiveAndEnabled)
                {
                    using (DamageTag.As("TWIN MOONS")) guard.Sap(damage, Run.Player.transform.position);
                }
            }
        }

        public override void Drop() => _second.Clear();
    }

    public sealed class CrackedBell : Card
    {
        private const float Seconds_ = 3.5f; // bosses are held for less (BossGuard)

        public override string Text(int rank) => $"Your chime stuns guards for {Seconds(Seconds_)}, bosses briefly";

        public override void Chimed(Vector3 point, float radius)
        {
            foreach (GuardBase guard in GuardBase.All)
            {
                if ((guard.transform.position - point).sqrMagnitude <= radius * radius) guard.Daze(Seconds_);
            }
        }
    }

    public sealed class Hourglass : Card
    {
        private const float Wait = 10f;

        public override string Text(int rank) => $"The storm pauses {Seconds(Wait)} in every room";
        public override void RoomEntered() => Run.Storm.Hold(Wait);
    }

    public sealed class PuppetHeart : Card
    {
        private const float PushBack = 12f;

        private int _zone;
        private bool _used;

        public override string Text(int rank) => "Survive a killing blow once per zone";
        public override void Gained() => _zone = Run.Zone;
        public override int Kept => _used ? 1 : 0;

        public override void Resume(int kept)
        {
            _zone = Run.Zone;
            _used = kept != 0;
        }

        public override void RoomEntered()
        {
            if (Run.Zone == _zone) return;
            _zone = Run.Zone;
            _used = false;
        }

        public override bool Rescues()
        {
            if (_used) return false;
            _used = true;
            Run.Storm.Relent(PushBack);
            CharacterVfxHelper.SpawnSmokePuff(Run.Player.transform.position + Vector3.up, new Color(1f, 0.35f, 0.75f, 1f), 24, 1.4f);
            Haptics.Vibrate(120);
            EndlessEvents.RaiseStatusBanner("PUPPET HEART SAVED YOU!");
            return true;
        }

        public override int StatusKey => _used ? 0 : 1;
        public override string Status => "PUPPET HEART";
    }

    public sealed class BloodContract : Card
    {
        private const float More = 1f;
        private const float Less = 0.35f;

        public override string Text(int rank) => $"+{Percent(More)} damage, -{Percent(Less)} max health";
        public override void Apply(RunModifiers mods) => mods.StrikeBonus += More;
        public override void Gained() => Run.Player.ApplyMaxHPDelta(-Mathf.RoundToInt(Run.Player.MaxHP * Less), healDelta: false);
    }

    public sealed class GoldenMask : Card
    {
        public override string Text(int rank) => $"Choose from {Number("4")} cards";
        public override void Apply(RunModifiers mods) => mods.ExtraChoices = 1;
    }

    public sealed class RavenFeather : Card
    {
        public override string Text(int rank) => $"{Number("+1")} dash charge";
        public override void Apply(RunModifiers mods) => mods.ExtraDashes += 1;
    }
}
