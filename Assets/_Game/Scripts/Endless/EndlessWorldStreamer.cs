using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessWorldStreamer : MonoBehaviour, IResettable
    {
        private const float BuildAhead = 48f; // corridor kept ready in front of the player
        private const float KeepBehind = 30f; // anything further back is taken by the storm and reused

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private ShadowStormController stormController;

        private Transform _poolRoot;
        private readonly Dictionary<EndlessChunkDefinition, Queue<EndlessChunkInstance>> _pools =
            new Dictionary<EndlessChunkDefinition, Queue<EndlessChunkInstance>>();
        private readonly List<EndlessChunkInstance> _activeChunks = new List<EndlessChunkInstance>();
        private readonly List<EndlessChunkDefinition> _eligibleBuffer = new List<EndlessChunkDefinition>();

        private int _nextChunkIndex;
        private float _nextChunkStartZ;
        private int _currentTier = 1;
        private int _bossMilestoneCount;
        private string _lastChunkId;
        private float _cullTimer;

        public float TotalOriginShiftZ { get; private set; }
        public int CurrentTier => _currentTier;

        private void Awake()
        {
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerController>();
            }
            if (cameraFollow == null)
            {
                cameraFollow = FindAnyObjectByType<TopDownCameraFollow>();
            }
            if (stormController == null)
            {
                stormController = FindAnyObjectByType<ShadowStormController>();
            }

            PrewarmPools();
        }

        private void Update()
        {
            if (config == null || player == null || _activeChunks.Count == 0)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            float playerZ = player.transform.position.z;

            // At most one a frame, which is far quicker than anyone can run.
            if (_nextChunkStartZ < playerZ + BuildAhead)
            {
                SpawnNextChunk();
            }
            RemoveChunksBehind(playerZ);

            _cullTimer -= Time.deltaTime;
            if (_cullTimer <= 0f)
            {
                _cullTimer = 0.25f;
                for (int i = 0; i < _activeChunks.Count; i++)
                {
                    _activeChunks[i].UpdateVisionCulling(playerZ, config.visionCullDistanceZ);
                }
            }

            if (stormController != null)
            {
                float stormZ = stormController.StormFrontZ;
                for (int i = 0; i < _activeChunks.Count; i++)
                {
                    _activeChunks[i].ApplyStormSweep(stormZ);
                }
            }
        }

        // Off screen and either swallowed by the storm or simply far back. The storm is moved up to
        // the cut, so nobody can walk back into the gap.
        private void RemoveChunksBehind(float playerZ)
        {
            while (_activeChunks.Count > 1)
            {
                EndlessChunkInstance trailing = _activeChunks[0];
                bool swallowed = stormController != null && trailing.EndZ < stormController.StormFrontZ + 2f
                    && trailing.EndZ < playerZ - 14f;
                if (!swallowed && trailing.EndZ >= playerZ - KeepBehind)
                {
                    return;
                }

                if (stormController != null)
                {
                    stormController.AdvanceTo(trailing.EndZ);
                }
                ReturnChunkToPool(trailing);
                _activeChunks.RemoveAt(0);
            }
        }

        public void SetTier(int tier)
        {
            _currentTier = Mathf.Max(1, tier);
        }

        public void ResetState()
        {
            for (int i = _activeChunks.Count - 1; i >= 0; i--)
            {
                ReturnChunkToPool(_activeChunks[i]);
            }
            _activeChunks.Clear();

            _nextChunkIndex = 0;
            _nextChunkStartZ = 0f;
            _currentTier = 1;
            _bossMilestoneCount = 0;
            _lastChunkId = null;
            _cullTimer = 0f;
            TotalOriginShiftZ = 0f;

            for (int i = 0; i < 3; i++)
            {
                SpawnNextChunk();
            }

            if (player != null)
            {
                for (int i = 0; i < _activeChunks.Count; i++)
                {
                    _activeChunks[i].UpdateVisionCulling(player.transform.position.z, config != null ? config.visionCullDistanceZ : 22f);
                }
            }
        }

        public bool TryPerformOriginShift(bool force = false)
        {
            if (config == null || player == null)
            {
                return false;
            }

            float playerZ = player.transform.position.z;
            if (!force && playerZ < config.originShiftThresholdZ)
            {
                return false;
            }

            float shiftZ = playerZ - 2f;
            if (shiftZ <= 1f)
            {
                return false;
            }

            Vector3 delta = new Vector3(0f, 0f, -shiftZ);
            player.TeleportTo(player.transform.position + delta);
            cameraFollow?.ApplyOriginShift(delta);
            stormController?.ApplyOriginShift(shiftZ);
            Projectile.ApplyOriginShiftToAllActive(delta);
            Bomb.ShiftOrigin(delta);
            player.GetComponent<PlayerAbilities>()?.ShiftOrigin(delta);
            AlarmNet.ShiftOrigin(delta);

            for (int i = 0; i < _activeChunks.Count; i++)
            {
                _activeChunks[i].ApplyOriginShift(shiftZ);
            }

            _nextChunkStartZ -= shiftZ;
            TotalOriginShiftZ += shiftZ;
            return true;
        }

        public GuardBase FindNearestAliveGuard(Vector3 origin, float maxRadius, bool excludeBoss)
        {
            GuardBase best = null;
            float bestSqr = maxRadius * maxRadius;

            for (int c = 0; c < _activeChunks.Count; c++)
            {
                GuardBase[] guards = _activeChunks[c].Guards;
                if (guards == null) continue;

                for (int g = 0; g < guards.Length; g++)
                {
                    GuardBase guard = guards[g];
                    if (guard == null || !guard.gameObject.activeSelf || guard.CurrentState == GuardState.Dead)
                    {
                        continue;
                    }
                    if (excludeBoss && guard.IsBoss)
                    {
                        continue;
                    }

                    Vector3 diff = guard.transform.position - origin;
                    diff.y = 0f;
                    float sqr = diff.sqrMagnitude;
                    if (sqr > 0.05f && sqr <= bestSqr)
                    {
                        bestSqr = sqr;
                        best = guard;
                    }
                }
            }

            return best;
        }

        public void ReduceNearbySentinelAwareness(Vector3 origin, float radius, float fraction)
        {
            float radiusSqr = radius * radius;
            for (int c = 0; c < _activeChunks.Count; c++)
            {
                GuardBase[] guards = _activeChunks[c].Guards;
                if (guards == null) continue;

                for (int g = 0; g < guards.Length; g++)
                {
                    if (guards[g] is SentinelGuard sentinel && sentinel.gameObject.activeSelf && sentinel.CurrentState != GuardState.Dead)
                    {
                        Vector3 diff = sentinel.transform.position - origin;
                        diff.y = 0f;
                        if (diff.sqrMagnitude <= radiusSqr)
                        {
                            sentinel.ReduceAwareness(fraction);
                        }
                    }
                }
            }
        }

        public bool TryEmpNearestLaser(Vector3 origin, float radius, float disableDuration)
        {
            LaserHazard best = null;
            float bestSqr = radius * radius;

            for (int c = 0; c < _activeChunks.Count; c++)
            {
                LaserHazard[] lasers = _activeChunks[c].Lasers;
                if (lasers == null) continue;

                for (int l = 0; l < lasers.Length; l++)
                {
                    LaserHazard laser = lasers[l];
                    if (laser == null || !laser.gameObject.activeSelf)
                    {
                        continue;
                    }

                    Vector3 diff = laser.transform.position - origin;
                    diff.y = 0f;
                    float sqr = diff.sqrMagnitude;
                    if (sqr <= bestSqr)
                    {
                        bestSqr = sqr;
                        best = laser;
                    }
                }
            }

            if (best != null)
            {
                best.TriggerEmpDisable(disableDuration);
                return true;
            }
            return false;
        }

        public void StunTurrets(Vector3 origin, float radius, float seconds)
        {
            for (int i = 0; i < _activeChunks.Count; i++)
            {
                _activeChunks[i].StunTurrets(origin, radius, seconds);
            }
        }

        public void WarpToNextBossArena()
        {
            if (player == null)
            {
                return;
            }

            for (int i = 0; i < _activeChunks.Count; i++)
            {
                if (_activeChunks[i].Definition != null && _activeChunks[i].Definition.kind == EndlessChunkKind.BossArena)
                {
                    Vector3 targetPos = new Vector3(0f, 0f, _activeChunks[i].StartZ - 1.5f);
                    player.TeleportTo(targetPos);
                    cameraFollow?.SnapToTarget();
                    return;
                }
            }

            // Force-spawn a boss arena right after the current trailing chunks
            while (_activeChunks.Count > 0)
            {
                EndlessChunkInstance last = _activeChunks[_activeChunks.Count - 1];
                if (last.Definition != null && last.Definition.kind == EndlessChunkKind.BossArena)
                {
                    Vector3 targetPos = new Vector3(0f, 0f, last.StartZ - 1.5f);
                    player.TeleportTo(targetPos);
                    cameraFollow?.SnapToTarget();
                    return;
                }

                // Advance _nextChunkIndex until the next chunk is a BossArena
                if (_nextChunkIndex > 0 && (_nextChunkIndex % config.chunksPerBossMilestone) == 0)
                {
                    SpawnNextChunk();
                }
                else
                {
                    _nextChunkIndex++;
                    if ((_nextChunkIndex % config.chunksPerBossMilestone) == 0)
                    {
                        SpawnNextChunk();
                    }
                }
            }
        }

        private void PrewarmPools()
        {
            if (config == null)
            {
                return;
            }

            GameObject poolObj = new GameObject("ChunkPoolRoot");
            poolObj.transform.SetParent(transform, false);
            _poolRoot = poolObj.transform;

            for (int i = 0; i < config.chunkCatalog.Count; i++)
            {
                PrewarmDefinition(config.chunkCatalog[i], 2);
            }

            if (config.bossArenaDefinition != null)
            {
                PrewarmDefinition(config.bossArenaDefinition, 1);
            }
        }

        private void PrewarmDefinition(EndlessChunkDefinition def, int count)
        {
            if (def == null || def.prefab == null)
            {
                return;
            }

            if (!_pools.TryGetValue(def, out Queue<EndlessChunkInstance> queue))
            {
                queue = new Queue<EndlessChunkInstance>(count);
                _pools[def] = queue;
            }

            for (int i = 0; i < count; i++)
            {
                EndlessChunkInstance inst = Instantiate(def.prefab, _poolRoot);
                inst.InitializeDefinition(def);
                inst.gameObject.SetActive(false);
                queue.Enqueue(inst);
            }
        }

        private void SpawnNextChunk()
        {
            if (config == null)
            {
                return;
            }

            int idx = _nextChunkIndex++;
            bool isBoss = idx > 0 && config.chunksPerBossMilestone > 0 && (idx % config.chunksPerBossMilestone == 0);

            EndlessChunkDefinition def = isBoss && config.bossArenaDefinition != null
                ? config.bossArenaDefinition
                : PickNextStandardChunk(idx);

            if (def == null || def.prefab == null)
            {
                return;
            }

            if (isBoss)
            {
                _bossMilestoneCount++;
            }

            EndlessChunkInstance inst = RentChunk(def);
            inst.Activate(idx, _nextChunkStartZ, _currentTier, _bossMilestoneCount);
            _nextChunkStartZ += inst.LengthZ;
            _activeChunks.Add(inst);
        }

        private EndlessChunkDefinition PickNextStandardChunk(int chunkIndex)
        {
            if (config.chunkCatalog == null || config.chunkCatalog.Count == 0)
            {
                return null;
            }

            if (chunkIndex == 0)
            {
                _lastChunkId = config.chunkCatalog[0].chunkId;
                return config.chunkCatalog[0];
            }

            _eligibleBuffer.Clear();
            float totalWeight = 0f;

            for (int i = 0; i < config.chunkCatalog.Count; i++)
            {
                EndlessChunkDefinition candidate = config.chunkCatalog[i];
                if (candidate == null || candidate.minTier > _currentTier)
                {
                    continue;
                }
                if (config.chunkCatalog.Count > 1 && candidate.chunkId == _lastChunkId)
                {
                    continue;
                }

                _eligibleBuffer.Add(candidate);
                totalWeight += Mathf.Max(0.01f, candidate.weight);
            }

            if (_eligibleBuffer.Count == 0)
            {
                return config.chunkCatalog[0];
            }

            float roll = Random.Range(0f, totalWeight);
            float accum = 0f;
            for (int i = 0; i < _eligibleBuffer.Count; i++)
            {
                accum += Mathf.Max(0.01f, _eligibleBuffer[i].weight);
                if (roll <= accum)
                {
                    _lastChunkId = _eligibleBuffer[i].chunkId;
                    return _eligibleBuffer[i];
                }
            }

            EndlessChunkDefinition fallback = _eligibleBuffer[_eligibleBuffer.Count - 1];
            _lastChunkId = fallback.chunkId;
            return fallback;
        }

        private EndlessChunkInstance RentChunk(EndlessChunkDefinition def)
        {
            if (_pools.TryGetValue(def, out Queue<EndlessChunkInstance> queue) && queue.Count > 0)
            {
                return queue.Dequeue();
            }

            EndlessChunkInstance inst = Instantiate(def.prefab, _poolRoot);
            inst.InitializeDefinition(def);
            return inst;
        }

        private void ReturnChunkToPool(EndlessChunkInstance inst)
        {
            if (inst == null)
            {
                return;
            }

            inst.DeactivateAndReturnToPool();
            if (inst.Definition != null)
            {
                if (!_pools.TryGetValue(inst.Definition, out Queue<EndlessChunkInstance> queue))
                {
                    queue = new Queue<EndlessChunkInstance>();
                    _pools[inst.Definition] = queue;
                }
                queue.Enqueue(inst);
            }
        }
    }
}

