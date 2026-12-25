using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// Shared vision sensor (distance, angle, and obstacle line-of-sight) used by all guard types.
    /// Vision checks are staggered across FixedUpdate ticks to keep mobile performance near 30 FPS.
    /// </summary>
    public class VisionSensor : MonoBehaviour
    {
        [SerializeField] private GuardSettings settings;
        [SerializeField] private LayerMask obstacleLayerMask;
        [SerializeField] private float fallbackVisionRange = 8f;
        [SerializeField] private float fallbackVisionHalfAngle = 35f;
        [SerializeField] private float fallbackEyeHeight = 1.2f;
        [SerializeField] private int fallbackStaggerInterval = 5;

        private static int _nextGuardIndex;

        private PlayerController _player;
        private int _staggerOffset;
        private int _tickCounter;
        private bool _rawDetection;

        public float VisionRange => settings != null ? settings.visionRange : fallbackVisionRange;
        public float EffectiveVisionRange => VisionRange * RunModifiers.Active.VisionRangeMultiplier;
        public float VisionHalfAngle => settings != null ? settings.visionHalfAngle : fallbackVisionHalfAngle;
        public float EyeHeight => settings != null ? settings.eyeHeight : fallbackEyeHeight;
        public int StaggerInterval => Mathf.Max(1, settings != null ? settings.visionStaggerInterval : fallbackStaggerInterval);
        public LayerMask ObstacleLayerMask => obstacleLayerMask;

        /// <summary>
        /// Returns true only when all geometric/LOS checks pass and the player is not currently hidden.
        /// </summary>
        public bool IsDetectingPlayer
        {
            get
            {
                if (Lured) return true;
                if (_player == null || _player.IsDead || _player.IsHidden)
                {
                    return false;
                }
                return _rawDetection;
            }
        }

        public Transform PlayerTransform => Lured ? Decoy : _player != null ? _player.transform : null;

        /// <summary>Something that passes for the player, such as an afterimage; whoever can see it goes for it.</summary>
        public Transform Decoy { get; set; }
        private bool Lured => Decoy != null && Decoy.gameObject.activeInHierarchy && HasLineOfSight(Decoy.position);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGuardCounter()
        {
            _nextGuardIndex = 0;
        }

        private void Awake()
        {
            if (obstacleLayerMask.value == 0)
            {
                int layer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
                if (layer >= 0)
                {
                    obstacleLayerMask = 1 << layer;
                }
            }

            _staggerOffset = _nextGuardIndex++;
            _tickCounter = _staggerOffset % StaggerInterval;
        }

        private void Start()
        {
            ResolvePlayer();
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                _rawDetection = false;
                return;
            }

            if (_player == null)
            {
                ResolvePlayer();
                if (_player == null)
                {
                    _rawDetection = false;
                    return;
                }
            }

            _tickCounter++;
            if (_tickCounter >= StaggerInterval)
            {
                _tickCounter = 0;
                _rawDetection = EvaluateVision();
            }
        }

        public void SetSettings(GuardSettings newSettings)
        {
            settings = newSettings;
            _tickCounter = _staggerOffset % StaggerInterval;
        }

        public void ResetSensor()
        {
            _rawDetection = false;
            _tickCounter = _staggerOffset % StaggerInterval;
        }

        public bool EvaluateVisionImmediate()
        {
            if (_player == null)
            {
                ResolvePlayer();
            }
            _rawDetection = EvaluateVision();
            return IsDetectingPlayer;
        }

        private bool EvaluateVision()
        {
            if (_player == null || _player.IsDead || _player.IsHidden)
            {
                return false;
            }

            Vector3 guardPos = transform.position;
            Vector3 playerPos = _player.transform.position;

            float range = EffectiveVisionRange;
            Vector3 toPlayer = playerPos - guardPos;
            if (toPlayer.sqrMagnitude > range * range)
            {
                return false;
            }

            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            Vector3 flatToPlayer = toPlayer;
            flatToPlayer.y = 0f;

            if (flatToPlayer.sqrMagnitude > 0.0001f && flatForward.sqrMagnitude > 0.0001f)
            {
                float angle = Vector3.Angle(flatForward, flatToPlayer);
                if (angle > VisionHalfAngle)
                {
                    return false;
                }
            }

            return HasLineOfSight(playerPos);
        }

        /// <summary>
        /// True when no Obstacle sits between this guard's eyes and the same height above the target.
        /// </summary>
        public bool HasLineOfSight(Vector3 targetPosition)
        {
            Vector3 eyePos = transform.position + Vector3.up * EyeHeight;
            Vector3 targetPos = targetPosition + Vector3.up * EyeHeight;
            return !Physics.Linecast(eyePos, targetPos, obstacleLayerMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Line of sight that glass also interrupts: a blade cannot reach through a window.</summary>
        public bool HasClearStrike(Vector3 targetPosition)
        {
            Vector3 lift = Vector3.up * EyeHeight;
            int mask = obstacleLayerMask | LayerMask.GetMask(GameTagsAndLayers.LayerGlass);
            return !Physics.Linecast(transform.position + lift, targetPosition + lift, mask, QueryTriggerInteraction.Ignore);
        }

        private void ResolvePlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(GameTagsAndLayers.TagPlayer);
            if (playerObj != null)
            {
                _player = playerObj.GetComponent<PlayerController>();
            }
        }
    }
}
