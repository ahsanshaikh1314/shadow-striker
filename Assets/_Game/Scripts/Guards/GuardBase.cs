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
    public abstract partial class GuardBase : MonoBehaviour, IResettable
    {
        private static readonly int AnimMovingHash = Animator.StringToHash("Moving");
        private static readonly int AnimMoveXHash = Animator.StringToHash("MoveX");
        private static readonly int AnimMoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int AnimCadenceHash = Animator.StringToHash("Cadence");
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
        [Tooltip("The golden ring under a champion in endless mode.")]
        [SerializeField] private GameObject eliteRing;

        private const float KnockbackDistance = 1.5f; // near enough to be on it again in a step or two
        private const float KnockbackSeconds = 0.18f;
        private const float ReactSeconds = 0.55f; // untouchable this long after surviving a hit
        private const float ReelSeconds = 0.7f;  // time to follow up on a guard that is not thrown clear
        private const float BlowGap = 0.15f;     // between blows on a guard that stays put, so each is seen
        private const float BossExecuteShare = 0.4f; // bosses are finished off that much later than others
        private const float AmbushBonus = 0.3f;  // extra reach when striking from cover
        private const float BodyCheckInterval = 0.2f;
        // A body is easier to notice than a person who is trying not to be.
        private const float BodySenseRadius = 3f;  // all round
        private const float BodyExtraRange = 2f;   // beyond the vision cone
        private const float BodyExtraAngle = 40f;  // either side of the vision cone
        private const float NudgeReach = 0.95f;    // touching
        private const float NudgeSpeed = 1.6f;
        private const float NudgeLeash = 1.5f;     // how far a standing guard can be shoved from its post
        private static readonly float[] KnockbackAngles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f };
        private const float SearchTurnSpeed = 220f;
        private const float SearchMoveSpeed = 2.6f;
        private const float CrowdRadius = 2.5f;    // this near the spot, a guard may settle for standing by
        private const float CrowdGap = 1.3f;       // arm's length from the one in front
        // Ground the running and sidestepping clips cover at their own pace, in metres a second.
        private const float RunClipSpeed = 3.8f;
        private const float SideClipSpeed = 1.7f;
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
        private int _hitsLeft = 1;   // hits in the campaign, health points in endless mode
        private int _fullHealth = 1;
        private int _pendingDamage = 1;
        private bool _ambushed;
        private bool _byBlade;       // struck by the blade itself, not by something it set off
        private int _extraTaken;
        private float _stunTimer;
        private float _blowWait; // until the next blow of the blade can begin
        private float _reactSeconds;
        private float _reactTimer;
        private Vector3 _knockStart;
        private Vector3 _knockEnd;
        private bool _leftBody;
        private float _bodyCheckTimer;
        private readonly HashSet<GuardBase> _seenBodies = new HashSet<GuardBase>();
        private Vector3 _hitFrom;
        private Vector3 _lastPosition;
        private float _stepHeading;
        private float _stepLength;
        private float _lastYaw;
        private float _turnRate;  // degrees a second, to the right
        private float _lead;
        private bool _shuffling;
        private bool _bonesFound;
        private Transform _chest;
        private Transform _head;
        private float _lookTime;
        private float _lookYaw;
        private bool _replanSearch;
        private bool _crowded;
        private bool _struckUnaware;
        private bool _armoured;
        private float _aboutFace; // degrees that tip a half turn to one side; the campaign leaves it to chance
        private Vector3 _visualScale = Vector3.one;

        /// <summary>True for a guard no explosion can hurt, such as a puppet among its own mines.</summary>
        public virtual bool IgnoresBlasts => false;

        protected GameObject VisualRoot => visualRoot;
        protected VisionSensor Sensor { get; private set; }
        protected PlayerController Player { get; private set; }
        protected Animator CharacterAnimator => animator;
        public GuardState CurrentState { get; protected set; } = GuardState.Patrol;
        public bool IsBoss => isBoss;
        /// <summary>True once the guard is dead or its killing blow has started.</summary>
        public bool IsKilledOrDying => (_isDying && _hitsLeft <= _pendingDamage) || CurrentState == GuardState.Dead;
        public int HitsLeft => _hitsLeft;
        public int FullHealth => _fullHealth;
        public bool IsArmoured => maxHits > 1 || _armoured;
        /// <summary>A champion: far tougher, and worth more. Endless mode only.</summary>
        public bool IsElite { get; private set; }
        /// <summary>Health points this kind has in endless mode's first room.</summary>
        public virtual int KindHealth => settings != null ? settings.healthPoints : 100;
        public virtual int XpValue => settings != null ? settings.xpValue : 20;
        /// <summary>True while this guard has no idea anyone is there.</summary>
        public bool IsUnaware => CurrentState == GuardState.Patrol && !IsAlerted && !IsSearching
            && (Sensor == null || !Sensor.IsDetectingPlayer);
        public bool IsAlerted => _errand == Errand.Alerted;
        public bool IsStaggered => _reactTimer > 0f;
        /// <summary>Helpless on its feet, and open from any side.</summary>
        public bool IsStunned => _stunTimer > 0f;
        /// <summary>A dead guard still lying where others can find it.</summary>
        public bool HasBody => CurrentState == GuardState.Dead && _leftBody;
        /// <summary>Hunting whoever struck it.</summary>
        public bool IsSearching => _errand == Errand.Search;
        /// <summary>Gone to see what made a noise.</summary>
        public bool IsInvestigating => _errand == Errand.Investigate;
        /// <summary>Back to its own post or round, with nothing on its mind.</summary>
        public bool IsIdle => _errand == Errand.None;
        /// <summary>Stays at what it went to look at for at least this long. For the tutorial, which allows time.</summary>
        public void KeepLooking(float seconds)
        {
            if (_errand == Errand.Investigate) _errandTimer = Mathf.Max(_errandTimer, seconds);
        }
        /// <summary>
        /// When set, the automatic strike only lands while this says so. The tutorial holds a guard back with it
        /// until what that guard is there to teach has been done.
        /// </summary>
        public System.Func<bool> StrikeRule { get; set; }
        /// <summary>True while nothing can hurt the guard, such as a Ninja mid-dash.</summary>
        public bool IsInvulnerable => _reactTimer > 0f || IsShielded || IsGuarding;
        /// <summary>True while a guard that was just hit cannot be hit again, without being stopped by it.</summary>
        protected virtual bool IsGuarding => false;
        /// <summary>True while not even a lingering harm gets through, as with a Ninja mid-dash.</summary>
        public virtual bool IsShielded => false;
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
        protected float BackArcDotThreshold => settings != null ? settings.backArcDotThreshold : -0.3f;
        // All but at once; a heavier blade takes a little longer.
        protected float KillWindUpDuration => Mathf.Max(0.03f, (settings != null ? settings.killWindUpDuration : 0.06f) * RunModifiers.Active.KillWindUpMultiplier);
        protected float LookTurnSpeed => settings != null ? settings.lookTurnSpeedDegPerSec : 90f;
        protected float LookPauseDuration => settings != null ? settings.lookPauseDuration : 1.6f;

        private HitFlash _look;

        protected virtual void Awake()
        {
            Sensor = GetComponent<VisionSensor>();
            _look = GetComponent<HitFlash>();
            if (settings != null)
            {
                Sensor.SetSettings(settings);
            }

            _fullHealth = maxHits;
            if (visualRoot != null) _visualScale = visualRoot.transform.localScale;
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
            // Skipping the pose off screen saved little and could leave legs stuck at the screen edge.
            if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            CollectWaypointsFromContainerIfEmpty();
        }

        protected virtual void OnEnable() => All.Add(this);

        protected virtual void OnDisable() => All.Remove(this);

        // The legs follow how the guard actually moved, whatever moved it.
        protected virtual void LateUpdate()
        {
            Vector3 moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            float turned = Mathf.DeltaAngle(_lastYaw, transform.eulerAngles.y);
            _lastYaw = transform.eulerAngles.y;
            moved.y = 0f;
            float distance = moved.magnitude;
            if (Time.deltaTime <= 0f || distance > 1.5f) return; // a jump is not a step
            if (animator != null) animator.speed = CurrentState == GuardState.Dead ? 1f : Tempo;

            bool wasWalking = IsWalking;
            float speed = _reactTimer > 0f ? 0f : distance / Time.deltaTime; // thrown back is not walking
            IsWalking = speed > 0.3f;
            if (animator == null || CurrentState == GuardState.Dead) return;

            // Smoothed, so that a flick of aim does not set the feet going; once going they finish the turn.
            _turnRate = Mathf.Lerp(_turnRate, _reactTimer > 0f ? 0f : turned / Time.deltaTime, 1f - Mathf.Exp(-11f * Time.deltaTime));
            _shuffling = !IsWalking && Mathf.Abs(_turnRate) > (_shuffling ? 9f : 24f);
            animator.SetBool(AnimMovingHash, (IsWalking || _shuffling) && !HoldsPose);
            if (IsWalking) Step(moved / distance, speed, wasWalking);
            else if (_shuffling) Shuffle();
            Lead();
        }

        // Turning on the spot takes small steps to the side it turns to.
        private void Shuffle()
        {
            float side = Mathf.Sign(_turnRate), stride = Mathf.Clamp(Mathf.Abs(_turnRate) / 260f, 0.22f, 0.5f);
            _stepHeading = transform.eulerAngles.y + side * 90f;
            _stepLength = Mathf.MoveTowards(_stepLength, stride, 2.5f * Time.deltaTime);
            animator.SetFloat(AnimCadenceHash, Mathf.Clamp(Mathf.Abs(_turnRate) / 95f, 0.75f, 1.35f));
            animator.SetFloat(AnimMoveXHash, side * _stepLength);
            animator.SetFloat(AnimMoveZHash, 0f);
        }

        // The head goes first, then the chest, and the legs follow: what makes a turn look meant.
        private void Lead()
        {
            if (!_bonesFound)
            {
                _bonesFound = true;
                if (animator.isHuman)
                {
                    _chest = animator.GetBoneTransform(HumanBodyBones.Spine);
                    _head = animator.GetBoneTransform(HumanBodyBones.Head);
                }
            }
            _lead = Mathf.Lerp(_lead, HoldsPose ? 0f : Mathf.Clamp(_turnRate * 0.16f, -24f, 24f), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (_chest == null || _head == null || Mathf.Abs(_lead) < 0.3f) return;
            _chest.rotation = Quaternion.AngleAxis(_lead * 0.6f, Vector3.up) * _chest.rotation;
            _head.rotation = Quaternion.AngleAxis(_lead, Vector3.up) * _head.rotation;
        }

        // Going slower takes shorter steps as well as fewer, so the feet neither skate nor float.
        private void Step(Vector3 direction, float speed, bool alreadyWalking)
        {
            speed /= animator.transform.lossyScale.y; // a boss is bigger, and so are its steps
            float sideways = Mathf.Abs(transform.InverseTransformDirection(direction).x);
            float clipSpeed = Mathf.Lerp(RunClipSpeed, SideClipSpeed, Mathf.InverseLerp(0.71f, 1f, sideways));
            float stride = Mathf.Clamp(Mathf.Sqrt(speed / clipSpeed), 0.55f, 1f);
            animator.SetFloat(AnimCadenceHash, Mathf.Clamp(speed / (clipSpeed * stride), 0.6f, 1.5f));

            // Changes of direction ease round the compass; straight across would pass through standing still.
            // The compass is the world's, so a guard that turns while walking keeps its legs in step.
            float heading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float turnRate = Mathf.Max(720f, Mathf.Abs(Mathf.DeltaAngle(_stepHeading, heading)) * 15f);
            _stepHeading = alreadyWalking ? Mathf.MoveTowardsAngle(_stepHeading, heading, turnRate * Time.deltaTime) : heading;
            _stepLength = alreadyWalking ? Mathf.MoveTowards(_stepLength, stride, 3f * Time.deltaTime) : stride;
            float radians = (_stepHeading - transform.eulerAngles.y) * Mathf.Deg2Rad;
            animator.SetFloat(AnimMoveXHash, Mathf.Sin(radians) * _stepLength);
            animator.SetFloat(AnimMoveZHash, Mathf.Cos(radians) * _stepLength);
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
                return;
            }

            if (Player == null)
            {
                ResolvePlayer();
            }

            TickStatus(Time.deltaTime);
            if (CurrentState == GuardState.Dead) return;
            _blowWait -= Time.deltaTime;

            if (_isDying)
            {
                _killWindUpTimer -= Time.deltaTime;
                if (_killWindUpTimer <= 0f) LandStrike();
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

            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                if (_stunTimer <= 0f) ComeRound();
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

            float paced = Time.deltaTime * Tempo; // poison, a slow or a captain change how fast it acts
            if (IsBusy || !RunErrand(paced))
            {
                UpdateGuardBehavior(paced);
            }
            else
            {
                OnErrand();
            }
            if (CurrentState != GuardState.Patrol && !HoldsPose) KeepApart(Time.deltaTime);
            YieldToPlayer(Time.deltaTime);
        }

        // Leaning into a guard shifts it a little, so a doorway is never sealed by someone immovable.
        private void YieldToPlayer(float deltaTime)
        {
            if (Player == null || Player.IsDead) return;
            Vector3 away = transform.position - Player.transform.position;
            away.y = 0f;
            float distance = away.magnitude;
            Vector3 heading = Player.MoveDirection;
            if (distance > NudgeReach || distance < 0.01f || heading.sqrMagnitude < 0.04f) return;
            away /= distance;
            if (Vector3.Dot(heading.normalized, away) < 0.2f) return; // not pushing into it

            // Mostly aside, opposite to where the player is heading, to open a way past.
            Vector3 side = Vector3.Cross(Vector3.up, away);
            if (Vector3.Dot(side, heading) > 0f) side = -side;
            float step = NudgeSpeed * deltaTime;
            if (!TryShove((away * 0.5f + side).normalized * step) && !TryShove((away * 0.5f - side).normalized * step))
            {
                TryShove(away * step);
            }
        }

        private bool TryShove(Vector3 step)
        {
            Vector3 next = ClampToRoom(transform.position + step);
            bool standing = (waypoints == null || waypoints.Count == 0) && _errand == Errand.None;
            if (standing)
            {
                Vector3 fromPost = next - _spawnPosition;
                fromPost.y = 0f;
                if (fromPost.magnitude > NudgeLeash) return false;
            }
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            if ((next - transform.position).sqrMagnitude < 0.000001f
                || Physics.CheckCapsule(next + Vector3.up * 0.5f, next + Vector3.up * 1.4f, 0.38f, walls, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            transform.position = next;
            return true;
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

            // Gentler the smaller the overlap, so a guard squeezed between two others settles instead of shaking.
            Vector3 step = Vector3.ClampMagnitude(push * 8f, 1.5f) * deltaTime;
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            Vector3 next = ClampToRoom(transform.position + step);
            if (!Physics.CheckCapsule(next + Vector3.up * 0.5f, next + Vector3.up * 1.4f, 0.35f, walls, QueryTriggerInteraction.Ignore))
            {
                transform.position = next;
            }
        }

        protected abstract void UpdateGuardBehavior(float deltaTime);
        /// <summary>Runs in place of the normal behaviour while the guard is off searching or hunting.</summary>
        protected virtual void OnErrand() { }
        /// <summary>True on frames where the guard actually moved.</summary>
        protected bool IsWalking { get; private set; }
        /// <summary>True during a swing, dash or shout, whose pose must not give way to walking.</summary>
        protected virtual bool HoldsPose => false;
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
            if (_path.Count > 0 || !RunModifiers.Active.IsEndlessMode || FlatDistance(transform.position, _spawnPosition) < 1.5f) return;

            // Carried into another room, by a dash say, with no way back: this is its post now.
            _spawnPosition = transform.position;
            waypoints.Clear();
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
                if (_pathIndex < _path.Count && !SpotTaken())
                {
                    Vector3 next = _path[_pathIndex];
                    RotateTowardPosition(next, SearchTurnSpeed, deltaTime);
                    if (FollowPath(SearchMoveSpeed * Facing(next), false, deltaTime)) return;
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
                    if (SpotTaken() || !FollowPath(settings != null ? settings.chaseMoveSpeed : 2.2f, true, deltaTime))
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
                    else if (SpotTaken() || !FollowPath(2f, true, deltaTime))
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
                    speed *= Facing(target);
                }
                transform.position = Vector3.MoveTowards(transform.position, target, speed * deltaTime);
                return true;
            }

            return false;
        }

        // When several guards make for one spot, the first takes it and the rest stop round it,
        // rather than shoving one another for it with their legs going every way. Once it has stopped, a
        // guard needs clearly more room to set off again, or it would tremble on the edge of the crowd.
        private bool SpotTaken() => _crowded = InCrowd(_crowded ? 1.35f : 1f);

        private bool InCrowd(float reach)
        {
            if (_pathIndex >= _path.Count) return false;
            Vector3 spot = _path[_path.Count - 1];
            float mine = FlatDistance(transform.position, spot);
            if (mine > CrowdRadius * reach) return false;
            foreach (GuardBase other in All)
            {
                if (other == this || other.CurrentState == GuardState.Dead) continue;
                Vector3 there = other.transform.position;
                if (FlatDistance(there, transform.position) < CrowdGap * reach && FlatDistance(there, spot) < mine) return true;
            }
            return false;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        // A guard comes round before it sets off, instead of gliding backwards: 0 facing away, 1 facing it.
        private float Facing(Vector3 target)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            return Mathf.InverseLerp(100f, 40f, Vector3.Angle(transform.forward, direction));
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
            RefreshPips();
            if (_look != null) _look.Flash();
            if (!HurtByPoison) CharacterVfxHelper.SpawnSparks(transform.position + Vector3.up * 1.1f, transform.position - (Player != null ? Player.transform.position : transform.position), new Color(1f, 0.72f, 0.3f, 1f), _ambushed ? 16 : 9);
            GameEvents.RaiseGuardDamaged(this, damage, _ambushed);
        }

        /// <summary>Endless mode gives each guard health points to suit the room it stands in.</summary>
        public void SetHealth(int points)
        {
            _fullHealth = Mathf.Max(1, points);
            _hitsLeft = _fullHealth;
            RefreshPips();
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

        // The strike that got here usually started the flinch already; a second trigger would wait its turn
        // and replay it over the walk.
        private void Flinch()
        {
            if (animator != null && !animator.GetCurrentAnimatorStateInfo(0).IsName("GetHit")
                && !animator.GetNextAnimatorStateInfo(0).IsName("GetHit"))
            {
                animator.SetTrigger(AnimHitHash);
            }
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

        /// <summary>Sends a guard brought in mid-fight to where the trouble is.</summary>
        public void Hunt(Vector3 point) => SearchFor(point);

        /// <summary>The golden ring that champions wear and a boss shows while it is open.</summary>
        protected void ShowGoldRing(bool show)
        {
            if (eliteRing != null) eliteRing.SetActive(show);
        }

        // Only the guard that sees a fallen comrade is put on alert; it goes to look. No one is called.
        private void LookForBodies(float deltaTime)
        {
            _bodyCheckTimer -= deltaTime;
            // Mid-hunt it has no time for the dead; it will still notice them afterwards.
            if (_bodyCheckTimer > 0f || !Sensor.enabled || _errand == Errand.Alerted) return;
            _bodyCheckTimer = BodyCheckInterval;

            foreach (GuardBase other in All)
            {
                if (!other.HasBody || _seenBodies.Contains(other) || !Notices(other.transform.position)) continue;
                _seenBodies.Add(other);
                SearchFor(other.transform.position);
                return;
            }
        }

        private bool Notices(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            bool near = distance <= BodySenseRadius;
            bool inSight = distance <= Sensor.EffectiveVisionRange + BodyExtraRange
                && Vector3.Angle(transform.forward, offset) <= Sensor.VisionHalfAngle + BodyExtraAngle;
            return (near || inSight) && Sensor.HasLineOfSight(point);
        }

        protected virtual void OnStaggered() { }

        private void RefreshPips()
        {
            if (hitPips != null)
            {
                // Endless mode draws health bars instead.
                bool show = !RunModifiers.Active.IsEndlessMode && maxHits > 1 && _hitsLeft > 0;
                hitPips.gameObject.SetActive(show);
                if (show) hitPips.text = new string('I', _hitsLeft);
            }
        }

        /// <summary>Keeps post and path in step when endless mode moves the world back to the origin.</summary>
        public virtual void ShiftOrigin(Vector3 delta)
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

        /// <summary>
        /// Gives a pooled guard a new post: where it stands, the round it walks (none to stand still), the
        /// turns it makes while standing. It faces about to its right, or in a mirrored room to its left, so
        /// that a round can be learnt. Follow with ResetState.
        /// </summary>
        public void Station(Vector3 position, Quaternion rotation, IReadOnlyList<Transform> round, float[] turns, bool mirrored)
        {
            _aboutFace = mirrored ? 2f : -2f;
            RebindSpawnPose(position, rotation);
            waypointContainer = null;
            waypoints.Clear();
            waypoints.AddRange(round);
            lookHeadings = turns;
        }

        /// <summary>Marks a pooled guard as ordinary, armoured or a champion, which shows in its size.</summary>
        public void SetRank(bool armoured, bool elite)
        {
            SetTrait(EliteTrait.None);
            _armoured = armoured;
            IsElite = elite;
            if (visualRoot != null) visualRoot.transform.localScale = _visualScale * (elite ? 1.3f : armoured ? 1.15f : 1f);
            if (eliteRing != null) eliteRing.SetActive(elite);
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
            if (_look != null) _look.Clear();
            _isDying = false;
            _killWindUpTimer = 0f;
            _currentWaypointIndex = 0;
            _pauseTimer = 0f;
            _lookIndex = 0;
            _lookPauseTimer = LookPauseDuration;
            _errand = Errand.None;
            _path.Clear();
            _pathIndex = 0;
            _hitsLeft = _fullHealth;
            _reactTimer = 0f;
            _stunTimer = 0f;
            _blowWait = 0f;
            _extraTaken = 0;
            _leftBody = false;
            _bodyCheckTimer = 0f;
            _seenBodies.Clear();
            foreach (GuardBase other in All) other._seenBodies.Remove(this); // endless mode brings the same guard back
            _replanSearch = false;
            _crowded = false;
            _lookTime = 0f;
            RefreshPips();
            ClearStatus();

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
            IsWalking = false;
            _lastYaw = transform.eulerAngles.y;
            _turnRate = _lead = 0f;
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

            float dot = Vector3.Dot(flatForward.normalized, toPlayer.normalized);
            IBlade blade = RunModifiers.Active.Blade;
            bool open = dot <= BackArcDotThreshold || RunModifiers.Active.AnySide || IsOpenFromAnySide || IsStunned
                || (blade != null && blade.OpensAnySide(this));
            return open && Sensor.HasClearStrike(Player.transform.position);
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
            TakeHit(damage);
            _byBlade = false;
            RunModifiers.Active.Blade?.Land(this, damage, ambush);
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
                return;
            }

            reached = false;
            Vector3 dir = toTarget.normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            if (_aboutFace != 0f && Quaternion.Angle(transform.rotation, targetRot) > 178f)
            {
                targetRot *= Quaternion.Euler(0f, _aboutFace, 0f);
            }
            RotateToward(targetRot, TurnSpeedDegPerSec, deltaTime);

            transform.position = Vector3.MoveTowards(transform.position, targetPos, PatrolMoveSpeed * Facing(targetPos) * deltaTime);
        }

        private const float EasedTurn = 80f;
        private float _easedSpeed;
        private float _easedAt = -1f;

        private void RotateToward(Quaternion targetRotation, float degreesPerSecond, float deltaTime)
        {
            // A look round eases in and out; anything quicker is a fight, where a turn must keep its full speed.
            if (degreesPerSecond <= EasedTurn)
            {
                float left = Quaternion.Angle(transform.rotation, targetRotation);
                degreesPerSecond = Mathf.Min(degreesPerSecond, 14f + left * 4.5f);
                _easedSpeed = Time.time - _easedAt > 0.1f ? 0f : _easedSpeed; // a new turn starts from rest
                _easedAt = Time.time;
                _easedSpeed = degreesPerSecond = Mathf.Min(degreesPerSecond, _easedSpeed + degreesPerSecond * 5f * deltaTime + 2f);
            }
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
