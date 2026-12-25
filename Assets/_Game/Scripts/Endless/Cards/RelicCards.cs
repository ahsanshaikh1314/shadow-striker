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

        public override string Text(int rank) => "The first hit you take in every room does nothing.";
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

        public override string Text(int rank) => $"Every strike lands twice, the second time for {Percent(Share)}.";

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
        private const float Seconds_ = 3.5f;

        public override string Text(int rank) => $"Your chime stuns everyone who hears it for {Seconds(Seconds_)}.";

        public override void Chimed(Vector3 point, float radius)
        {
            foreach (GuardBase guard in GuardBase.All)
            {
                if ((guard.transform.position - point).sqrMagnitude <= radius * radius) guard.Stun(Seconds_);
            }
        }
    }

    public sealed class Hourglass : Card
    {
        private const float Wait = 10f;

        public override string Text(int rank) => $"The storm waits {Seconds(Wait)} in every new room.";
        public override void RoomEntered() => Run.Storm.Hold(Wait);
    }

    public sealed class PuppetHeart : Card
    {
        private const float PushBack = 6f;

        private int _zone;
        private bool _used;

        public override string Text(int rank) => "Once a zone, a blow that would kill you leaves you standing.";
        public override void Gained() => _zone = Run.Zone;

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
            Run.Storm.PushBack(PushBack);
            EndlessEvents.RaiseStatusBanner("THE PUPPET HEART BEATS");
            return true;
        }

        public override int StatusKey => _used ? 0 : 1;
        public override string Status => "PUPPET HEART";
    }

    public sealed class BloodContract : Card
    {
        private const float More = 1f;
        private const float Less = 0.35f;

        public override string Text(int rank) => $"{Percent(More)} more damage, but {Percent(Less)} less full health.";
        public override void Apply(RunModifiers mods) => mods.StrikeBonus += More;
        public override void Gained() => Run.Player.ApplyMaxHPDelta(-Mathf.RoundToInt(Run.Player.MaxHP * Less), healDelta: false);
    }

    public sealed class GoldenMask : Card
    {
        public override string Text(int rank) => $"Choose from {Number("four")} cards instead of three.";
        public override void Apply(RunModifiers mods) => mods.ExtraChoices = 1;
    }

    public sealed class RavenFeather : Card
    {
        public override string Text(int rank) => $"You hold {Number("two")} dashes.";
        public override void Apply(RunModifiers mods) => mods.ExtraDashes += 1;
    }
}
