using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// The Warden (kept under its original class name): fills an above-head meter while it sees the
    /// player, then shouts the alarm and joins the hunt with a halberd. Never an instant fail.
    /// </summary>
    public class SentinelGuard : GuardBase
    {
        private static readonly int AnimSuspiciousHash = Animator.StringToHash("IsSuspicious");
        private static readonly int AnimAlertHash = Animator.StringToHash("Alert");
        private static readonly int AnimStrikeHash = Animator.StringToHash("Strike");

        [Header("Sentinel UI (World Space)")]
        [SerializeField] private GameObject meterCanvasRoot;
        [SerializeField] private Image meterFillImage;
        [SerializeField] private Color suspiciousColor = new Color(1f, 0.78f, 0.1f, 1f);
        [SerializeField] private Color alertColor = new Color(1f, 0.2f, 0.15f, 1f);

        private float _awarenessMeter;
        private bool _hasShouted;
        private bool _hasSeen;
        private float _swingTimer;
        private float _recoveryTimer;
        private float _repathTimer;
        private float _shoutTimer;
        private Vector3 _lastSeenPosition;
        private Camera _mainCamera;
        private AttackTelegraph _swing;

        private float FillRate => (settings != null ? settings.meterFillRate : 0.5f) * RunModifiers.Active.SentinelFillRateMultiplier;
        private float DecayRate => settings != null ? settings.meterDecayRate : 1.0f;
        private float SuspiciousTurnSpeed => settings != null ? settings.suspiciousTurnSpeedDegPerSec : 60f;
        private const float LungeSpeed = 2.4f;
        private float MeleeRange => settings != null ? settings.meleeRange : 2.6f;

        public float AwarenessMeter => _awarenessMeter;

        protected override bool IsBusy => _swingTimer > 0f || _recoveryTimer > 0f || _shoutTimer > 0f;
        protected override bool HoldsPose => _swingTimer > 0f || _shoutTimer > 0f;

        // A Warden boss fights too, inside its own room.
        protected override bool HoldsPosition => false;

        protected override void Awake()
        {
            base.Awake();
            _mainCamera = Camera.main;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (meterCanvasRoot != null && meterCanvasRoot.activeSelf)
            {
                if (_mainCamera == null) _mainCamera = Camera.main;
                if (_mainCamera != null) meterCanvasRoot.transform.rotation = _mainCamera.transform.rotation;
            }
        }

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            bool detecting = Sensor.IsDetectingPlayer && Sensor.PlayerTransform != null;
            if (detecting) _lastSeenPosition = Sensor.PlayerTransform.position;

            // Mid-swing and recovering the Warden is committed, which leaves its back open.
            if (_recoveryTimer > 0f)
            {
                _recoveryTimer -= deltaTime;
                return;
            }
            if (_swingTimer > 0f)
            {
                Swing(deltaTime);
                return;
            }
            if (_shoutTimer > 0f)
            {
                _shoutTimer -= deltaTime;
                return;
            }

            if (detecting && IsSearching) _awarenessMeter = 1f; // it knows it is under attack
            _awarenessMeter = Mathf.Clamp01(_awarenessMeter + (detecting
                ? FillRate * ProximityBoost() : -DecayRate) * deltaTime);
            if (!AlarmNet.Active) _hasShouted = false;

            CurrentState = _awarenessMeter > 0f ? GuardState.Suspicious : GuardState.Patrol;
            // Tracked apart from the state: a Warden already searching is Suspicious before it sees anyone.
            if (detecting && !_hasSeen)
            {
                _hasSeen = true;
                NotifySpotted();
            }
            else if (_awarenessMeter <= 0f)
            {
                _hasSeen = false;
            }

            if (_awarenessMeter >= 1f && !_hasShouted) Shout();

            if (detecting && (_hasShouted || AlarmNet.Active))
            {
                Fight(deltaTime);
            }
            else if (CurrentState == GuardState.Suspicious)
            {
                // Stops and watches the last place it saw the player.
                RotateTowardPosition(_lastSeenPosition, SuspiciousTurnSpeed, deltaTime);
            }
            else
            {
                UpdatePatrol(deltaTime);
            }

            if (CharacterAnimator != null) CharacterAnimator.SetBool(AnimSuspiciousHash, _awarenessMeter > 0.001f);
            RefreshMeterUI();
        }

        private void Shout()
        {
            _hasShouted = true;
            _shoutTimer = 0.45f;
            if (CharacterAnimator != null) CharacterAnimator.SetTrigger(AnimAlertHash);
            CharacterVfxHelper.SpawnSmokePuff(transform.position + Vector3.up * 1.6f, alertColor, 10, 1.2f);
            AlarmNet.Raise(transform.position, _lastSeenPosition);
        }

        private void Fight(float deltaTime)
        {
            RotateTowardPosition(_lastSeenPosition, 200f, deltaTime);
            Vector3 offset = _lastSeenPosition - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= MeleeRange && Sensor.HasClearStrike(_lastSeenPosition))
            {
                _swingTimer = settings != null ? settings.meleeWindUp : 0.5f;
                if (CharacterAnimator != null) CharacterAnimator.SetTrigger(AnimStrikeHash);
                if (telegraphMaterial != null)
                {
                    if (_swing == null) _swing = AttackTelegraph.Create(name + "_Swing", telegraphMaterial);
                    _swing.Wedge(transform.position, transform.forward, MeleeRange, 60f);
                }
            }
            else
            {
                // Path round walls and windows; it can see through glass but not walk through it.
                _repathTimer -= deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = 0.4f;
                    PlanPathTo(_lastSeenPosition);
                }
                FollowPath(settings != null ? settings.chaseMoveSpeed : 3.2f, false, deltaTime);
            }
        }

        private void Swing(float deltaTime)
        {
            _swingTimer -= deltaTime;
            StepIntoSwing(deltaTime);
            if (_swingTimer > 0f) return;

            if (_swing != null) _swing.Hide();
            _recoveryTimer = settings != null ? settings.meleeRecovery : 1.2f;
            CharacterVfxHelper.SpawnSlashArc(transform.position, transform.rotation, alertColor, 1.4f);

            if (Player == null) return;
            Vector3 offset = Player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= MeleeRange + 0.2f && Vector3.Angle(transform.forward, offset) <= 65f)
            {
                Player.TakeDamage(settings != null ? settings.meleeDamage : 30);
            }
        }

        // The blow is stepped into: the Warden advances, turning only slowly, and stops at walls.
        private void StepIntoSwing(float deltaTime)
        {
            if (Player == null) return;
            RotateTowardPosition(Player.transform.position, SuspiciousTurnSpeed, deltaTime);

            Vector3 offset = Player.transform.position - transform.position;
            offset.y = 0f;
            float step = LungeSpeed * deltaTime;
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            if (offset.magnitude > 1f && !Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.35f, transform.forward,
                    out _, step + 0.1f, walls, QueryTriggerInteraction.Ignore))
            {
                transform.position = ClampToRoom(transform.position + transform.forward * step);
            }
            if (_swing != null) _swing.Wedge(transform.position, transform.forward, MeleeRange, 60f);
        }

        // Up to three times faster point-blank, so a Warden cannot simply be rushed from the front.
        private float ProximityBoost()
        {
            Vector3 offset = _lastSeenPosition - transform.position;
            offset.y = 0f;
            return Mathf.Lerp(3f, 1f, Mathf.InverseLerp(3f, 6.4f, offset.magnitude));
        }

        public void ReduceAwareness(float fraction)
        {
            _awarenessMeter = Mathf.Max(0f, _awarenessMeter * (1f - Mathf.Clamp01(fraction)));
            RefreshMeterUI();
        }

        protected override bool CanBeAutoKilled() => true;

        protected override void OnStaggered() => CancelSwing();

        private void CancelSwing()
        {
            _shoutTimer = 0f;
            _swingTimer = 0f;
            _recoveryTimer = 0f;
            if (_swing != null) _swing.Hide();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            CancelSwing();
        }

        protected override void CompleteKill()
        {
            CancelSwing();
            base.CompleteKill();
            _awarenessMeter = 0f;
            RefreshMeterUI();
        }

        protected override void OnResetGuard()
        {
            _awarenessMeter = 0f;
            _hasShouted = false;
            _hasSeen = false;
            CancelSwing();
            if (CharacterAnimator != null) CharacterAnimator.SetBool(AnimSuspiciousHash, false);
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
