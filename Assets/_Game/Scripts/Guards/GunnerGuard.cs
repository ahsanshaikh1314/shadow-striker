using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// Gunner guard: patrols waypoints, winds up for 0.25s on detecting the player,
    /// fires projectiles every 1.0s while detecting, and remains auto-killable from behind.
    /// </summary>
    public class GunnerGuard : GuardBase
    {
        private static readonly int AnimAimingHash = Animator.StringToHash("IsAttacking");
        private static readonly int AnimFireHash = Animator.StringToHash("Fire");

        [Header("Gunner Combat")]
        [SerializeField] private WeaponSettings weaponSettings;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform projectileSpawnPoint;

        private float _aimWindUpTimer;
        private float _fireCooldownTimer;
        private bool _hasCompletedWindUp;
        private Vector3 _lockedAim;
        private AttackTelegraph _aimLine;

        private float AimWindUpTime => (settings != null ? settings.aimWindUpTime : 0.25f) * RunModifiers.Active.WindUpMultiplier;
        // A marksman who aims afresh for every shot sends only the one.
        private int BulletsPerShot => settings == null ? 1 : Mathf.Max(1, settings.bulletsPerShot) + (settings.reaimEveryShot ? 0 : RunModifiers.Active.ExtraShots);
        private float BulletSpread => settings != null && settings.bulletsPerShot > 1 ? settings.bulletSpreadDegrees : 11f;
        private float FireInterval => (settings != null ? settings.fireInterval : 1.0f) * Mathf.Max(0.35f, RunModifiers.Active.GuardFireIntervalMultiplier);
        private float AttackTurnSpeed => settings != null ? settings.attackTurnSpeedDegPerSec : 90f;

        protected override void Start()
        {
            base.Start();
            if (projectilePrefab != null)
            {
                Projectile.Prewarm(projectilePrefab, 6 * (BulletsPerShot + 2));
            }
        }

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            if (!Sensor.IsDetectingPlayer || Sensor.PlayerTransform == null)
            {
                ReturnToPatrol(deltaTime);
                return;
            }

            if (CurrentState != GuardState.Attack)
            {
                NotifySpotted();
            }
            CurrentState = GuardState.Attack;
            SetAttackAnimator(true);

            Vector3 targetPos = Sensor.PlayerTransform.position;
            float lockTime = settings != null ? settings.aimLockTime : 0f;
            bool locked = !_hasCompletedWindUp && lockTime > 0f && _aimWindUpTimer <= lockTime;
            if (locked)
            {
                targetPos = _lockedAim; // the shot goes where the line already points
            }
            else
            {
                _lockedAim = targetPos;
                RotateTowardPosition(targetPos, AttackTurnSpeed, deltaTime);
            }
            ShowAimLine(!_hasCompletedWindUp, targetPos);

            if (!_hasCompletedWindUp)
            {
                _aimWindUpTimer -= deltaTime;
                if (_aimWindUpTimer <= 0f)
                {
                    _hasCompletedWindUp = true;
                    FireAt(targetPos);
                    _fireCooldownTimer = FireInterval;
                    if (settings != null && settings.reaimEveryShot)
                    {
                        _hasCompletedWindUp = false;
                        _aimWindUpTimer = FireInterval;
                    }
                }
                return;
            }

            _fireCooldownTimer -= deltaTime;
            if (_fireCooldownTimer <= 0f)
            {
                FireAt(targetPos);
                _fireCooldownTimer = FireInterval;
            }
        }

        protected override bool CanBeAutoKilled()
        {
            // Per Sections 3.2 and 13.4, a firing Gunner is still killable from its back arc.
            return true;
        }

        protected override void OnResetGuard()
        {
            ResetCombatTimers();
        }

        private void ReturnToPatrol(float deltaTime)
        {
            StandDown();
            UpdatePatrol(deltaTime);
        }

        private void ShowAimLine(bool show, Vector3 target)
        {
            float length = settings != null ? settings.aimLineLength : 0f;
            if (length <= 0f || telegraphMaterial == null) return;

            if (_aimLine == null) _aimLine = AttackTelegraph.Create(name + "_AimLine", telegraphMaterial);
            if (show) _aimLine.Lane(transform.position, target - transform.position, length, 0.14f);
            else _aimLine.Hide();
        }

        private void HideAimLine()
        {
            if (_aimLine != null) _aimLine.Hide();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            HideAimLine();
        }

        protected override void OnStaggered() => ResetCombatTimers();

        // The aim must not outlive the fight that called for it.
        protected override void OnErrand() => ResetCombatTimers();

        protected override void CompleteKill()
        {
            HideAimLine();
            base.CompleteKill();
        }

        /// <summary>Leaves the Attack state, so the next sighting starts a fresh aim wind-up.</summary>
        protected void StandDown()
        {
            if (CurrentState == GuardState.Attack)
            {
                ResetCombatTimers();
            }
            CurrentState = GuardState.Patrol;
        }

        private void ResetCombatTimers()
        {
            _hasCompletedWindUp = false;
            _aimWindUpTimer = AimWindUpTime;
            _fireCooldownTimer = 0f;
            SetAttackAnimator(false);
            HideAimLine();
        }

        protected virtual void FireAt(Vector3 playerWorldPosition)
        {
            if (projectilePrefab == null)
            {
                return;
            }

            Vector3 spawnPos = projectileSpawnPoint != null
                ? projectileSpawnPoint.position
                : transform.position + transform.forward * 0.75f + Vector3.up * 1.0f;

            Vector3 aimDir = playerWorldPosition - spawnPos;
            aimDir.y = 0f;
            if (aimDir.sqrMagnitude < 0.0001f)
            {
                aimDir = transform.forward;
            }

            // Several bullets fan out evenly around the aim direction.
            int count = BulletsPerShot;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * 0.5f) * BulletSpread;
                Projectile.Spawn(projectilePrefab, spawnPos, Quaternion.Euler(0f, angle, 0f) * aimDir, weaponSettings);
            }

            // The shot is a standing animation; on the move the legs matter more.
            if (CharacterAnimator != null && !IsWalking)
            {
                CharacterAnimator.SetTrigger(AnimFireHash);
            }
        }

        private void SetAttackAnimator(bool attacking)
        {
            if (CharacterAnimator != null)
            {
                CharacterAnimator.SetBool(AnimAimingHash, attacking);
            }
        }
    }
}
