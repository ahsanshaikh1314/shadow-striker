using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Level;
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
        [SerializeField] protected Material telegraphMaterial;

        [Header("Toughness")]
        [Tooltip("Backstabs needed to kill. Above 1 shows pips and staggers on each hit.")]
        [SerializeField] [Min(1)] private int maxHits = 1;
        [SerializeField] private TMPro.TMP_Text hitPips;

        private const float KnockbackDistance = 2.8f;
        private const float KnockbackSeconds = 0.25f;
        private const float ReactSeconds = 1.2f; // untouchable this long after surviving a hit
        private const float AmbushBonus = 0.3f;  // extra reach when striking from cover
        private const float BodyCheckInterval = 0.3f;
        private static readonly float[] KnockbackAngles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };
        private const float SearchTurnSpeed = 220f;
        private const float LookSeconds = 0.8f;
        private static readonly float[] LookAngles = { 0f, 110f, -110f, 180f };
        private const float RepathInterval = 0.4f;
        private const float SearchSeconds = 3f;

        [Header("Room (set by the level builder for bosses)")]
        [SerializeField] private bool confineToRoom;
        [SerializeField] private float roomMinX;
        [SerializeField] private float roomMaxX;
        [SerializeField] private float roomMinZ;
        [SerializeField] private float roomMaxZ;

        private enum Errand { None, Alerted, Investigate, Search, Returning }

        /// <summary>Every enabled guard, for the alarm, the chime and super attacks.</summary>
        public static readonly List<GuardBase> All = new List<GuardBase>();

        private readonly List<Vector3> _path = new List<Vector3>();
        private Errand _errand;
        private Vector3 _errandPoint;
        private float _errandTimer;
        private float _repathTimer;
        private int _pathIndex;
        private int _hitsLeft = 1;
        private float _reactTimer;
        private Vector3 _knockStart;
        private Vector3 _knockEnd;
        private bool _leftBody;
        private float _bodyCheckTimer;
        private readonly HashSet<GuardBase> _seenBodies = new HashSet<GuardBase>();
        private Vector3 _hitFrom;
        private Vector3 _lastPosition;
        private float _lookTime;
        private float _lookYaw;
        private bool _replanSearch;
        private bool _struckUnaware;

        protected VisionSensor Sensor { get; private set; }
        protected PlayerController Player { get; private set; }
        protected Animator CharacterAnimator => animator;
        public GuardState CurrentState { get; protected set; } = GuardState.Patrol;
        public bool IsBoss => isBoss;
        /// <summary>True once the guard is dead or its killing blow has started.</summary>
        public bool IsKilledOrDying => (_isDying && _hitsLeft <= 1) || CurrentState == GuardState.Dead;
        public int HitsLeft => _hitsLeft;
        public bool IsAlerted => _errand == Errand.Alerted;
        public bool IsStaggered => _reactTimer > 0f;
        /// <summary>A dead guard still lying where others can find it.</summary>
        public bool HasBody => CurrentState == GuardState.Dead && _leftBody;
        /// <summary>Hunting whoever struck it.</summary>
        public bool IsSearching => _errand == Errand.Search;
        /// <summary>True while nothing can hurt the guard, such as a Ninja mid-dash.</summary>
        public virtual bool IsInvulnerable => _reactTimer > 0f;
        /// <summary>True during a committed action that errands must not interrupt.</summary>
        protected virtual bool IsBusy => false;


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

        protected virtual void OnEnable() => All.Add(this);

        protected virtual void OnDisable() => All.Remove(this);

        // The walk cycle follows how far the guard actually moved, whatever moved it.
        protected virtual void LateUpdate()
        {
            Vector3 moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            moved.y = 0f;
            float distance = moved.magnitude;
            if (_reactTimer > 0f) distance = 0f; // thrown back, not walking
            if (animator == null || Time.deltaTime <= 0f || distance > 1.5f) return; // a jump is not a step
            animator.SetFloat(AnimSpeedHash, distance / Time.deltaTime > 0.3f ? 1f : 0f, 0.1f, Time.deltaTime);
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
                    TakeHit(1);
                }
                return;
            }

            if (_reactTimer > 0f)
            {
                React(Time.deltaTime);
                return;
            }

            EvaluateAutoKill();
            if (_isDying || CurrentState == GuardState.Dead)
            {
                return;
            }

            if (Sensor.IsDetectingPlayer && Sensor.PlayerTransform != null)
            {
                AlarmNet.Report(Sensor.PlayerTransform.position);
                if (AlarmNet.Active) Alert();
            }
            else if (!IsBusy)
            {
                LookForBodies(Time.deltaTime);
            }

            if (IsBusy || !RunErrand(Time.deltaTime))
            {
                UpdateGuardBehavior(Time.deltaTime);
            }
            if (CurrentState != GuardState.Patrol) KeepApart(Time.deltaTime);
        }

        // Hunting guards spread out instead of walking into one another.
        private void KeepApart(float deltaTime)
        {
            const float Space = 1.1f;
            Vector3 push = Vector3.zero;
            foreach (GuardBase other in All)
            {
                if (other == this || other.CurrentState == GuardState.Dead) continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                if (distance > 0.01f && distance < Space) push += away / distance * (Space - distance);
            }
            if (push.sqrMagnitude < 0.0001f) return;

            Vector3 step = Vector3.ClampMagnitude(push, 1.5f * deltaTime);
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            Vector3 next = ClampToRoom(transform.position + step);
            if (!Physics.CheckCapsule(next + Vector3.up * 0.5f, next + Vector3.up * 1.4f, 0.35f, walls, QueryTriggerInteraction.Ignore))
            {
                transform.position = next;
            }
        }

        protected abstract void UpdateGuardBehavior(float deltaTime);
        protected abstract bool CanBeAutoKilled();
        protected virtual void OnResetGuard() { }

        /// <summary>True for a guard that can be struck from the front, such as a Ninja catching its breath.</summary>
        protected virtual bool IsOpenFromAnySide => false;

        /// <summary>True for a guard that turns toward a noise but never leaves its post.</summary>
        protected virtual bool HoldsPosition => IsBoss;

        /// <summary>Where this guard may walk; bosses are kept in their room.</summary>
        protected Vector3 ClampToRoom(Vector3 position)
        {
            if (confineToRoom)
            {
                position.x = Mathf.Clamp(position.x, roomMinX, roomMaxX);
                position.z = Mathf.Clamp(position.z, roomMinZ, roomMaxZ);
            }
            return position;
        }

        /// <summary>Joins the hunt. False for guards that never leave their post.</summary>
        public bool Alert()
        {
            if (CurrentState == GuardState.Dead || HoldsPosition || !isActiveAndEnabled)
            {
                return false;
            }
            if (_errand != Errand.Alerted)
            {
                _errand = Errand.Alerted;
                _errandTimer = SearchSeconds;
                _repathTimer = 0f;
                if (alertMark != null) alertMark.Show();
            }
            return true;
        }

        /// <summary>Sends an unsuspecting guard to look at a noise.</summary>
        public void Distract(Vector3 point, float seconds)
        {
            if (CurrentState != GuardState.Patrol || _errand == Errand.Alerted || Sensor.IsDetectingPlayer)
            {
                return;
            }
            _errand = Errand.Investigate;
            _errandPoint = point;
            _errandTimer = seconds;
            if (alertMark != null) alertMark.Show();
            PlanPathTo(HoldsPosition || IsBoss ? transform.position : point);
        }

        /// <summary>Walks back to the post along the floor plan, never through walls.</summary>
        protected void ReturnToPost()
        {
            _errand = Errand.Returning;
            PlanPathTo(_spawnPosition);
        }

        /// <summary>Goes to where someone was, looks all round, then walks home.</summary>
        protected void SearchFor(Vector3 point)
        {
            if (CurrentState == GuardState.Dead || _errand == Errand.Alerted)
            {
                return;
            }
            _errand = Errand.Search;
            _errandPoint = point;
            _replanSearch = true;
            _lookTime = 0f;
            CurrentState = GuardState.Suspicious;
            if (alertMark != null) alertMark.Show();
        }

        private void Search(float deltaTime)
        {
            CurrentState = GuardState.Suspicious;
            if (_replanSearch)
            {
                _replanSearch = false;
                PlanPathTo(HoldsPosition ? transform.position : _errandPoint);
            }

            if (_lookTime <= 0f)
            {
                if (_pathIndex < _path.Count)
                {
                    RotateTowardPosition(_path[_pathIndex], SearchTurnSpeed, deltaTime);
                    if (FollowPath(2.6f, false, deltaTime)) return;
                }
                Vector3 toward = _errandPoint - transform.position;
                toward.y = 0f;
                _lookYaw = HoldsPosition && toward.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(toward).eulerAngles.y
                    : transform.eulerAngles.y;
            }

            _lookTime += deltaTime;
            int look = (int)(_lookTime / LookSeconds);
            if (look >= LookAngles.Length)
            {
                ReturnToPost();
                return;
            }
            RotateToward(Quaternion.Euler(0f, _lookYaw + LookAngles[look], 0f), SearchTurnSpeed, deltaTime);
        }

        // Chasing, investigating and going home. False leaves the guard to its normal behaviour,
        // which is also how it attacks a player it can see while on an errand.
        private bool RunErrand(float deltaTime)
        {
            if (_errand == Errand.None)
            {
                return false;
            }
            if (Sensor.IsDetectingPlayer)
            {
                if (_errand == Errand.Investigate) _errand = Errand.Returning;
                if (_errand == Errand.Search && Sensor.PlayerTransform != null)
                {
                    // Found them: should they slip away, look there next.
                    _errandPoint = Sensor.PlayerTransform.position;
                    _replanSearch = true;
                    _lookTime = 0f;
                }
                _repathTimer = 0f; // plan afresh the moment sight is lost
                return false;
            }

            switch (_errand)
            {
                case Errand.Alerted:
                    CurrentState = GuardState.Suspicious;
                    if (AlarmNet.Active)
                    {
                        _errandTimer = SearchSeconds;
                        _repathTimer -= deltaTime;
                        if (_repathTimer <= 0f)
                        {
                            _repathTimer = RepathInterval;
                            PlanPathTo(AlarmNet.LastSeen);
                        }
                    }
                    else
                    {
                        _errandTimer -= deltaTime;
                        if (_errandTimer <= 0f) ReturnToPost();
                    }
                    if (!FollowPath(settings != null ? settings.chaseMoveSpeed : 2.2f, true, deltaTime))
                    {
                        transform.Rotate(0f, 90f * deltaTime, 0f);
                    }
                    break;

                case Errand.Investigate:
                    CurrentState = GuardState.Patrol;
                    if (HoldsPosition || IsBoss)
                    {
                        RotateTowardPosition(_errandPoint, LookTurnSpeed, deltaTime);
                        _errandTimer -= deltaTime;
                    }
                    else if (!FollowPath(2f, true, deltaTime))
                    {
                        RotateTowardPosition(_errandPoint, LookTurnSpeed, deltaTime);
                        _errandTimer -= deltaTime;
                    }
                    if (_errandTimer <= 0f) ReturnToPost();
                    break;

                case Errand.Search:
                    Search(deltaTime);
                    break;

                case Errand.Returning:
                    CurrentState = GuardState.Patrol;
                    if (!FollowPath(1.6f, true, deltaTime))
                    {
                        _errand = Errand.None;
                        _currentWaypointIndex = 0;
                        _lookIndex = 0;
                    }
                    break;
            }
            return true;
        }

        protected void PlanPathTo(Vector3 destination)
        {
            _pathIndex = 0;
            NavGrid grid = NavGrid.At(transform.position);
            if (grid == null || !grid.TryFindPath(transform.position, ClampToRoom(destination), _path))
            {
                _path.Clear();
            }
        }

        /// <summary>Picks a random reachable spot to wander to.</summary>
        protected void PlanRandomPath(float radius)
        {
            _pathIndex = 0;
            NavGrid grid = NavGrid.At(transform.position);
            if (grid == null || !grid.TryGetRandomPath(transform.position, radius, _path)
                || (ClampToRoom(_path[_path.Count - 1]) - _path[_path.Count - 1]).sqrMagnitude > 0.01f)
            {
                _path.Clear();
            }
        }

        /// <summary>Moves along the current path. Returns false once there is nowhere left to go.</summary>
        protected bool FollowPath(float speed, bool faceMovement, float deltaTime)
        {
            while (_pathIndex < _path.Count)
            {
                Vector3 target = new Vector3(_path[_pathIndex].x, transform.position.y, _path[_pathIndex].z);
                if ((target - transform.position).sqrMagnitude <= 0.01f)
                {
                    _pathIndex++;
                    continue;
                }

                if (faceMovement)
                {
                    RotateTowardPosition(target, deltaTime);
                }
                transform.position = Vector3.MoveTowards(transform.position, target, speed * deltaTime);
                UpdateAnimatorSpeed(1f);
                return true;
            }

            UpdateAnimatorSpeed(0f);
            return false;
        }

        /// <summary>True while any guard has noticed something and not yet settled down.</summary>
        public static bool AnyoneAware
        {
            get
            {
                if (AlarmNet.Active) return true;
                foreach (GuardBase guard in All)
                {
                    if (guard.CurrentState != GuardState.Dead && guard.Sensor != null
                        && (guard.IsAlerted || guard.Sensor.IsDetectingPlayer
                            || (guard.CurrentState != GuardState.Patrol && !guard.IsSearching)))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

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
            _hitsLeft -= Mathf.Max(1, damage);
            if (_hitsLeft <= 0)
            {
                _hitsLeft = 0;
                RefreshPips();
                bool stealth = _struckUnaware;
                CompleteKill();
                if (stealth) GameEvents.RaiseStealthKill();
                return;
            }

            RefreshPips();
            KnockBack();
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.95f, 0.78f, 0.25f, 1f), 6, 0.45f);
        }

        // Surviving a hit throws the guard clear, untouchable for a moment and fully aware of the
        // attacker, so one ambush cannot be followed straight by another.
        private void KnockBack()
        {
            _reactTimer = ReactSeconds;
            _errand = Errand.None;
            CurrentState = GuardState.Suspicious;
            SetTargetRingActive(false);
            UpdateAnimatorSpeed(0f, instant: true);
            _knockStart = transform.position;
            _knockEnd = KnockbackPoint();
            if (alertMark != null) alertMark.Show();
            if (animator != null) animator.SetTrigger(AnimHitHash);
            OnStaggered();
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
                Vector3 end = ClampToRoom(transform.position + direction * reach);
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
            float elapsed = ReactSeconds - _reactTimer;
            _reactTimer -= deltaTime;
            if (elapsed < KnockbackSeconds)
            {
                float t = Mathf.Clamp01((elapsed + deltaTime) / KnockbackSeconds);
                transform.position = Vector3.Lerp(_knockStart, _knockEnd, 1f - (1f - t) * (1f - t));
            }
            RotateTowardPosition(_hitFrom, 720f, deltaTime); // spins round to face whoever did it

            if (_reactTimer > 0f) return;
            _reactTimer = 0f;
            Sensor.ResetSensor();
            if (!(AlarmNet.Active && Alert())) SearchFor(_hitFrom);
            Sensor.EvaluateVisionImmediate();
        }

        // A fallen comrade puts a guard on edge: it goes to look, and raises the alarm faster.
        private void LookForBodies(float deltaTime)
        {
            _bodyCheckTimer -= deltaTime;
            if (_bodyCheckTimer > 0f || !Sensor.enabled) return;
            _bodyCheckTimer = BodyCheckInterval;

            foreach (GuardBase other in All)
            {
                if (!other.HasBody || !InView(other.transform.position) || !_seenBodies.Add(other)) continue;
                SearchFor(other.transform.position);
                return;
            }
        }

        private bool InView(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            float range = Sensor.EffectiveVisionRange;
            return offset.sqrMagnitude <= range * range
                && Vector3.Angle(transform.forward, offset) <= Sensor.VisionHalfAngle
                && Sensor.HasLineOfSight(point);
        }

        protected virtual void OnStaggered() { }

        private void RefreshPips()
        {
            if (hitPips != null)
            {
                hitPips.gameObject.SetActive(maxHits > 1 && _hitsLeft > 0);
                hitPips.text = new string('I', Mathf.Max(0, _hitsLeft));
            }
        }

        /// <summary>Keeps post and path in step when endless mode moves the world back to the origin.</summary>
        public void ShiftOrigin(Vector3 delta)
        {
            _knockStart += delta;
            _knockEnd += delta;
            _hitFrom += delta;
            _spawnPosition += delta;
            _errandPoint += delta;
            for (int i = 0; i < _path.Count; i++) _path[i] += delta;
        }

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

        /// <summary>One hit from range: chain blink, a reflected shot, a bomb or a super attack.</summary>
        public void ForceInstantBackstabKill(PlayerController attacker, int damage = 1, Vector3? from = null)
        {
            if (CurrentState == GuardState.Dead || _isDying)
            {
                return;
            }

            if (attacker != null)
            {
                attacker.PlayKillStrike(transform.position);
            }
            _struckUnaware = false;
            _hitFrom = from ?? (Player != null ? Player.transform.position : transform.position);
            TakeHit(damage);
        }

        public void SetVisionCulled(bool culled)
        {
            if (CurrentState == GuardState.Dead)
            {
                return;
            }

            if (Sensor != null)
            {
                if (culled) Sensor.ResetSensor();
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
            _errand = Errand.None;
            _path.Clear();
            _pathIndex = 0;
            _hitsLeft = maxHits;
            _reactTimer = 0f;
            _leftBody = false;
            _bodyCheckTimer = 0f;
            _seenBodies.Clear();
            _replanSearch = false;
            _lookTime = 0f;
            RefreshPips();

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
            _lastPosition = transform.position;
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

        /// <summary>Stops the walk cycle at once; otherwise it follows movement by itself.</summary>
        protected void UpdateAnimatorSpeed(float speed, bool instant = false)
        {
            if (animator != null && instant) animator.SetFloat(AnimSpeedHash, speed);
        }

        public bool IsPlayerInBackArcAndRange()
        {
            if (Player == null || Player.IsDead)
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
            if (Player.IsHidden && _hitsLeft >= maxHits)
            {
                return Sensor.HasClearStrike(Player.transform.position);
            }

            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f || toPlayer.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            float dot = Vector3.Dot(flatForward.normalized, toPlayer.normalized);
            return (dot <= BackArcDotThreshold || IsOpenFromAnySide) && Sensor.HasClearStrike(Player.transform.position);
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
            _struckUnaware = !AnyoneAware; // nobody, the victim included, is on to the player
            if (Player != null) _hitFrom = Player.transform.position;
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
                TakeHit(1);
            }
        }

        protected void ResetDyingState()
        {
            _isDying = false;
            _killWindUpTimer = 0f;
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
