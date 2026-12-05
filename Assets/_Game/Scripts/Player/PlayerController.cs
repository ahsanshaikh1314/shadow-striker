using ShadowStrike.Core;
using ShadowStrike.UI;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Controls ninja movement from the virtual joystick, hiding-spot stealth state,
    /// 3-hit HP with post-hit invincibility frames, and in-place level reset.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour, IResettable
    {
        private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
        private static readonly int AnimHiddenHash = Animator.StringToHash("IsHidden");
        private static readonly int AnimAttackHash = Animator.StringToHash("Attack");

        [Header("Movement (Section 13.3)")]
        [SerializeField] [Min(0.5f)] private float moveSpeed = 4f;
        [SerializeField] [Min(0.01f)] private float turnSmoothTime = 0.1f;

        [Header("Health (Section 13.3)")]
        [SerializeField] [Min(1)] private int maxHP = 3;
        [SerializeField] [Min(0f)] private float hitInvincibilityTime = 1.0f;

        [Header("References")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject visualRoot;

        private Rigidbody _rb;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector2 _moveInput;
        private float _turnVelocity;
        private float _invincibilityTimer;
        private int _currentHP;
        private int _hidingOverlapCount;
        private bool _isHidden;

        public int CurrentHP => _currentHP;
        public int MaxHP => maxHP;
        public bool IsHidden => _isHidden;
        public bool IsInvincible => _invincibilityTimer > 0f;
        public bool IsDead => _currentHP <= 0;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            if (joystick == null)
            {
                joystick = FindFirstObjectByType<VirtualJoystick>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        private void Start()
        {
            GameManager.Instance?.RegisterResettable(this);
            ResetState();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                _moveInput = Vector2.zero;
                UpdateAnimator(0f);
                return;
            }

            _moveInput = joystick != null ? joystick.Direction : Vector2.zero;

            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer = Mathf.Max(0f, _invincibilityTimer - Time.deltaTime);
                UpdateInvincibilityVisual();
            }

            UpdateAnimator(_moveInput.magnitude);
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            Vector3 desiredDir = new Vector3(_moveInput.x, 0f, _moveInput.y);
            float inputMagnitude = Mathf.Clamp01(desiredDir.magnitude);

            if (inputMagnitude > 0.001f)
            {
                Vector3 moveDir = desiredDir / inputMagnitude;
                float targetAngle = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
                float smoothAngle = Mathf.SmoothDampAngle(
                    _rb.rotation.eulerAngles.y,
                    targetAngle,
                    ref _turnVelocity,
                    turnSmoothTime);

                _rb.MoveRotation(Quaternion.Euler(0f, smoothAngle, 0f));
                _rb.linearVelocity = moveDir * (moveSpeed * inputMagnitude);
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
            }
        }

        public void SetJoystick(VirtualJoystick newJoystick)
        {
            joystick = newJoystick;
        }

        public void EnterHidingSpot()
        {
            _hidingOverlapCount++;
            UpdateHiddenState();
        }

        public void ExitHidingSpot()
        {
            _hidingOverlapCount = Mathf.Max(0, _hidingOverlapCount - 1);
            UpdateHiddenState();
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsDead || IsInvincible)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            _currentHP = Mathf.Max(0, _currentHP - damage);
            _invincibilityTimer = hitInvincibilityTime;

            GameEvents.RaisePlayerHit(damage);
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);

            if (_currentHP <= 0)
            {
                SetVisualVisible(true);
                GameManager.Instance?.TriggerFail(FailReason.OutOfHealth);
            }
        }

        public void PlayKillStrike(Vector3 targetPosition)
        {
            Vector3 toTarget = targetPosition - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                Quaternion faceTarget = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                transform.rotation = faceTarget;
                if (_rb != null)
                {
                    _rb.MoveRotation(faceTarget);
                }
            }

            if (animator != null)
            {
                animator.SetTrigger(AnimAttackHash);
            }
        }

        public void ResetState()
        {
            _currentHP = maxHP;
            _invincibilityTimer = 0f;
            _hidingOverlapCount = 0;
            _moveInput = Vector2.zero;
            _turnVelocity = 0f;

            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _rb.position = _spawnPosition;
            _rb.rotation = _spawnRotation;

            SetVisualVisible(true);
            UpdateHiddenState(forceRaise: true);
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);

            if (joystick != null)
            {
                joystick.ResetJoystick();
            }
        }

        private void UpdateHiddenState(bool forceRaise = false)
        {
            bool nextHidden = _hidingOverlapCount > 0;
            if (nextHidden != _isHidden || forceRaise)
            {
                _isHidden = nextHidden;
                if (animator != null)
                {
                    animator.SetBool(AnimHiddenHash, _isHidden);
                }
                GameEvents.RaisePlayerHiddenChanged(_isHidden);
            }
        }

        private void UpdateInvincibilityVisual()
        {
            if (_invincibilityTimer <= 0f)
            {
                SetVisualVisible(true);
                return;
            }

            bool flashVisible = Mathf.FloorToInt(_invincibilityTimer * 16f) % 2 == 0;
            SetVisualVisible(flashVisible);
        }

        private void SetVisualVisible(bool visible)
        {
            if (visualRoot != null && visualRoot.activeSelf != visible)
            {
                visualRoot.SetActive(visible);
            }
        }

        private void UpdateAnimator(float normalizedSpeed)
        {
            if (animator != null)
            {
                animator.SetFloat(AnimSpeedHash, normalizedSpeed);
            }
        }
    }
}
