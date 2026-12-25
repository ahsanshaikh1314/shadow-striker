using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>
    /// A machine that sits still, sweeps its eye to and fro and fires on sight. It cannot be killed;
    /// some have a floor switch that powers them down.
    /// </summary>
    [RequireComponent(typeof(VisionSensor))]
    public class TurretHazard : MonoBehaviour, IResettable
    {
        private const float SweepAngle = 45f;
        private const float SweepSpeed = 40f;
        private const float EndPause = 0.8f;
        private const float LockTime = 0.6f;
        private const float FireInterval = 0.7f;

        [SerializeField] private VisionConeVisual cone;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private WeaponSettings weapon;
        [SerializeField] private Transform muzzle;
        [Tooltip("What stays put while the rest turns.")]
        [SerializeField] private Transform stand;
        [SerializeField] private Material telegraphMaterial;

        private VisionSensor _sensor;
        private Quaternion _baseRotation;
        private AttackTelegraph _aim;
        private float _angle;
        private float _direction = 1f;
        private float _firstDirection = 1f;
        private float _pause;
        private float _lock;
        private float _cooldown;
        private float _offTimer;

        public bool IsOff => _offTimer > 0f;
        /// <summary>True while any turret has the player in its sights.</summary>
        public static bool AnyTracking => _tracking > 0;
        private static int _tracking;
        private bool _isTracking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTracking() => _tracking = 0;

        private void SetTracking(bool value)
        {
            if (value == _isTracking) return;
            _isTracking = value;
            _tracking += value ? 1 : -1;
        }

        private void Awake()
        {
            _sensor = GetComponent<VisionSensor>();
            _baseRotation = transform.rotation;
        }

        private void Start()
        {
            GameManager.Instance?.RegisterResettable(this);
            if (projectilePrefab != null) Projectile.Prewarm(projectilePrefab, 4);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            if (_offTimer > 0f)
            {
                _offTimer -= Time.deltaTime;
                if (_offTimer <= 0f) SetPowered(true);
                return;
            }

            if (_sensor.IsDetectingPlayer && _sensor.PlayerTransform != null)
            {
                Engage(_sensor.PlayerTransform.position);
                return;
            }

            _lock = 0f;
            SetTracking(false);
            if (_aim != null) _aim.Hide();
            Sweep();
        }

        private void Engage(Vector3 target)
        {
            SetTracking(true);
            if (_lock <= 0f) GameEvents.RaisePlayerSpotted();
            _lock += Time.deltaTime;

            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            if (telegraphMaterial != null)
            {
                if (_aim == null) _aim = AttackTelegraph.Create(name + "_Aim", telegraphMaterial);
                _aim.Lane(transform.position, toTarget, toTarget.magnitude, 0.14f);
            }

            _cooldown -= Time.deltaTime;
            if (_lock >= LockTime && _cooldown <= 0f && projectilePrefab != null)
            {
                _cooldown = FireInterval;
                Vector3 from = muzzle != null ? muzzle.position : transform.position + Vector3.up;
                Vector3 aim = target - from;
                aim.y = 0f;
                Projectile.Spawn(projectilePrefab, from, aim, weapon);
            }
        }

        private void Sweep()
        {
            if (_pause > 0f)
            {
                _pause -= Time.deltaTime;
                return;
            }

            _angle += _direction * SweepSpeed * Time.deltaTime;
            if (Mathf.Abs(_angle) >= SweepAngle)
            {
                _angle = Mathf.Sign(_angle) * SweepAngle;
                _direction = -_direction;
                _pause = EndPause;
            }
            transform.rotation = _baseRotation * Quaternion.Euler(0f, _angle, 0f);
            if (stand != null) stand.rotation = _baseRotation;
        }

        /// <summary>Cuts the power for a while; pass float.MaxValue to leave it off.</summary>
        public void PowerDown(float seconds)
        {
            _offTimer = Mathf.Max(_offTimer, seconds);
            SetPowered(false);
        }

        private void SetPowered(bool on)
        {
            SetTracking(false);
            _sensor.ResetSensor();
            _sensor.enabled = on;
            if (cone != null)
            {
                cone.SetVisible(on);
                cone.enabled = on;
            }
            if (!on && _aim != null) _aim.Hide();
        }

        /// <summary>Call after endless mode has put a room in place; a mirrored one sweeps the other way first.</summary>
        public void Rebase(bool mirrored = false)
        {
            _baseRotation = transform.rotation;
            _firstDirection = mirrored ? -1f : 1f;
        }

        private void OnDisable()
        {
            SetTracking(false);
            if (_aim != null) _aim.Hide();
        }

        public void ResetState()
        {
            _angle = 0f;
            _direction = _firstDirection;
            _pause = 0f;
            _lock = 0f;
            _cooldown = 0f;
            _offTimer = 0f;
            transform.rotation = _baseRotation;
            if (stand != null) stand.rotation = _baseRotation;
            SetPowered(true);
        }
    }
}
