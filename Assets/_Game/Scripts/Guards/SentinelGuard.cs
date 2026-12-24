using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// Sentinel guard: patrols waypoints and fills an above-head awareness meter (0.5/s in cone,
    /// 1.0/s decay out of cone). Triggers instant fail when awareness reaches 1.
    /// </summary>
    public class SentinelGuard : GuardBase
    {
        private static readonly int AnimSuspiciousHash = Animator.StringToHash("IsSuspicious");
        private static readonly int AnimAlertHash = Animator.StringToHash("Alert");

        [Header("Sentinel UI (World Space)")]
        [SerializeField] private GameObject meterCanvasRoot;
        [SerializeField] private Image meterFillImage;
        [SerializeField] private Color suspiciousColor = new Color(1f, 0.78f, 0.1f, 1f);
        [SerializeField] private Color alertColor = new Color(1f, 0.2f, 0.15f, 1f);

        private float _awarenessMeter;
        private float _surgeCooldownTimer;
        private Vector3 _lastSeenPosition;
        private Camera _mainCamera;

        private float FillRate => (settings != null ? settings.meterFillRate : 0.5f) * RunModifiers.Active.SentinelFillRateMultiplier;
        private float DecayRate => settings != null ? settings.meterDecayRate : 1.0f;
        private float SuspiciousTurnSpeed => settings != null ? settings.suspiciousTurnSpeedDegPerSec : 60f;

        public float AwarenessMeter => _awarenessMeter;

        protected override void Awake()
        {
            base.Awake();
            _mainCamera = Camera.main;
        }

        private void LateUpdate()
        {
            if (meterCanvasRoot != null && meterCanvasRoot.activeSelf)
            {
                if (_mainCamera == null)
                {
                    _mainCamera = Camera.main;
                }
                if (_mainCamera != null)
                {
                    meterCanvasRoot.transform.rotation = _mainCamera.transform.rotation;
                }
            }
        }

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            bool detecting = Sensor.IsDetectingPlayer;
            if (detecting && Sensor.PlayerTransform != null)
            {
                _lastSeenPosition = Sensor.PlayerTransform.position;
            }

            if (_surgeCooldownTimer > 0f)
            {
                _surgeCooldownTimer -= deltaTime;
            }

            if (detecting)
            {
                _awarenessMeter = Mathf.Clamp01(_awarenessMeter + FillRate * ProximityBoost() * deltaTime);
            }
            else
            {
                _awarenessMeter = Mathf.Clamp01(_awarenessMeter - DecayRate * deltaTime);
            }

            bool wasSuspicious = CurrentState == GuardState.Suspicious;
            CurrentState = _awarenessMeter > 0f ? GuardState.Suspicious : GuardState.Patrol;
            if (!wasSuspicious && CurrentState == GuardState.Suspicious)
            {
                NotifySpotted();
            }

            // A suspicious Sentinel stops and watches the last place it saw the player.
            if (CurrentState == GuardState.Suspicious)
            {
                UpdateAnimatorSpeed(0f);
                RotateTowardPosition(_lastSeenPosition, SuspiciousTurnSpeed, deltaTime);
            }
            else
            {
                UpdatePatrol(deltaTime);
            }
            if (CharacterAnimator != null)
            {
                CharacterAnimator.SetBool(AnimSuspiciousHash, _awarenessMeter > 0.001f);
            }
            RefreshMeterUI();

            if (_awarenessMeter >= 1f)
            {
                if (RunModifiers.Active.NonLethalSentinelAlert)
                {
                    if (_surgeCooldownTimer <= 0f)
                    {
                        _surgeCooldownTimer = 2.0f;
                        _awarenessMeter = 0f;
                        RefreshMeterUI();
                        if (CharacterAnimator != null)
                        {
                            CharacterAnimator.SetTrigger(AnimAlertHash);
                        }
                        RunModifiers.OnSentinelSurgeTriggered?.Invoke(this);
                    }
                    else
                    {
                        _awarenessMeter = 0f;
                        RefreshMeterUI();
                    }
                    return;
                }

                if (Sensor.PlayerTransform != null)
                {
                    RotateTowardPosition(Sensor.PlayerTransform.position, deltaTime * 4f);
                }
                if (CharacterAnimator != null)
                {
                    CharacterAnimator.SetTrigger(AnimAlertHash);
                }
                GameManager.Instance?.TriggerFail(FailReason.SentinelAlert);
            }
        }

        // Up to three times faster point-blank, so a Sentinel cannot simply be rushed from the front.
        private float ProximityBoost()
        {
            Vector3 offset = _lastSeenPosition - transform.position;
            offset.y = 0f;
            return Mathf.Lerp(3f, 1f, Mathf.InverseLerp(3f, 8f, offset.magnitude));
        }

        public void ReduceAwareness(float fraction)
        {
            _awarenessMeter = Mathf.Max(0f, _awarenessMeter * (1f - Mathf.Clamp01(fraction)));
            RefreshMeterUI();
        }

        protected override bool CanBeAutoKilled()
        {
            return _awarenessMeter < 1f;
        }

        protected override void OnResetGuard()
        {
            _awarenessMeter = 0f;
            _surgeCooldownTimer = 0f;
            if (CharacterAnimator != null)
            {
                CharacterAnimator.SetBool(AnimSuspiciousHash, false);
            }
            RefreshMeterUI();
        }

        private void RefreshMeterUI()
        {
            bool showMeter = CurrentState != GuardState.Dead && _awarenessMeter > 0.001f;
            if (meterCanvasRoot != null && meterCanvasRoot.activeSelf != showMeter)
            {
                meterCanvasRoot.SetActive(showMeter);
            }

            if (meterFillImage != null)
            {
                meterFillImage.fillAmount = _awarenessMeter;
                meterFillImage.color = Color.Lerp(suspiciousColor, alertColor, _awarenessMeter);
            }
        }
    }
}
