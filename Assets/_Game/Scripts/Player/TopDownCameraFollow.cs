using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Fixed angled follow camera for tall portrait levels. Tune it in CameraConfig.
    /// </summary>
    public class TopDownCameraFollow : MonoBehaviour, IResettable
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetLookOffset = new Vector3(0f, 0.8f, 1.2f);

        // Angle, distance and field of view live in CameraConfig.
        [SerializeField] private float referenceAspect = 9f / 16f;

        /// <summary>0 to 1: falls back and rises a little to show what is coming up behind.</summary>
        public float LookBack { get; set; }

        private Vector3 _smoothVelocity;
        private Camera _camera;
        private Vector3 _basePosition;
        private float _shakeAmplitude;
        private float _shakeDuration;
        private float _shakeRemaining;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (target == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag(GameTagsAndLayers.TagPlayer);
                if (playerObj != null)
                {
                    target = playerObj.transform;
                }
            }
        }

        private void Start()
        {
            GameManager.Instance?.RegisterResettable(this);
            SnapToTarget();
        }

        private void LateUpdate()
        {
            ApplyResponsiveFov();

            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = ComputeDesiredPosition();
            _basePosition = CameraConfig.FollowSmoothTime > 0f
                ? Vector3.SmoothDamp(_basePosition, desiredPosition, ref _smoothVelocity, CameraConfig.FollowSmoothTime)
                : desiredPosition;
            transform.position = _basePosition + ComputeShakeOffset();

            transform.rotation = Quaternion.Euler(CameraConfig.PitchAngle, 0f, 0f);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            SnapToTarget();
        }

        public void ApplyOriginShift(Vector3 delta)
        {
            // The smoothed place too: left behind, the camera would swing back to it and return.
            _basePosition += delta;
            transform.position += delta;
        }

        public void ResetState()
        {
            SnapToTarget();
        }

        public void Shake(float amplitude, float duration)
        {
            _shakeAmplitude = amplitude;
            _shakeDuration = duration;
            _shakeRemaining = duration;
        }

        public void SnapToTarget()
        {
            ApplyResponsiveFov();
            if (target == null)
            {
                return;
            }

            _smoothVelocity = Vector3.zero;
            _shakeRemaining = 0f;
            _basePosition = ComputeDesiredPosition();
            transform.position = _basePosition;
            transform.rotation = Quaternion.Euler(CameraConfig.PitchAngle, 0f, 0f);
        }

        private void ApplyResponsiveFov()
        {
            if (_camera == null || _camera.aspect <= 0.01f)
            {
                return;
            }

            // Preserve horizontal framing on narrow portrait phones (e.g. 20:9)
            if (_camera.aspect < referenceAspect)
            {
                float refHalfRad = CameraConfig.FieldOfView * 0.5f * Mathf.Deg2Rad;
                float targetHorizHalfTan = Mathf.Tan(refHalfRad) * referenceAspect;
                float adjustedVertRad = 2f * Mathf.Atan(targetHorizHalfTan / _camera.aspect);
                _camera.fieldOfView = Mathf.Clamp(adjustedVertRad * Mathf.Rad2Deg, CameraConfig.FieldOfView, 72f);
            }
            else
            {
                _camera.fieldOfView = CameraConfig.FieldOfView;
            }
        }

        private Vector3 ComputeShakeOffset()
        {
            if (_shakeRemaining <= 0f)
            {
                return Vector3.zero;
            }

            // Unscaled so the shake still plays during hit-stop.
            _shakeRemaining -= Time.unscaledDeltaTime;
            float strength = _shakeAmplitude * Mathf.Clamp01(_shakeRemaining / _shakeDuration);
            Vector2 jitter = Random.insideUnitCircle * strength;
            return transform.right * jitter.x + transform.up * jitter.y;
        }

        private Vector3 ComputeDesiredPosition()
        {
            float rad = CameraConfig.PitchAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                0f,
                Mathf.Sin(rad) * CameraConfig.FollowDistance,
                -Mathf.Cos(rad) * CameraConfig.FollowDistance);

            offset += new Vector3(0f, 1.4f, -2.6f) * Mathf.Clamp01(LookBack);
            return target.position + targetLookOffset + offset;
        }
    }
}
