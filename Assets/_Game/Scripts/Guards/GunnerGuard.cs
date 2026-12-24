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

        private float AimWindUpTime => settings != null ? settings.aimWindUpTime : 0.25f;
        private int BulletsPerShot => settings != null ? Mathf.Max(1, settings.bulletsPerShot) : 1;
        private float BulletSpread => settings != null ? settings.bulletSpreadDegrees : 0f;
        private float FireInterval => (settings != null ? settings.fireInterval : 1.0f) * Mathf.Max(0.35f, RunModifiers.Active.GuardFireIntervalMultiplier);
        private float AttackTurnSpeed => settings != null ? settings.attackTurnSpeedDegPerSec : 90f;

        protected override void Start()
        {
            base.Start();
            if (projectilePrefab != null)
            {
                Projectile.Prewarm(projectilePrefab, 6 * BulletsPerShot);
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
            UpdateAnimatorSpeed(0f);
            SetAttackAnimator(ShowAttackPose);

            Vector3 targetPos = Sensor.PlayerTransform.position;
            RotateTowardPosition(targetPos, AttackTurnSpeed, deltaTime);

            if (!_hasCompletedWindUp)
            {
                _aimWindUpTimer -= deltaTime;
                if (_aimWindUpTimer <= 0f)
                {
                    _hasCompletedWindUp = true;
                    FireAt(targetPos);
                    _fireCooldownTimer = FireInterval;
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

        /// <summary>False while a subclass is on the move and should keep its walk animation.</summary>
        protected virtual bool ShowAttackPose => true;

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
        }

        private void FireAt(Vector3 playerWorldPosition)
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

            if (CharacterAnimator != null && ShowAttackPose)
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
