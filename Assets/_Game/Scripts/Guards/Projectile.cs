using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// Straight-line ranged projectile fired by Gunner guards. Destroyed on Obstacle hit,
    /// Player hit (when not invincible), or max lifetime expiration.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private WeaponSettings defaultWeaponSettings;
        [SerializeField] private LayerMask obstacleLayerMask;
        [SerializeField] private float fallbackSpeed = 6f;
        [SerializeField] private int fallbackDamage = 1;
        [SerializeField] private float fallbackMaxLifetime = 4f;

        private Vector3 _moveDirection = Vector3.forward;
        private float _speed;
        private int _damage;
        private float _lifetimeRemaining;
        private bool _initialized;

        private void Awake()
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            SphereCollider col = GetComponent<SphereCollider>();
            col.isTrigger = true;

            if (obstacleLayerMask.value == 0)
            {
                int layer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
                if (layer >= 0)
                {
                    obstacleLayerMask = 1 << layer;
                }
            }

            if (!_initialized)
            {
                ApplySettings(defaultWeaponSettings);
            }
        }

        private void Start()
        {
            GameManager.Instance?.RegisterTransientObject(gameObject);
        }

        public void Initialize(Vector3 direction, WeaponSettings settings)
        {
            _initialized = true;
            direction.y = 0f;
            _moveDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_moveDirection, Vector3.up);
            ApplySettings(settings != null ? settings : defaultWeaponSettings);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            transform.position += _moveDirection * (_speed * Time.deltaTime);

            _lifetimeRemaining -= Time.deltaTime;
            if (_lifetimeRemaining <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            int otherLayerBit = 1 << other.gameObject.layer;
            if ((obstacleLayerMask.value & otherLayerBit) != 0)
            {
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                PlayerController player = other.GetComponentInParent<PlayerController>();
                if (player != null && !player.IsInvincible && !player.IsDead)
                {
                    player.TakeDamage(_damage);
                    Destroy(gameObject);
                }
            }
        }

        private void ApplySettings(WeaponSettings settings)
        {
            _speed = settings != null ? settings.projectileSpeed : fallbackSpeed;
            _damage = settings != null ? settings.damage : fallbackDamage;
            _lifetimeRemaining = settings != null ? settings.maxLifetime : fallbackMaxLifetime;
        }
    }
}
