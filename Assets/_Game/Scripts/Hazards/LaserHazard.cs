using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>
    /// Static or oscillating laser beam hazard that triggers instant fail on player contact.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LaserHazard : MonoBehaviour, IResettable
    {
        [Header("Oscillation (Section 13.3)")]
        [SerializeField] private bool isOscillating;
        [SerializeField] private Vector3 oscillationOffset = new Vector3(2.5f, 0f, 0f);
        [SerializeField] [Min(0.2f)] private float oscillationPeriod = 2.0f;
        [SerializeField] private float phaseOffsetSeconds;
        [SerializeField] private bool useCustomCurve;
        [SerializeField] private AnimationCurve oscillationCurve = AnimationCurve.EaseInOut(0f, -1f, 1f, 1f);

        public const int Damage = 35;

        [Header("Alarm lasers (later levels and endless zones)")]
        [SerializeField] private bool alarm;
        [SerializeField] private Material plainMaterial;
        [SerializeField] private Material alarmMaterial;

        private Vector3 _startPosition;
        private float _elapsed;
        private Collider _collider;
        private Renderer[] _renderers;
        private float _empDisableTimer;
        private float _swing = 1f;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _startPosition = transform.position;
        }

        private void Start()
        {
            GameManager.Instance?.RegisterResettable(this);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            if (_empDisableTimer > 0f)
            {
                _empDisableTimer -= Time.deltaTime;
                if (_empDisableTimer <= 0f)
                {
                    SetBeamActive(true);
                }
            }

            if (!isOscillating)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            float time = _elapsed + phaseOffsetSeconds;

            float wave;
            if (useCustomCurve)
            {
                float pingPong = Mathf.PingPong(time / (oscillationPeriod * 0.5f), 1f);
                wave = oscillationCurve.Evaluate(pingPong);
            }
            else
            {
                wave = Mathf.Sin((time / oscillationPeriod) * Mathf.PI * 2f);
            }

            transform.position = _startPosition + oscillationOffset * (wave * _swing);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            if (other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                PlayerController player = other.GetComponentInParent<PlayerController>();
                if (player == null) return;
                player.TakeDamage(Damage);
                if (alarm)
                {
                    ShadowStrike.Guards.AlarmNet.Raise(player.transform.position, player.transform.position);
                }
            }
        }

        /// <summary>Alarm beams are purple and call the guards when touched.</summary>
        public void SetAlarm(bool value)
        {
            alarm = value;
            Material material = value ? alarmMaterial : plainMaterial;
            if (material == null) return;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == plainMaterial || r.sharedMaterial == alarmMaterial) r.sharedMaterial = material;
            }
        }

        public void ShiftOrigin(Vector3 delta) => _startPosition += delta;

        /// <summary>Sweeps the other way first, for a room built left to right reversed.</summary>
        public void SetMirrored(bool mirrored) => _swing = mirrored ? -1f : 1f;

        public void RebindStartPosition(Vector3 worldPos)
        {
            _startPosition = worldPos;
            _elapsed = 0f;
            transform.position = worldPos;
        }

        public void TriggerEmpDisable(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }
            _empDisableTimer = Mathf.Max(_empDisableTimer, duration);
            SetBeamActive(false);
        }

        public void ResetState()
        {
            _elapsed = 0f;
            _empDisableTimer = 0f;
            SetBeamActive(true);
            transform.position = _startPosition;
        }

        private void SetBeamActive(bool active)
        {
            if (_collider != null)
            {
                _collider.enabled = active;
            }
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].enabled = active;
                    }
                }
            }
        }
    }
}
