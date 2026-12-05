using ShadowStrike.Core;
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

        private Vector3 _startPosition;
        private float _elapsed;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            col.isTrigger = true;
            _startPosition = transform.position;
        }

        private void Start()
        {
            GameManager.Instance?.RegisterResettable(this);
        }

        private void Update()
        {
            if (!isOscillating)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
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

            transform.position = _startPosition + oscillationOffset * wave;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            if (other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                GameManager.Instance?.TriggerFail(FailReason.LaserContact);
            }
        }

        public void ResetState()
        {
            _elapsed = 0f;
            transform.position = _startPosition;
        }
    }
}
