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
    /// target ring display, kill wind-up and death.
    /// </summary>
    [RequireComponent(typeof(VisionSensor))]
    public abstract partial class GuardBase : MonoBehaviour, IResettable
    {
        private static readonly int AnimHitHash = Animator.StringToHash("Hit");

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
        [Tooltip("The golden ring under a champion in endless mode.")]
        [SerializeField] private GameObject eliteRing;

        /// <summary>Every enabled guard, for the alarm, the chime and super attacks.</summary>
        public static readonly List<GuardBase> All = new List<GuardBase>();

        private readonly List<Vector3> _path = new List<Vector3>();
        private Errand _errand;
        private Vector3 _errandPoint;
        private int _pathIndex;
        private int _hitsLeft = 1;   // health points in a run, one hit in the tutorial
        private int _fullHealth = 1;
        private int _pendingDamage = 1;
        private bool _ambushed;
        private bool _byBlade;       // struck by the blade itself, not by something it set off
        private int _extraTaken;
        private float _stunTimer;
        private float _blowWait; // until the next blow of the blade can begin
        private float _reactTimer;
        private Vector3 _knockStart;
        private Vector3 _knockEnd;
        private bool _leftBody;
        private float _bodyCheckTimer;
        private readonly HashSet<GuardBase> _seenBodies = new HashSet<GuardBase>();
        private Vector3 _hitFrom;
        private Vector3 _lastPosition;
        private float _lastYaw;
        private float _turnRate;  // degrees a second, to the right
        private float _lead;
        private float _lookTime;
        private bool _replanSearch;
        private bool _crowded;
        private bool _struckUnaware;
        private bool _armoured;
        private float _aboutFace; // degrees that tip a half turn to one side; the tutorial leaves it to chance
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
        public bool IsArmoured => _armoured;
        /// <summary>A champion: far tougher, and worth more. Endless mode only.</summary>
        public bool IsElite { get; private set; }
        /// <summary>Health points this kind has in endless mode's first room.</summary>
        public virtual int KindHealth => settings != null ? settings.healthPoints : 100;
        public virtual int XpValue => settings != null ? settings.xpValue : 20;
        /// <summary>A dead guard still lying where others can find it.</summary>
        public bool HasBody => CurrentState == GuardState.Dead && _leftBody;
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

        private HitFlash _look;

        protected virtual void Awake()
        {
            Sensor = GetComponent<VisionSensor>();
            _look = GetComponent<HitFlash>();
            if (settings != null)
            {
                Sensor.SetSettings(settings);
            }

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

        protected abstract void UpdateGuardBehavior(float deltaTime);
        /// <summary>True on frames where the guard actually moved.</summary>
        protected bool IsWalking { get; private set; }
        /// <summary>True during a swing, dash or shout, whose pose must not give way to walking.</summary>
        protected virtual bool HoldsPose => false;
        protected virtual void OnResetGuard() { }

        /// <summary>The golden ring that champions wear and a boss shows while it is open.</summary>
        protected void ShowGoldRing(bool show)
        {
            if (eliteRing != null) eliteRing.SetActive(show);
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
