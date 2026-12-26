using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Guards
{
    // Being struck by the player: when the blade may land, the wind-up, and blows from afar.
    public abstract partial class GuardBase
    {
        private const float BlowGap = 0.15f;     // between blows on a guard that stays put, so each is seen
        private const float AmbushBonus = 0.3f;  // extra reach when striking from cover
        private bool _bossBackstab;  // the blow now under way comes at a boss from behind
        /// <summary>
        /// When set, the automatic strike only lands while this says so. The tutorial holds a guard back with it
        /// until what that guard is there to teach has been done.
        /// </summary>
        public System.Func<bool> StrikeRule { get; set; }
        protected float KillRange => (settings != null ? settings.killRange : 1.5f) + RunModifiers.Active.KillRangeBonus;
        protected float BackArcDotThreshold => settings != null ? settings.backArcDotThreshold : -0.3f;
        // All but at once; a heavier blade takes a little longer.
        protected float KillWindUpDuration => Mathf.Max(0.03f, (settings != null ? settings.killWindUpDuration : 0.06f) * RunModifiers.Active.KillWindUpMultiplier);
        protected abstract bool CanBeAutoKilled();

        /// <summary>True for a guard that can be struck from the front, such as a Ninja catching its breath.</summary>
        protected virtual bool IsOpenFromAnySide => false;

        /// <summary>A strike from range worth so many hits: a reflected shot, a bomb or a super attack.</summary>
        public void ForceInstantBackstabKill(PlayerController attacker, int hits = 1, Vector3? from = null)
        {
            if (CurrentState == GuardState.Dead || _isDying)
            {
                return;
            }

            if (attacker != null)
            {
                attacker.PlayKillStrike(transform.position);
            }
            bool ambush = IsUnaware;
            HitAtOnce(RunModifiers.Active.StrikeDamage(hits, ambush), ambush, false,
                from ?? (Player != null ? Player.transform.position : transform.position));
        }

        /// <summary>A blow with no wind-up, such as a wide swing catching a second guard. Unseen ones charge the super.</summary>
        public void HitAtOnce(int damage, bool ambush, bool unseen, Vector3 from)
        {
            if (CurrentState == GuardState.Dead || _isDying) return;
            _ambushed = ambush;
            _struckUnaware = unseen;
            _hitFrom = from;
            TakeHit(damage);
        }

        public bool IsPlayerInBackArcAndRange()
        {
            if (Player == null || Player.IsDead || Player.IsCarried)
            {
                return false;
            }

            Vector3 toPlayer = Player.transform.position - transform.position;
            toPlayer.y = 0f;

            float range = KillRange + (Player.IsHidden ? AmbushBonus : 0f);
            if (toPlayer.sqrMagnitude > range * range)
            {
                return false;
            }

            // From cover the player can take a guard from any side. A wounded one is wary of that.
            if (Player.IsHidden && _hitsLeft >= _fullHealth)
            {
                return Sensor.HasClearStrike(Player.transform.position);
            }

            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f || toPlayer.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            IBlade blade = RunModifiers.Active.Blade;
            bool open = IsBehind(Player.transform.position) || RunModifiers.Active.AnySide || IsOpenFromAnySide || IsStunned
                || (blade != null && blade.OpensAnySide(this));
            return open && Sensor.HasClearStrike(Player.transform.position);
        }

        private bool IsBehind(Vector3 point)
        {
            Vector3 toward = point - transform.position, forward = transform.forward;
            toward.y = forward.y = 0f;
            return Vector3.Dot(forward.normalized, toward.normalized) <= BackArcDotThreshold;
        }

        private void EvaluateAutoKill()
        {
            if (_blowWait > 0f)
            {
                SetTargetRingActive(false);
                return;
            }
            bool eligible = (StrikeRule == null || StrikeRule()) && IsPlayerInBackArcAndRange() && CanBeAutoKilled();
            SetTargetRingActive(eligible);

            if (eligible)
            {
                BeginKillWindUp();
            }
        }

        private void BeginKillWindUp()
        {
            _struckUnaware = !AnyoneAware; // nobody, the victim included, is on to the player
            _ambushed = IsUnaware;
            IBlade blade = RunModifiers.Active.Blade;
            _pendingDamage = blade != null ? blade.Swing(this, ref _ambushed) : RunModifiers.Active.StrikeDamage(1, _ambushed);
            if (Player != null) _hitFrom = Player.transform.position;
            _bossBackstab = IsBoss && Player != null && IsBehind(_hitFrom);
            _isDying = true;
            _killWindUpTimer = KillWindUpDuration;
            HideAlertMark();

            if (animator != null)
            {
                animator.SetTrigger(AnimHitHash);
            }

            if (Player != null)
            {
                Player.PlayKillStrike(transform.position);
            }
        }

        // The wind-up is over: the blade lands, then whatever the weapon and cards add to it.
        private void LandStrike()
        {
            int damage = _pendingDamage;
            bool ambush = _ambushed;
            _blowWait = BlowGap * RunModifiers.Active.RecoveryMultiplier;
            _byBlade = true;
            int before = _hitsLeft;
            TakeHit(damage);
            _byBlade = false;
            if (_bossBackstab && _hitsLeft < before) GameEvents.RaiseBossBackstab();
            RunModifiers.Active.Blade?.Land(this, damage, ambush);
        }

        protected void ResetDyingState()
        {
            _isDying = false;
            _killWindUpTimer = 0f;
        }

        private void SetTargetRingActive(bool active)
        {
            if (targetRingIndicator != null && targetRingIndicator.activeSelf != active)
            {
                targetRingIndicator.SetActive(active);
            }
        }
    }
}
