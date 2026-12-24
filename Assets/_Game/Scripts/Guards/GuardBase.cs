using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Guards
{
    public enum GuardState
    {
        Patrol,
        Suspicious,
        Attack,
        Dead
    }

    /// <summary>
    /// Shared guard base handling state machine, waypoint patrol, auto-kill eligibility,
    /// target ring display, kill wind-up, and boss level-clear trigger.
    /// </summary>
    [RequireComponent(typeof(VisionSensor))]
    public abstract class GuardBase : MonoBehaviour, IResettable
    {
        private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
        private static readonly int AnimHitHash = Animator.StringToHash("Hit");
        private static readonly int AnimDeadHash = Animator.StringToHash("Dead");

        [Header("Configuration")]
        [SerializeField] protected GuardSettings settings;
        [SerializeField] private bool isBoss;

        [Header("Patrol")]
        [SerializeField] private Transform waypointContainer;
        [SerializeField] private List<Transform> waypoints = new List<Transform>();
        [Tooltip("Yaw offsets from the spawn heading that a stationary guard cycles through. Empty = never turns.")]
        [SerializeField] private float[] lookHeadings = new float[0];

        [Header("Visuals & Indicators")]
        [SerializeField] protected VisionConeVisual visionConeVisual;
        [SerializeField] private GameObject targetRingIndicator;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Animator animator;
        [SerializeField] private AlertMarkVisual alertMark;

        protected VisionSensor Sensor { get; private set; }
        protected PlayerController Player { get; private set; }
        protected Animator CharacterAnimator => animator;
        public GuardState CurrentState { get; protected set; } = GuardState.Patrol;
        public bool IsBoss => isBoss;
        /// <summary>True once the guard is dead or its kill wind-up has started.</summary>
        public bool IsKilledOrDying => _isDying || CurrentState == GuardState.Dead;

        private Collider _mainCollider;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private int _currentWaypointIndex;
        private float _pauseTimer;
        private bool _isDying;
        private float _killWindUpTimer;
        private int _lookIndex;
        private float _lookPauseTimer;

        protected float PatrolMoveSpeed => (settings != null ? settings.patrolMoveSpeed : 2.5f) * RunModifiers.Active.GuardPatrolSpeedMultiplier;
        protected float TurnSpeedDegPerSec => settings != null ? settings.turnSpeedDegPerSec : 360f;
        protected float WaypointPauseDuration => settings != null ? settings.waypointPauseDuration : 1.0f;
        protected float WaypointReachThreshold => settings != null ? settings.waypointReachThreshold : 0.15f;
        protected float KillRange => (settings != null ? settings.killRange : 1.5f) + RunModifiers.Active.KillRangeBonus;
        protected float BackArcDotThreshold => Mathf.Clamp((settings != null ? settings.backArcDotThreshold : -0.3f) + RunModifiers.Active.BackArcDotBonus, -0.95f, 0.85f);
        protected float KillWindUpDuration => Mathf.Max(0.05f, (settings != null ? settings.killWindUpDuration : 0.18f) * RunModifiers.Active.KillWindUpMultiplier);
        protected float LookTurnSpeed => settings != null ? settings.lookTurnSpeedDegPerSec : 90f;
        protected float LookPauseDuration => settings != null ? settings.lookPauseDuration : 1.6f;

        protected virtual void Awake()
        {
            Sensor = GetComponent<VisionSensor>();
            if (settings != null)
            {
                Sensor.SetSettings(settings);
            }

            _mainCollider = GetComponent<Collider>();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            if (visionConeVisual == null)
            {
                visionConeVisual = GetComponentInChildren<VisionConeVisual>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            CollectWaypointsFromContainerIfEmpty();
        }

        protected virtual void Start()
        {
            ResolvePlayer();
            GameManager.Instance?.RegisterResettable(this);
            ResetState();
        }

        protected virtual void Update()
        {
            if (CurrentState == GuardState.Dead)
            {
                SetTargetRingActive(false);
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                SetTargetRingActive(false);
                UpdateAnimatorSpeed(0f);
                return;
            }

            if (Player == null)
            {
                ResolvePlayer();
            }

            if (_isDying)
            {
                _killWindUpTimer -= Time.deltaTime;
                if (_killWindUpTimer <= 0f)
                {
                    CompleteKill();
                }
                return;
            }

            EvaluateAutoKill();
            if (_isDying || CurrentState == GuardState.Dead)
            {
                return;
            }

            UpdateGuardBehavior(Time.deltaTime);
        }

        protected abstract void UpdateGuardBehavior(float deltaTime);
        protected abstract bool CanBeAutoKilled();
        protected virtual void OnResetGuard() { }

        protected bool IsDying => _isDying;
        protected float KillWindUpTimer { get => _killWindUpTimer; set => _killWindUpTimer = value; }

        public void RebindSpawnPose(Vector3 worldPos, Quaternion worldRot, Transform newWaypointContainer = null)
        {
            _spawnPosition = worldPos;
            _spawnRotation = worldRot;
            if (newWaypointContainer != null)
            {
                waypointContainer = newWaypointContainer;
                waypoints.Clear();
                for (int i = 0; i < waypointContainer.childCount; i++)
                {
                    waypoints.Add(waypointContainer.GetChild(i));
                }
            }
            transform.SetPositionAndRotation(worldPos, worldRot);
        }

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

        public void ForceInstantBackstabKill(PlayerController attacker)
        {
            if (CurrentState == GuardState.Dead || _isDying)
            {
                return;
            }

            if (attacker != null)
            {
                attacker.PlayKillStrike(transform.position);
            }
            CompleteKill();
        }

        public void SetVisionCulled(bool culled)
        {
            if (CurrentState == GuardState.Dead)
            {
                return;
            }

            if (Sensor != null)
            {
                Sensor.enabled = !culled;
            }
            if (visionConeVisual != null)
            {
                visionConeVisual.SetVisible(!culled);
                visionConeVisual.enabled = !culled;
            }
        }

        public virtual void ResetState()
        {
            CurrentState = GuardState.Patrol;
            _isDying = false;
            _killWindUpTimer = 0f;
            _currentWaypointIndex = 0;
            _pauseTimer = 0f;
            _lookIndex = 0;
            _lookPauseTimer = LookPauseDuration;

            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);

            if (_mainCollider != null)
            {
                _mainCollider.enabled = true;
            }
            if (Sensor != null)
            {
                Sensor.enabled = true;
            }
            if (visualRoot != null)
            {
                visualRoot.SetActive(true);
            }
            if (visionConeVisual != null)
            {
                visionConeVisual.gameObject.SetActive(true);
                visionConeVisual.enabled = true;
                visionConeVisual.SetVisible(true);
            }

            SetTargetRingActive(false);
            HideAlertMark();
            Sensor.ResetSensor();
            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }
            UpdateAnimatorSpeed(0f, instant: true);
            OnResetGuard();
        }

        protected void UpdatePatrol(float deltaTime)
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                UpdateLookAround(deltaTime);
                return;
            }

            if (waypoints.Count == 1)
            {
                MoveTowardPoint(waypoints[0].position, deltaTime, out bool arrived);
                if (arrived)
                {
                    UpdateLookAround(deltaTime);
                }
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= deltaTime;
                UpdateAnimatorSpeed(0f);
                return;
            }

            Transform targetWp = waypoints[_currentWaypointIndex];
            if (targetWp == null)
            {
                AdvanceWaypoint();
                return;
            }

            MoveTowardPoint(targetWp.position, deltaTime, out bool reached);
            if (reached)
            {
                _pauseTimer = WaypointPauseDuration;
                AdvanceWaypoint();
            }
        }

        /// <summary>Call once when the guard first notices the player.</summary>
        protected void NotifySpotted()
        {
            if (alertMark != null)
            {
                alertMark.Show();
            }
            GameEvents.RaisePlayerSpotted();
        }

        private void HideAlertMark()
        {
            if (alertMark != null)
            {
                alertMark.gameObject.SetActive(false);
            }
        }

        private void UpdateLookAround(float deltaTime)
        {
            UpdateAnimatorSpeed(0f);

            if (lookHeadings == null || lookHeadings.Length == 0)
            {
                RotateToward(_spawnRotation, LookTurnSpeed, deltaTime);
                return;
            }

            Quaternion target = _spawnRotation * Quaternion.Euler(0f, lookHeadings[_lookIndex], 0f);
            if (Quaternion.Angle(transform.rotation, target) > 0.5f)
            {
                RotateToward(target, LookTurnSpeed, deltaTime);
                return;
            }

            _lookPauseTimer -= deltaTime;
            if (_lookPauseTimer <= 0f)
            {
                _lookIndex = (_lookIndex + 1) % lookHeadings.Length;
                _lookPauseTimer = LookPauseDuration;
            }
        }

        protected void RotateTowardPosition(Vector3 worldPosition, float deltaTime)
        {
            RotateTowardPosition(worldPosition, TurnSpeedDegPerSec, deltaTime);
        }

        protected void RotateTowardPosition(Vector3 worldPosition, float degreesPerSecond, float deltaTime)
        {
            Vector3 dir = worldPosition - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                RotateToward(targetRot, degreesPerSecond, deltaTime);
            }
        }

        protected void UpdateAnimatorSpeed(float speed, bool instant = false)
        {
            if (animator != null)
            {
                if (instant)
                {
                    animator.SetFloat(AnimSpeedHash, speed);
                }
                else
                {
                    animator.SetFloat(AnimSpeedHash, speed, 0.08f, Time.deltaTime);
                }
            }
        }

        public bool IsPlayerInBackArcAndRange()
        {
            if (Player == null || Player.IsDead || Player.IsHidden)
            {
                return false;
            }

            Vector3 toPlayer = Player.transform.position - transform.position;
            toPlayer.y = 0f;

            float range = KillRange;
            if (toPlayer.sqrMagnitude > range * range)
            {
                return false;
            }

            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f || toPlayer.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            float dot = Vector3.Dot(flatForward.normalized, toPlayer.normalized);
            return dot <= BackArcDotThreshold && Sensor.HasClearStrike(Player.transform.position);
        }

        private void EvaluateAutoKill()
        {
            bool eligible = IsPlayerInBackArcAndRange() && CanBeAutoKilled();
            SetTargetRingActive(eligible);

            if (eligible)
            {
                BeginKillWindUp();
            }
        }

        private void BeginKillWindUp()
        {
            _isDying = true;
            _killWindUpTimer = KillWindUpDuration;
            HideAlertMark();
            UpdateAnimatorSpeed(0f, instant: true);

            if (animator != null)
            {
                animator.SetTrigger(AnimHitHash);
            }

            if (Player != null)
            {
                Player.PlayKillStrike(transform.position);
            }

            if (_killWindUpTimer <= 0f)
            {
                CompleteKill();
            }
        }

        protected void ResetDyingState()
        {
            _isDying = false;
            _killWindUpTimer = 0f;
        }

        protected virtual void CompleteKill()
        {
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

            GameEvents.RaiseGuardKilled(isBoss);
        }

        private void SetTargetRingActive(bool active)
        {
            if (targetRingIndicator != null && targetRingIndicator.activeSelf != active)
            {
                targetRingIndicator.SetActive(active);
            }
        }

        private void MoveTowardPoint(Vector3 destination, float deltaTime, out bool reached)
        {
            Vector3 targetPos = new Vector3(destination.x, transform.position.y, destination.z);
            Vector3 toTarget = targetPos - transform.position;
            float threshold = WaypointReachThreshold;

            if (toTarget.sqrMagnitude <= threshold * threshold)
            {
                reached = true;
                UpdateAnimatorSpeed(0f);
                return;
            }

            reached = false;
            Vector3 dir = toTarget.normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            RotateToward(targetRot, TurnSpeedDegPerSec, deltaTime);

            transform.position = Vector3.MoveTowards(transform.position, targetPos, PatrolMoveSpeed * deltaTime);
            UpdateAnimatorSpeed(1f);
        }

        private void RotateToward(Quaternion targetRotation, float degreesPerSecond, float deltaTime)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, degreesPerSecond * deltaTime);
        }

        private void AdvanceWaypoint()
        {
            if (waypoints.Count > 0)
            {
                _currentWaypointIndex = (_currentWaypointIndex + 1) % waypoints.Count;
            }
        }

        private void CollectWaypointsFromContainerIfEmpty()
        {
            if (waypoints.Count > 0 || waypointContainer == null)
            {
                return;
            }

            for (int i = 0; i < waypointContainer.childCount; i++)
            {
                waypoints.Add(waypointContainer.GetChild(i));
            }
        }

        private void ResolvePlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(GameTagsAndLayers.TagPlayer);
            if (playerObj != null)
            {
                Player = playerObj.GetComponent<PlayerController>();
            }
        }
    }
}
