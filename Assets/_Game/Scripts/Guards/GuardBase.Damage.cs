using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    // Losing health and dying: guards, stuns, being thrown back, shields.
    public abstract partial class GuardBase
    {
        private static readonly int AnimDeadHash = Animator.StringToHash("Dead");

        private const float KnockbackDistance = 1.5f; // near enough to be on it again in a step or two
        private const float KnockbackSeconds = 0.18f;
        private const float ReactSeconds = 0.55f; // untouchable this long after surviving a hit
        private const float ReelSeconds = 0.7f;  // time to follow up on a guard that is not thrown clear
        private const float BossExecuteShare = 0.4f; // bosses are finished off that much later than others
        private static readonly float[] KnockbackAngles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };
        private float _reactSeconds;
        public bool IsStaggered => _reactTimer > 0f;
        /// <summary>Helpless on its feet, and open from any side.</summary>
        public bool IsStunned => _stunTimer > 0f;
        /// <summary>True while nothing can hurt the guard, such as a Ninja mid-dash.</summary>
        public bool IsInvulnerable => _reactTimer > 0f || IsShielded || IsGuarding;
        /// <summary>True while a guard that was just hit cannot be hit again, without being stopped by it.</summary>
        protected virtual bool IsGuarding => false;
        /// <summary>True while a super would find nothing to strike.</summary>
        public virtual bool IsSuperProof => IsInvulnerable;
        /// <summary>Called as a super strikes, for a guard that lets it through what stops the blade.</summary>
        public virtual void DropGuard() { }
        protected void EndStagger() => _reactTimer = 0f;
        /// <summary>True while not even a lingering harm gets through, as with a Ninja mid-dash.</summary>
        public virtual bool IsShielded => false;

        /// <summary>Damages the guard. A hit that does not kill leaves it stunned, then turning to look.</summary>
        public virtual void TakeHit(int damage)
        {
            if (CurrentState == GuardState.Dead)
            {
                return;
            }

            _isDying = false;
            if (IsInvulnerable)
            {
                return;
            }
            if (SpendShield())
            {
                KnockBack();
                return;
            }
            Hurt(damage);
            if (_hitsLeft <= 0)
            {
                Fall();
                return;
            }

            Survive();
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.95f, 0.78f, 0.25f, 1f), 6, 0.45f);
        }

        /// <summary>What a guard does about a blow it lives through.</summary>
        protected virtual void Survive()
        {
            if (_byBlade && _extraTaken < RunModifiers.Active.ExtraStrikes)
            {
                _extraTaken++;
                Stun(ReelSeconds);
            }
            else
            {
                KnockBack();
            }
        }

        /// <summary>
        /// Harm that lingers or follows a blow, such as poison or a second cut: it neither stuns nor waits for a
        /// guard to get its guard back up.
        /// </summary>
        public virtual void Sap(int damage, Vector3 from)
        {
            if (CurrentState == GuardState.Dead || IsShielded || _guarded) return;
            _ambushed = false;
            _struckUnaware = !AnyoneAware;
            _hitFrom = from;
            Hurt(damage);
            if (_hitsLeft <= 0) Fall();
        }

        // The super charges only on kills nobody noticed.
        private void Fall()
        {
            bool stealth = _struckUnaware;
            CompleteKill();
            if (stealth) GameEvents.RaiseStealthKill();
        }

        /// <summary>
        /// Harm that is not a blow of the blade: a cleave, an arc of lightning. It holds a guard up for a moment
        /// instead of throwing it clear.
        /// </summary>
        public virtual void Jolt(int damage, Vector3 from, float seconds)
        {
            if (CurrentState == GuardState.Dead || _isDying || IsInvulnerable || SpendShield()) return;
            _ambushed = false;
            _struckUnaware = !AnyoneAware;
            _hitFrom = from;
            Hurt(damage);
            if (_hitsLeft <= 0) Fall();
            else Stun(seconds);
        }

        /// <summary>Leaves the guard helpless where it stands, open from any side.</summary>
        public virtual void Stun(float seconds)
        {
            if (CurrentState == GuardState.Dead || _isDying || _reactTimer > 0f) return;
            _stunTimer = Mathf.Max(_stunTimer, seconds);
            _errand = Errand.None;
            CurrentState = GuardState.Suspicious;
            if (alertMark != null) alertMark.Show();
            Flinch();
            OnStaggered();
        }

        /// <summary>Takes health off without deciding what happens next.</summary>
        protected void Hurt(int damage)
        {
            damage = Mathf.Max(1, damage);
            if (!HurtByPoison) _unhurt = 0f;
            _hitsLeft = Mathf.Max(0, _hitsLeft - damage);
            if (_hitsLeft <= _fullHealth * RunModifiers.Active.ExecuteShare * (isBoss ? BossExecuteShare : 1f)) _hitsLeft = 0;
            if (_look != null) _look.Flash();
            if (!HurtByPoison) CharacterVfxHelper.SpawnSparks(transform.position + Vector3.up * 1.1f, transform.position - (Player != null ? Player.transform.position : transform.position), new Color(1f, 0.72f, 0.3f, 1f), _ambushed ? 16 : 9);
            GameEvents.RaiseGuardDamaged(this, damage, _ambushed);
        }

        /// <summary>Endless mode gives each guard health points to suit the room it stands in.</summary>
        public void SetHealth(int points)
        {
            _fullHealth = Mathf.Max(1, points);
            _hitsLeft = _fullHealth;
        }

        // Surviving a hit throws the guard clear, untouchable for a moment and fully aware of the
        // attacker, so one ambush cannot be followed straight by another.
        protected void KnockBack()
        {
            _reactSeconds = ReactSeconds * RunModifiers.Active.RecoveryMultiplier;
            _reactTimer = _reactSeconds;
            _extraTaken = 0;
            _stunTimer = 0f;
            _errand = Errand.None;
            CurrentState = GuardState.Suspicious;
            SetTargetRingActive(false);
            _knockStart = transform.position;
            _knockEnd = KnockbackPoint();
            if (alertMark != null) alertMark.Show();
            Flinch();
            OnStaggered();
        }

        /// <summary>Holds its ground but cannot be hurt again for a moment.</summary>
        protected void Steady(float seconds)
        {
            _reactSeconds = seconds * RunModifiers.Active.RecoveryMultiplier;
            _reactTimer = _reactSeconds;
            _knockStart = _knockEnd = transform.position;
            SetTargetRingActive(false);
            Flinch();
        }

        // Straight back from the attacker if there is room, otherwise whichever way gets furthest away.
        private Vector3 KnockbackPoint()
        {
            Vector3 away = transform.position - _hitFrom;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;

            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            Vector3 best = transform.position;
            float bestScore = 0f;
            for (int i = 0; i < KnockbackAngles.Length; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, KnockbackAngles[i], 0f) * away;
                float reach = Physics.SphereCast(origin, 0.35f, direction, out RaycastHit hit, KnockbackDistance, walls, QueryTriggerInteraction.Ignore)
                    ? Mathf.Max(0f, hit.distance - 0.1f)
                    : KnockbackDistance;
                Vector3 end = transform.position + direction * reach;
                Vector3 gap = end - _hitFrom;
                gap.y = 0f;
                if (gap.magnitude > bestScore + 0.3f)
                {
                    best = end;
                    bestScore = gap.magnitude;
                }
                if (i == 0 && reach >= KnockbackDistance) break;
            }
            return best;
        }

        private void React(float deltaTime)
        {
            SetTargetRingActive(false);
            float elapsed = _reactSeconds - _reactTimer;
            _reactTimer -= deltaTime;
            if (elapsed < KnockbackSeconds)
            {
                float t = Mathf.Clamp01((elapsed + deltaTime) / KnockbackSeconds);
                transform.position = Vector3.Lerp(_knockStart, _knockEnd, 1f - (1f - t) * (1f - t));
            }
            RotateTowardPosition(_hitFrom, 720f, deltaTime); // spins round to face whoever did it

            if (_reactTimer <= 0f) ComeRound();
        }

        // Back in the fight, and after whoever did it.
        private void ComeRound()
        {
            _reactTimer = 0f;
            _stunTimer = 0f;
            _extraTaken = 0;
            Sensor.ResetSensor();
            Resume();
            Sensor.EvaluateVisionImmediate();
        }

        /// <summary>What a guard turns to once it has recovered.</summary>
        protected virtual void Resume()
        {
            if (!(AlarmNet.Active && Alert())) SearchFor(_hitFrom);
        }

        protected virtual void OnStaggered() { }

        public void ForceConsumeByStorm()
        {
            if (CurrentState == GuardState.Dead)
            {
                return;
            }

            _isDying = false;
            CurrentState = GuardState.Dead;
            SetTargetRingActive(false);
            HideAlertMark();

            if (_mainCollider != null)
            {
                _mainCollider.enabled = false;
            }
            if (Sensor != null)
            {
                Sensor.enabled = false;
            }
            if (visionConeVisual != null)
            {
                visionConeVisual.SetVisible(false);
                visionConeVisual.gameObject.SetActive(false);
            }
            if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }
        }

        protected virtual void CompleteKill()
        {
            _leftBody = true;
            _isDying = false;
            CurrentState = GuardState.Dead;
            SetTargetRingActive(false);
            HideAlertMark();

            if (_mainCollider != null)
            {
                _mainCollider.enabled = false;
            }

            if (visionConeVisual != null)
            {
                visionConeVisual.SetVisible(false);
                visionConeVisual.gameObject.SetActive(false);
            }
            if (eliteRing != null) eliteRing.SetActive(false);

            CharacterVfxHelper.SpawnSmokePuff(
                transform.position,
                isBoss ? new Color(0.95f, 0.78f, 0.25f, 1f) : new Color(0.28f, 0.30f, 0.36f, 1f),
                isBoss ? 10 : 6,
                isBoss ? 0.65f : 0.4f);

            if (animator != null)
            {
                animator.SetTrigger(AnimDeadHash);
            }
            else if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }

            if (animator != null) animator.speed = 1f;
            if (_look != null) _look.GoDark();
            CharacterVfxHelper.SpawnSparks(transform.position + Vector3.up * 0.8f, Vector3.up, new Color(1f, 0.6f, 0.25f, 1f), isBoss ? 40 : 18, isBoss ? 1.5f : 1.1f);
            Burst();
            GameEvents.RaiseGuardKilled(isBoss);
            GameEvents.RaiseGuardDefeated(this, _ambushed);
        }
    }
}
