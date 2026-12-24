using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Fixed angled top-down follow camera (55-65 deg pitch) tuned for tall portrait levels.
    /// </summary>
    public class TopDownCameraFollow : MonoBehaviour, IResettable
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetLookOffset = new Vector3(0f, 0.8f, 1.2f);

        [Header("Framing (Section 2)")]
        [Range(55f, 65f)] [SerializeField] private float pitchAngle = 60f;
        [Min(5f)] [SerializeField] private float followDistance = 15f;
        [Min(0f)] [SerializeField] private float followSmoothTime = 0.07f;
        [SerializeField] private float baseVerticalFov = 50f;
        [SerializeField] private float referenceAspect = 9f / 16f;

        private Vector3 _smoothVelocity;
        private Camera _camera;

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
            transform.position = followSmoothTime > 0f
                ? Vector3.SmoothDamp(transform.position, desiredPosition, ref _smoothVelocity, followSmoothTime)
                : desiredPosition;

            transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            SnapToTarget();
        }

        public void ApplyOriginShift(Vector3 delta)
        {
            transform.position += delta;
        }

        public void ResetState()
        {
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            ApplyResponsiveFov();
            if (target == null)
            {
                return;
            }

            _smoothVelocity = Vector3.zero;
            transform.position = ComputeDesiredPosition();
            transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);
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
                float refHalfRad = baseVerticalFov * 0.5f * Mathf.Deg2Rad;
                float targetHorizHalfTan = Mathf.Tan(refHalfRad) * referenceAspect;
                float adjustedVertRad = 2f * Mathf.Atan(targetHorizHalfTan / _camera.aspect);
                _camera.fieldOfView = Mathf.Clamp(adjustedVertRad * Mathf.Rad2Deg, baseVerticalFov, 72f);
            }
            else
            {
                _camera.fieldOfView = baseVerticalFov;
            }
        }

        private Vector3 ComputeDesiredPosition()
        {
            float rad = pitchAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                0f,
                Mathf.Sin(rad) * followDistance,
                -Mathf.Cos(rad) * followDistance);

            return target.position + targetLookOffset + offset;
        }
    }
}
