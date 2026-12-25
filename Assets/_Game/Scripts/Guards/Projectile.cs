using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// A shot flying in a straight line: a bullet, arrow, dart, bolt or thrown blade, by its prefab's look. Pooled
    /// per prefab; it goes back on hitting a wall or the player, or when its time is up. It sweeps the ground it
    /// covers each frame, so that no speed carries it through anyone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class Projectile : MonoBehaviour
    {
        private static readonly Dictionary<EntityId, Queue<Projectile>> Pools = new Dictionary<EntityId, Queue<Projectile>>();
        private static readonly List<Projectile> ActiveProjectiles = new List<Projectile>();
        private static readonly Collider[] _reflectHits = new Collider[4];
        private static bool _sceneHookRegistered;

        [SerializeField] private WeaponSettings defaultWeaponSettings;
        [SerializeField] private LayerMask obstacleLayerMask;
        [SerializeField] private float fallbackSpeed = 3.5f;
        [SerializeField] private int fallbackDamage = 25;
        [SerializeField] private float fallbackMaxLifetime = 4f;

        [Header("Look")]
        [SerializeField] private Color tint = new Color(1f, 0.6f, 0.2f, 1f); // of its sparks
        [SerializeField] private Transform visual;
        [Tooltip("Degrees a second round the upright, for something thrown.")]
        [SerializeField] private float spin;

        private const float HitRadius = 0.2f;
        private static readonly RaycastHit[] _swept = new RaycastHit[8];
        private TrailRenderer[] _trails = new TrailRenderer[0];

        private Vector3 _moveDirection = Vector3.forward;
        private float _speed;
        private int _damage;
        private float _poisonPerSecond;
        private float _poisonSeconds;
        private float _lifetimeRemaining;
        private bool _initialized;
        private EntityId _poolKey;
        private bool _isPooledInstance;
        private bool _isActiveInPool;
        private bool _isReflected;
        private int _guardLayerMask;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPools()
        {
            Pools.Clear();
            ActiveProjectiles.Clear();
            _sceneHookRegistered = false;
        }

        private static void EnsureSceneHook()
        {
            if (_sceneHookRegistered)
            {
                return;
            }
            _sceneHookRegistered = true;
            SceneManager.sceneUnloaded += _ =>
            {
                Pools.Clear();
                ActiveProjectiles.Clear();
            };
        }

        public static void Prewarm(Projectile prefab, int count)
        {
            if (prefab == null || count <= 0)
            {
                return;
            }

            EnsureSceneHook();
            EntityId key = prefab.GetEntityId();
            if (!Pools.TryGetValue(key, out Queue<Projectile> queue))
            {
                queue = new Queue<Projectile>(count);
                Pools[key] = queue;
            }

            while (queue.Count < count)
            {
                Projectile instance = CreatePooledInstance(prefab, key);
                instance.gameObject.SetActive(false);
                queue.Enqueue(instance);
            }
        }

        public static Projectile Spawn(Projectile prefab, Vector3 position, Vector3 direction, WeaponSettings settings)
        {
            if (prefab == null)
            {
                return null;
            }

            EnsureSceneHook();
            EntityId key = prefab.GetEntityId();
            if (!Pools.TryGetValue(key, out Queue<Projectile> queue))
            {
                queue = new Queue<Projectile>();
                Pools[key] = queue;
            }

            Projectile instance = null;
            while (queue.Count > 0 && instance == null)
            {
                instance = queue.Dequeue();
            }

            if (instance == null)
            {
                instance = CreatePooledInstance(prefab, key);
            }

            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            instance.gameObject.SetActive(true);
            instance._isActiveInPool = true;
            if (!ActiveProjectiles.Contains(instance))
            {
                ActiveProjectiles.Add(instance);
            }
            instance.Initialize(direction, settings);
            instance.ClearTrails(); // or the last flight would be joined to this one
            CharacterVfxHelper.SpawnSparks(position, direction, instance.tint, 5, 0.55f);
            return instance;
        }

        public static void DespawnAllActive()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile p = ActiveProjectiles[i];
                if (p != null)
                {
                    p.Despawn();
                }
            }
            ActiveProjectiles.Clear();
        }

        public static void ApplyOriginShiftToAllActive(Vector3 delta)
        {
            for (int i = 0; i < ActiveProjectiles.Count; i++)
            {
                if (ActiveProjectiles[i] != null)
                {
                    ActiveProjectiles[i].transform.position += delta;
                    ActiveProjectiles[i].ClearTrails();
                }
            }
        }

        private static Projectile CreatePooledInstance(Projectile prefab, EntityId key)
        {
            Projectile instance = Instantiate(prefab);
            instance._poolKey = key;
            instance._isPooledInstance = true;
            instance._isActiveInPool = false;
            return instance;
        }

        private void ClearTrails()
        {
            foreach (TrailRenderer trail in _trails) trail.Clear();
        }

        private void Awake()
        {
            _trails = GetComponentsInChildren<TrailRenderer>(true);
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

            obstacleLayerMask |= LayerMask.GetMask(GameTagsAndLayers.LayerGlass);

            int guardLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard);
            _guardLayerMask = guardLayer >= 0 ? (1 << guardLayer) : 0;

            if (!_initialized)
            {
                ApplySettings(defaultWeaponSettings);
            }
        }

        public void Initialize(Vector3 direction, WeaponSettings settings)
        {
            _initialized = true;
            _isReflected = false;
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

            Vector3 from = transform.position;
            float step = _speed * Time.deltaTime;
            if (visual != null && spin != 0f) visual.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
            if (Sweep(from, step)) return;
            transform.position = from + _moveDirection * step;

            if (_isReflected && _guardLayerMask != 0)
            {
                int hitCount = Physics.OverlapCapsuleNonAlloc(from, transform.position, 0.45f, _reflectHits, _guardLayerMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < hitCount; i++)
                {
                    GuardBase guard = _reflectHits[i].GetComponentInParent<GuardBase>();
                    if (guard != null && guard.CurrentState != GuardState.Dead)
                    {
                        using (DamageTag.As("DEFLECT")) guard.ForceInstantBackstabKill(null);
                        Despawn();
                        return;
                    }
                }
            }

            _lifetimeRemaining -= Time.deltaTime;
            if (_lifetimeRemaining <= 0f)
            {
                Despawn();
            }
        }

        // Looks along the way about to be covered; true if the shot ended on it.
        private bool Sweep(Vector3 from, float distance)
        {
            int mask = obstacleLayerMask.value | LayerMask.GetMask(GameTagsAndLayers.LayerPlayer);
            int count = Physics.SphereCastNonAlloc(from, HitRadius, _moveDirection, _swept, distance, mask, QueryTriggerInteraction.Ignore);
            int nearest = -1;
            for (int i = 0; i < count; i++) if (nearest < 0 || _swept[i].distance < _swept[nearest].distance) nearest = i;
            if (nearest < 0 || _swept[nearest].distance <= 0f) return false;
            transform.position = from + _moveDirection * _swept[nearest].distance;
            Hit(_swept[nearest].collider);
            return !_isActiveInPool;
        }

        private void OnTriggerEnter(Collider other) => Hit(other);

        private void Hit(Collider other)
        {
            if ((_isPooledInstance && !_isActiveInPool) || (GameManager.Instance != null && !GameManager.Instance.IsInputActive))
            {
                return;
            }

            int otherLayerBit = 1 << other.gameObject.layer;
            if ((obstacleLayerMask.value & otherLayerBit) != 0)
            {
                CharacterVfxHelper.SpawnSparks(transform.position, -_moveDirection, tint, 6, 0.7f);
                Despawn();
                return;
            }

            if (!_isReflected && other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                PlayerController player = other.GetComponentInParent<PlayerController>();
                if (player != null && !player.IsInvincible && !player.IsDead)
                {
                    if (RunModifiers.Active.Blade != null && RunModifiers.Active.Blade.Deflect())
                    {
                        Reflect();
                        return;
                    }

                    using (DamageTag.As("GUNFIRE")) player.TakeDamage(_damage);
                    player.ApplyPoison(_poisonPerSecond, _poisonSeconds);
                    Despawn();
                }
            }
        }

        public void Reflect()
        {
            _isReflected = true;
            _moveDirection = -_moveDirection;
            _speed *= 1.6f;
            _lifetimeRemaining = defaultWeaponSettings != null ? defaultWeaponSettings.maxLifetime : fallbackMaxLifetime;
            if (_moveDirection.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(_moveDirection, Vector3.up);
            }
            CharacterVfxHelper.SpawnSlashArc(transform.position, transform.rotation, new Color(0.22f, 0.70f, 0.67f, 1f), 0.9f);
        }

        public void Despawn()
        {
            if (!_isPooledInstance)
            {
                Destroy(gameObject);
                return;
            }

            if (!_isActiveInPool)
            {
                return;
            }

            _isActiveInPool = false;
            ActiveProjectiles.Remove(this);
            gameObject.SetActive(false);

            if (!Pools.TryGetValue(_poolKey, out Queue<Projectile> queue))
            {
                queue = new Queue<Projectile>();
                Pools[_poolKey] = queue;
            }
            queue.Enqueue(this);
        }

        private void ApplySettings(WeaponSettings settings)
        {
            _speed = (settings != null ? settings.projectileSpeed : fallbackSpeed) * RunModifiers.Active.ProjectileSpeedMultiplier;
            _damage = settings != null ? settings.damage : fallbackDamage;
            _poisonPerSecond = settings != null ? settings.poisonPerSecond : 0f;
            _poisonSeconds = settings != null ? settings.poisonSeconds : 0f;
            _lifetimeRemaining = settings != null ? settings.maxLifetime : fallbackMaxLifetime;
        }
    }
}
