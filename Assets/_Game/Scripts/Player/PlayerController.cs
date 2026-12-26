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
        private static readonly int AnimMovingHash = Animator.StringToHash("Moving");
        private static readonly int AnimHiddenHash = Animator.StringToHash("IsHidden");
        private static readonly int AnimAttackHash = Animator.StringToHash("Attack");
        private static readonly int AnimAttackIndexHash = Animator.StringToHash("AttackIndex");
        private static readonly int AnimHitHash = Animator.StringToHash("Hit");
        private static readonly int AnimDeadHash = Animator.StringToHash("Dead");
        private static readonly int AnimCaughtHash = Animator.StringToHash("Caught");
        private static readonly int AnimVictoryHash = Animator.StringToHash("Victory");
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

        [Header("Movement (Section 13.3)")]
        [SerializeField] [Min(0.5f)] private float moveSpeed = 4f;
        [SerializeField] [Min(0.01f)] private float turnSmoothTime = 0.06f;

        [Header("Health (Section 13.3)")]
        [SerializeField] [Min(1)] private int maxHP = 100;
        [SerializeField] [Min(0f)] private float hitInvincibilityTime = 0.6f;

        [Header("References")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject visualRoot;

        // How long each finisher, and a flinch, shows before running may take over again.
        private static readonly float[] StrikeSeconds = { 0.22f, 0.3f, 0.5f };
        private const float FlinchSeconds = 0.15f;
        private const float RescueShare = 0.3f;    // health left after a death that was cheated
        private const float RescueSeconds = 2.5f;  // and how long nothing at all can hurt after it, the storm included

        private Rigidbody _rb;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector2 _moveInput;
        private float _turnVelocity;
        private float _invincibilityTimer;
        private float _dodgeTimer;
        private float _rescueTimer;
        private float _poisonTimer;
        private float _poisonRate;
        private float _poisonCarry;
        private int _currentHP;
        private int _baseMaxHP;
        private int _hidingOverlapCount;
        private bool _isHidden;
        private int _attackVariant;
        private float _poseTimer;
        private Renderer[] _visualRenderers;
        private MaterialPropertyBlock _flashPropBlock;

        public int CurrentHP => _currentHP;
        public int MaxHP => maxHP;
        public bool IsHidden => _isHidden;
        /// <summary>The character model, turned by itself for a spin attack.</summary>
        public Transform Visual => visualRoot != null ? visualRoot.transform : null;

        /// <summary>For a skin that replaces the model before anything else has looked at it.</summary>
        public void UseModel(Animator model) => animator = model;

        public bool IsSpinning { get; private set; }

        /// <summary>Which way the stick is being pushed, on the ground.</summary>
        public Vector3 MoveDirection => new Vector3(_moveInput.x, 0f, _moveInput.y);

        /// <summary>Health the poison has still to take.</summary>
        public int PoisonPending => _poisonTimer > 0f ? Mathf.CeilToInt(_poisonTimer * _poisonRate) : 0;
        public bool IsInvincible => _invincibilityTimer > 0f || IsDodging;
        /// <summary>Slipping through harm by skill, as in a dash, without the flash of having been hurt.</summary>
        public bool IsDodging => _dodgeTimer > 0f;
        /// <summary>True while a dash moves the player; the stick has no say until it ends.</summary>
        public bool IsCarried { get; set; }
        public bool IsDead => _currentHP <= 0;
        public bool IsMoving => _rb != null && _rb.linearVelocity.sqrMagnitude > 0.04f;

        private void Awake()
        {
            _baseMaxHP = maxHP;
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            // With friction, pushing into a wall at an angle pins the player instead of sliding along it.
            GetComponent<CapsuleCollider>().material = new PhysicsMaterial("PlayerSlide")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.sleepThreshold = 0f; // Stay awake so triggers fire while standing still.
            _rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            if (joystick == null)
            {
                joystick = FindAnyObjectByType<VirtualJoystick>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (visualRoot != null)
            {
                _visualRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            }
            _flashPropBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            GameEvents.OnLevelCleared += HandleLevelCleared;
            GameEvents.OnLevelFailed += HandleLevelFailed;
        }

        private void OnDisable()
        {
            GameEvents.OnLevelCleared -= HandleLevelCleared;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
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
            _dodgeTimer = Mathf.Max(0f, _dodgeTimer - Time.deltaTime);
            _rescueTimer = Mathf.Max(0f, _rescueTimer - Time.deltaTime);
            TickPoison(Time.deltaTime);

            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer = Mathf.Max(0f, _invincibilityTimer - Time.deltaTime);
                UpdateInvincibilityVisual();
            }

            UpdateAnimator(IsCarried ? 1f : _moveInput.magnitude);
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }
            if (IsCarried) return;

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
                float effectiveMoveSpeed = moveSpeed * RunModifiers.Active.EffectiveMoveSpeedMultiplier;
                _rb.linearVelocity = moveDir * (effectiveMoveSpeed * inputMagnitude);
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

        /// <summary>Holds a two-handed swing and stills the legs while the body spins.</summary>
        public void SetSpinning(bool spinning)
        {
            IsSpinning = spinning;
            if (!spinning && visualRoot != null) visualRoot.transform.localRotation = Quaternion.identity;
            if (spinning && animator != null)
            {
                animator.SetFloat(AnimSpeedHash, 0f);
                animator.SetInteger(AnimAttackIndexHash, 1);
                animator.SetTrigger(AnimAttackHash);
            }
        }

        public void GrantInvincibility(float seconds) => _invincibilityTimer = Mathf.Max(_invincibilityTimer, seconds);

        public void Dodge(float seconds) => _dodgeTimer = Mathf.Max(_dodgeTimer, seconds);

        /// <summary>Damage over time. A new dose refreshes the old one; it never kills on its own.</summary>
        public void ApplyPoison(float perSecond, float seconds)
        {
            if (perSecond <= 0f || seconds <= 0f || IsDead) return;
            _poisonRate = perSecond * RunModifiers.Active.EnemyDamageMultiplier * RunModifiers.Active.DamageTaken;
            _poisonTimer = seconds;
        }

        private void CurePoison()
        {
            _poisonTimer = 0f;
            _poisonCarry = 0f;
        }

        private void TickPoison(float deltaTime)
        {
            if (_poisonTimer <= 0f) return;
            _poisonTimer -= deltaTime;
            _poisonCarry += _poisonRate * deltaTime;
            int damage = Mathf.FloorToInt(_poisonCarry);
            if (damage <= 0) return;

            _poisonCarry -= damage;
            int left = Mathf.Max(1, _currentHP - damage);
            if (left == _currentHP) return;
            GameEvents.RaisePlayerPoisoned(_currentHP - left);
            _currentHP = left;
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);
        }

        public void EnterHidingSpot()
        {
            CurePoison();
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

            _invincibilityTimer = hitInvincibilityTime;
            int hurt = Mathf.Max(1, Mathf.RoundToInt(damage * RunModifiers.Active.EnemyDamageMultiplier * RunModifiers.Active.DamageTaken));
            if (RunModifiers.Active.Blade != null) hurt = RunModifiers.Active.Blade.Soak(hurt);
            if (hurt > 0) LoseHealth(hurt, flinch: true);
        }

        /// <summary>Standing in the storm hurts steadily, so it ignores the moment of safety after a hit.</summary>
        public void TakeStormDamage(int damage)
        {
            // A death just cheated is the exception, or the storm would take it straight back.
            if (damage <= 0 || IsDead || _rescueTimer > 0f) return;
            LoseHealth(Mathf.Max(1, Mathf.RoundToInt(damage * RunModifiers.Active.DamageTaken)), flinch: false); // running out of it must not stutter
        }

        private void LoseHealth(int damage, bool flinch)
        {
            int left = Mathf.Max(0, _currentHP - damage);
            if (left == 0 && RunModifiers.Active.Blade != null && RunModifiers.Active.Blade.Rescue())
            {
                left = Mathf.Max(1, Mathf.RoundToInt(maxHP * RescueShare));
                _invincibilityTimer = _rescueTimer = RescueSeconds;
                CurePoison();
            }
            _currentHP = left;
            GameEvents.RaisePlayerHit(damage);
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);

            if (animator != null && flinch)
            {
                animator.SetTrigger(AnimHitHash);
                HoldPose(FlinchSeconds);
            }

            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.95f, 0.25f, 0.28f, 1f), 5, 0.3f);

            if (_currentHP <= 0)
            {
                ClearHitFlash();
                SetVisualVisible(true);
                if (animator != null)
                {
                    animator.SetBool(AnimDeadHash, true);
                }
                GameManager.Instance?.TriggerFail(FailReason.OutOfHealth);
            }
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead)
            {
                return;
            }

            CurePoison();
            _currentHP = Mathf.Min(maxHP, _currentHP + amount);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.25f, 0.9f, 0.5f, 1f), 6, 0.35f);
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);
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
                animator.SetInteger(AnimAttackIndexHash, _attackVariant);
                animator.SetTrigger(AnimAttackHash);
                HoldPose(StrikeSeconds[_attackVariant]);
            }

            Color slashColor = _attackVariant == 1 ? new Color(0.08f, 0.85f, 0.95f, 1f) : new Color(0.1f, 1f, 0.86f, 1f);
            CharacterVfxHelper.SpawnSlashArc(transform.position, transform.rotation, slashColor, 1.5f, CharacterVfxHelper.PlayerBlade);

            _attackVariant = (_attackVariant + 1) % 3;
        }

        public void ApplyMaxHPDelta(int delta, bool healDelta)
        {
            maxHP = Mathf.Max(1, maxHP + delta);
            if (healDelta && delta > 0 && !IsDead)
            {
                _currentHP = Mathf.Min(maxHP, _currentHP + delta);
            }
            else
            {
                _currentHP = Mathf.Min(_currentHP, maxHP);
            }
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);
        }

        /// <summary>Sets health as it was when a run was put by.</summary>
        public void RestoreHealth(int health, int max)
        {
            maxHP = Mathf.Max(1, max);
            _currentHP = Mathf.Clamp(health, 1, maxHP);
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);
        }

        public void TeleportTo(Vector3 worldPos)
        {
            _rb.position = worldPos;
            transform.position = worldPos;
            _rb.linearVelocity = Vector3.zero;
        }

        public void ClearInput()
        {
            _moveInput = Vector2.zero;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
            }
            if (joystick != null)
            {
                joystick.ResetJoystick();
            }
        }

        public void ResetState()
        {
            SetSpinning(false);
            maxHP = _baseMaxHP;
            _currentHP = maxHP;
            _invincibilityTimer = 0f;
            _dodgeTimer = 0f;
            _rescueTimer = 0f;
            IsCarried = false;
            CurePoison();
            _hidingOverlapCount = 0;
            _moveInput = Vector2.zero;
            _turnVelocity = 0f;
            _attackVariant = 0;
            _poseTimer = 0f;

            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _rb.position = _spawnPosition;
            _rb.rotation = _spawnRotation;

            ClearHitFlash();
            SetVisualVisible(true);
            if (animator != null)
            {
                animator.SetBool(AnimDeadHash, false);
                animator.SetBool(AnimCaughtHash, false);
                animator.SetBool(AnimVictoryHash, false);
                animator.Rebind();
                animator.Update(0f);
            }
            UpdateHiddenState(forceRaise: true);
            GameEvents.RaisePlayerHPChanged(_currentHP, maxHP);

            if (joystick != null)
            {
                joystick.ResetJoystick();
            }
        }

        private void HandleLevelCleared(int levelNumber)
        {
            _moveInput = Vector2.zero;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
            }
            if (animator != null)
            {
                animator.SetFloat(AnimSpeedHash, 0f);
                animator.SetBool(AnimVictoryHash, true);
            }
        }

        private void HandleLevelFailed(FailReason reason)
        {
            if (animator != null)
            {
                animator.SetBool(AnimDeadHash, true);
            }
        }

        private void UpdateHiddenState(bool forceRaise = false)
        {
            bool nextHidden = _hidingOverlapCount > 0;
            if (nextHidden != _isHidden || forceRaise)
            {
                if (!forceRaise && nextHidden != _isHidden)
                {
                    CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.18f, 0.22f, 0.28f, 1f), 5, 0.35f);
                }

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
                ClearHitFlash();
                SetVisualVisible(true);
                return;
            }

            bool flashOn = Mathf.FloorToInt(_invincibilityTimer * 16f) % 2 == 0;
            if (_visualRenderers != null && _visualRenderers.Length > 0)
            {
                Color flashColor = flashOn ? new Color(0.85f, 0.18f, 0.22f, 1f) : Color.black;
                _flashPropBlock.SetColor(EmissionColorProp, flashColor);
                for (int i = 0; i < _visualRenderers.Length; i++)
                {
                    if (_visualRenderers[i] != null)
                    {
                        _visualRenderers[i].SetPropertyBlock(_flashPropBlock);
                    }
                }
            }
            else
            {
                SetVisualVisible(flashOn);
            }
        }

        private void ClearHitFlash()
        {
            if (_visualRenderers == null || _flashPropBlock == null)
            {
                return;
            }

            _flashPropBlock.SetColor(EmissionColorProp, Color.black);
            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                if (_visualRenderers[i] != null)
                {
                    _visualRenderers[i].SetPropertyBlock(_flashPropBlock);
                }
            }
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
            _poseTimer -= Time.deltaTime;
            if (animator != null)
            {
                animator.SetFloat(AnimSpeedHash, IsSpinning ? 0f : normalizedSpeed, 0.05f, Time.deltaTime);
                animator.SetBool(AnimMovingHash, normalizedSpeed > 0.1f && _poseTimer <= 0f && !IsSpinning);
            }
        }

        // Lets a strike be seen while running; after that the legs take over from any pose.
        private void HoldPose(float seconds)
        {
            _poseTimer = Mathf.Max(_poseTimer, seconds);
            animator.SetBool(AnimMovingHash, false);
        }
    }
}