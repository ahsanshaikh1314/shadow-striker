using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class ShadowStormController : MonoBehaviour, IResettable
    {
        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Transform stormVisualRoot;
        [SerializeField] private Renderer leadingEdgeRenderer;

        private float _stallTimer;
        private bool _pausedForBoss;
        private float _bossClampMaxZ;
        private int _tier = 1;
        private MaterialPropertyBlock _edgePropBlock;
        private Color _baseEdgeColor = new Color(0.95f, 0.16f, 0.22f, 1f);

        public float StormFrontZ { get; private set; }

        private void Awake()
        {
            _edgePropBlock = new MaterialPropertyBlock();
            if (playerController == null && playerTransform != null)
            {
                playerController = playerTransform.GetComponent<PlayerController>();
            }
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<PlayerController>();
                if (playerController != null)
                {
                    playerTransform = playerController.transform;
                }
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
        }

        private void Update()
        {
            if (config == null || playerTransform == null)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            if (_stallTimer > 0f)
            {
                _stallTimer = Mathf.Max(0f, _stallTimer - Time.deltaTime);
            }
            else if (!_pausedForBoss)
            {
                float gap = playerTransform.position.z - StormFrontZ;
                float rubberBand = 1f;
                if (gap > config.stormCatchupGap)
                {
                    rubberBand = config.stormCatchupMult;
                }
                else if (gap < config.stormMercyGap)
                {
                    rubberBand = config.stormMercyMult;
                }

                float baseSpeed = Mathf.Min(
                    config.stormMaxSpeed,
                    config.stormBaseSpeed + (_tier - 1) * config.stormTierSpeedBonus);

                StormFrontZ += baseSpeed * rubberBand * Time.deltaTime;
            }

            if (_pausedForBoss && StormFrontZ > _bossClampMaxZ)
            {
                StormFrontZ = _bossClampMaxZ;
            }

            UpdateVisuals();

            float currentGap = playerTransform.position.z - StormFrontZ;
            float danger01 = Mathf.Clamp01(1f - (currentGap / 14f));
            EndlessEvents.RaiseStormProximityChanged(danger01);

            if (playerTransform.position.z < StormFrontZ && playerController != null && !playerController.IsDead)
            {
                int damage = playerTransform.position.z < (StormFrontZ - config.stormLethalDepth) ? 999 : 25;
                playerController.TakeDamage(damage);
            }
        }

        public void SetTier(int tier)
        {
            _tier = Mathf.Max(1, tier);
        }

        public void SetBossPause(bool paused, float clampMaxZ)
        {
            _pausedForBoss = paused;
            _bossClampMaxZ = clampMaxZ;
            if (paused && StormFrontZ > clampMaxZ)
            {
                StormFrontZ = clampMaxZ;
                UpdateVisuals();
            }
        }

        public void LurchForward(float meters)
        {
            StormFrontZ += Mathf.Max(0f, meters);
            if (_pausedForBoss && StormFrontZ > _bossClampMaxZ)
            {
                StormFrontZ = _bossClampMaxZ;
            }
            UpdateVisuals();
        }

        /// <summary>Brings the storm up to ground that has just been removed.</summary>
        public void AdvanceTo(float z)
        {
            if (_pausedForBoss) z = Mathf.Min(z, _bossClampMaxZ);
            if (z > StormFrontZ)
            {
                StormFrontZ = z;
                UpdateVisuals();
            }
        }

        public void ApplyStall(float seconds)
        {
            _stallTimer = Mathf.Max(_stallTimer, seconds);
        }

        public void ApplyOriginShift(float shiftZ)
        {
            StormFrontZ -= shiftZ;
            if (_pausedForBoss)
            {
                _bossClampMaxZ -= shiftZ;
            }
            UpdateVisuals();
        }

        public void ResetState()
        {
            StormFrontZ = config != null ? config.stormStartZ : -8f;
            _stallTimer = 0f;
            _pausedForBoss = false;
            _bossClampMaxZ = 0f;
            _tier = 1;
            UpdateVisuals();
            EndlessEvents.RaiseStormProximityChanged(0f);
        }

        private void HandleGuardKilled(bool isBoss)
        {
            if (config == null)
            {
                return;
            }

            float stall = config.stormKillStallSeconds + RunModifiers.Active.BonusStormStall;
            _stallTimer += stall;

            float pushback = RunModifiers.Active.StormPushbackOnKill;
            if (pushback > 0f)
            {
                StormFrontZ -= pushback;
                UpdateVisuals();
            }
        }

        private void UpdateVisuals()
        {
            if (stormVisualRoot != null)
            {
                stormVisualRoot.position = new Vector3(0f, 0f, StormFrontZ);
            }

            if (leadingEdgeRenderer != null && _edgePropBlock != null)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 5.5f);
                _edgePropBlock.SetColor(BaseColorProp, _baseEdgeColor * pulse);
                leadingEdgeRenderer.SetPropertyBlock(_edgePropBlock);
            }
        }
    }
}

