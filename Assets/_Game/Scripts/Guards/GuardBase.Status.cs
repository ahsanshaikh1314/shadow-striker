using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>The one thing that makes a champion more than a tough guard.</summary>
    public enum EliteTrait { None, Swift, Shielded, Volatile, Stormbound, Captain, Regenerating }

    // What lingers on a guard in endless mode: poison, a slow, a decoy to chase, and a champion's trait.
    // None of the traits changes a patrol, so an unseen way through a room stays open whoever walks it.
    public abstract partial class GuardBase
    {
        private const float PoisonEvery = 0.5f;
        private const float SwiftTempo = 1.35f;
        private const float CaptainTempo = 1.25f;
        private const float CaptainReach = 6f;
        private const float StormboundEvery = 3f;
        private const float RegenAfter = 2f;       // seconds unhurt before it mends
        private const float RegenShare = 0.05f;    // of full health a second
        private const float BlastRadius = 2f;
        private const float BlastFuse = 1.2f;
        private const int BlastDamage = 30;

        private float _poisonRate;
        private float _poisonLeft;
        private float _poisonCarry;
        private float _poisonClock;
        private float _slow;
        private float _slowLeft;
        private float _unhurt;
        private float _mending;
        private float _boltClock;
        private bool _guarded; // a shield that takes the first blow
        private float _dazeLeft;

        public EliteTrait Trait { get; private set; }
        public bool IsPoisoned => _poisonLeft > 0f;
        /// <summary>What the last dose was worth, for a plague to pass on.</summary>
        public int PoisonDose { get; private set; }
        /// <summary>True while the harm being reported is poison's.</summary>
        public bool HurtByPoison { get; private set; }

        public void SetTrait(EliteTrait trait)
        {
            Trait = trait;
            _guarded = trait == EliteTrait.Shielded;
        }

        /// <summary>So much harm spread over so long. A new dose adds nothing to a stronger one still running.</summary>
        public void Poison(int total, float seconds)
        {
            if (CurrentState == GuardState.Dead || IsShielded || total <= 0 || seconds <= 0f) return;
            float left = Mathf.Max(_poisonRate * Mathf.Max(0f, _poisonLeft), total);
            _poisonLeft = seconds;
            _poisonRate = left / seconds;
            PoisonDose = total;
        }

        public void Slow(float share, float seconds)
        {
            if (CurrentState == GuardState.Dead) return;
            _slow = _slowLeft > 0f ? Mathf.Max(_slow, share) : share;
            _slowLeft = Mathf.Max(_slowLeft, seconds);
        }

        /// <summary>Gives the guard something other than the player to go for, or with null takes it back.</summary>
        public void SetDecoy(Transform decoy)
        {
            if (Sensor != null) Sensor.Decoy = decoy;
        }

        /// <summary>Held still where it stands by a chime stun. Only bosses are held this way; others are stunned.</summary>
        public bool IsDazed => _dazeLeft > 0f;

        /// <summary>What a card's chime stun does to a guard.</summary>
        public virtual void Daze(float seconds) => Stun(seconds);

        protected void Hold(float seconds) => _dazeLeft = Mathf.Max(_dazeLeft, seconds);

        /// <summary>How fast the guard acts: 1 is its own pace, 0 while it is held still.</summary>
        public float Tempo
        {
            get
            {
                if (IsDazed) return 0f;
                float tempo = 1f;
                float bite = isBoss ? 0.5f : 1f; // bosses shake off half of any slowing
                if (IsPoisoned) tempo *= 1f - RunModifiers.Active.PoisonSlow * bite;
                if (_slowLeft > 0f) tempo *= 1f - _slow * bite;
                if (CurrentState != GuardState.Patrol)
                {
                    if (Trait == EliteTrait.Swift) tempo *= SwiftTempo;
                    else if (CaptainNear()) tempo *= CaptainTempo;
                }
                return tempo;
            }
        }

        private bool CaptainNear()
        {
            foreach (GuardBase other in All)
            {
                if (other != this && other.Trait == EliteTrait.Captain && other.CurrentState != GuardState.Dead
                    && (other.transform.position - transform.position).sqrMagnitude <= CaptainReach * CaptainReach) return true;
            }
            return false;
        }

        private void TickStatus(float deltaTime)
        {
            _dazeLeft -= deltaTime;
            _slowLeft -= deltaTime;
            _unhurt += deltaTime;
            if (_poisonLeft > 0f) TickPoison(deltaTime);
            if (CurrentState == GuardState.Dead) return;

            if (Trait == EliteTrait.Regenerating && _unhurt > RegenAfter && _hitsLeft < _fullHealth)
            {
                _mending += _fullHealth * RegenShare * deltaTime;
                int whole = Mathf.FloorToInt(_mending);
                _mending -= whole;
                _hitsLeft = Mathf.Min(_fullHealth, _hitsLeft + whole);
            }

            // Its lightning needs to know where to fall: a hidden player gives it nothing to aim at.
            if (Trait == EliteTrait.Stormbound && CurrentState != GuardState.Patrol && Player != null && !Player.IsHidden)
            {
                _boltClock += deltaTime;
                if (_boltClock >= StormboundEvery)
                {
                    _boltClock = 0f;
                    GameEvents.RaiseBoltCalled(Player.transform.position);
                }
            }
        }

        private void TickPoison(float deltaTime)
        {
            float step = Mathf.Min(deltaTime, _poisonLeft);
            _poisonLeft -= deltaTime;
            _poisonCarry += _poisonRate * step * (IsUnaware ? RunModifiers.Active.PoisonOnUnaware : 1f);
            _poisonClock += deltaTime;
            if (_poisonClock < PoisonEvery && _poisonLeft > 0f) return;
            _poisonClock = 0f;
            int damage = Mathf.FloorToInt(_poisonCarry);
            if (damage <= 0) return;
            _poisonCarry -= damage;
            HurtByPoison = true;
            Sap(damage, Player != null ? Player.transform.position : transform.position);
            HurtByPoison = false;
        }

        // The first blow of the blade, or anything like it, is spent on the shield.
        private bool SpendShield()
        {
            if (!_guarded) return false;
            _guarded = false;
            CharacterVfxHelper.SpawnSmokePuff(transform.position + Vector3.up, new Color(0.55f, 0.8f, 1f, 1f), 10, 0.7f);
            return true;
        }

        private void Burst()
        {
            if (Trait == EliteTrait.Volatile && telegraphMaterial != null)
            {
                Bomb.Throw(this, transform.position, BlastRadius, BlastFuse, BlastDamage, telegraphMaterial, telegraphMaterial);
            }
        }

        private void ClearStatus()
        {
            _poisonLeft = 0f;
            _poisonRate = 0f;
            _poisonCarry = 0f;
            _poisonClock = 0f;
            _slow = 0f;
            _slowLeft = 0f;
            _unhurt = 0f;
            _mending = 0f;
            _boltClock = 0f;
            _dazeLeft = 0f;
            PoisonDose = 0;
            _guarded = Trait == EliteTrait.Shielded;
            SetDecoy(null);
            if (animator != null) animator.speed = 1f;
        }
    }
}
