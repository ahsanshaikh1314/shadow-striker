using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Lays an endless run's rooms end to end: deals them from the deck, lines each entrance up with the
    /// gate before it, fills a room as the player nears it and takes it away once it is behind.
    /// </summary>
    public class EndlessWorldStreamer : MonoBehaviour, IResettable
    {
        private const float BuildAhead = 48f; // floor kept ready in front of the player
        private const float KeepBehind = 30f; // anything further back is taken by the storm and reused

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private ShadowStormController stormController;
        [SerializeField] private GuardPool guardPool;

        private Transform _poolRoot;
        private readonly Dictionary<EndlessChunkDefinition, Queue<EndlessChunkInstance>> _pools =
            new Dictionary<EndlessChunkDefinition, Queue<EndlessChunkInstance>>();
        private readonly Dictionary<string, EndlessChunkDefinition> _byId = new Dictionary<string, EndlessChunkDefinition>();
        private readonly List<RoomCard> _cards = new List<RoomCard>();
        private readonly List<EndlessChunkInstance> _activeChunks = new List<EndlessChunkInstance>();

        private System.Random _rng;
        private RoomDeck _deck;
        private int _nextChunkIndex;
        private Vector3 _nextEntrance; // where the next room's porch has to begin
        private float _cullTimer;

        private CombatFeedback _feedback;
        private XpOrbs _orbs;

        public float TotalOriginShiftZ { get; private set; }
        /// <summary>The room the player is in, and its number counted from 0.</summary>
        public EndlessChunkInstance CurrentRoom { get; private set; }
        public int CurrentRoomIndex => CurrentRoom != null ? CurrentRoom.ChunkIndex : 0;
        public IReadOnlyList<EndlessChunkInstance> ActiveRooms => _activeChunks;

        /// <summary>Deals the same run every time when set. For testing.</summary>
        public int? Seed { get; set; }

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (cameraFollow == null) cameraFollow = FindAnyObjectByType<TopDownCameraFollow>();
            if (stormController == null) stormController = FindAnyObjectByType<ShadowStormController>();
            if (guardPool == null) guardPool = FindAnyObjectByType<GuardPool>();
            _feedback = FindAnyObjectByType<CombatFeedback>();
            _orbs = FindAnyObjectByType<XpOrbs>();

            PrewarmPools();
        }

        private void Update()
        {
            if (config == null || player == null || _activeChunks.Count == 0) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            float playerZ = player.transform.position.z;

            // At most one room and one guard a frame, which is far quicker than anyone can run.
            if (_nextEntrance.z < playerZ + BuildAhead)
            {
                SpawnNextChunk();
            }
            else
            {
                PlaceNextGuard();
            }
            RemoveChunksBehind(playerZ);
            TrackRoom(playerZ);

            _cullTimer -= Time.deltaTime;
            if (_cullTimer <= 0f)
            {
                _cullTimer = 0.25f;
                foreach (EndlessChunkInstance room in _activeChunks) room.UpdateVisionCulling(playerZ, config.visionCullDistanceZ);
            }

            if (stormController != null)
            {
                float stormZ = stormController.StormFrontZ;
                foreach (EndlessChunkInstance room in _activeChunks) room.ApplyStormSweep(stormZ);
            }
        }

        // Only this room and the next hold guards that matter; one further back gives its own up.
        private void PlaceNextGuard()
        {
            foreach (EndlessChunkInstance room in _activeChunks)
            {
                if (room.ChunkIndex < CurrentRoomIndex - 1 && room.Guards.Count > 0) room.ReleaseGuards();
                if (room.ChunkIndex >= CurrentRoomIndex && room.ChunkIndex <= CurrentRoomIndex + 1 && room.PlaceNext()) return;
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
                if (!swallowed && trailing.EndZ >= playerZ - KeepBehind) return;

                if (stormController != null) stormController.AdvanceTo(trailing.EndZ);
                ReturnChunkToPool(trailing);
                _activeChunks.RemoveAt(0);
            }
        }

        // Rooms only count forwards: stepping back through a gate is not a new room.
        private void TrackRoom(float playerZ)
        {
            foreach (EndlessChunkInstance room in _activeChunks)
            {
                if (playerZ < room.StartZ || playerZ >= room.EndZ) continue;
                if (CurrentRoom != null && room.ChunkIndex <= CurrentRoom.ChunkIndex) return;
                if (CurrentRoom != null) CurrentRoom.Leave();
                CurrentRoom = room;
                RunModifiers.Active.EnemyDamageMultiplier = config.EnemyDamage(room.ChunkIndex);
                EndlessEvents.RaiseRoomEntered(room.ChunkIndex);
                room.Enter();
                return;
            }
        }

        public void ResetState()
        {
            for (int i = _activeChunks.Count - 1; i >= 0; i--) ReturnChunkToPool(_activeChunks[i]);
            _activeChunks.Clear();

            _rng = new System.Random(Seed ?? Random.Range(0, int.MaxValue));
            _deck = new RoomDeck(_cards, _rng);
            _nextChunkIndex = 0;
            _nextEntrance = Vector3.zero;
            CurrentRoom = null;
            _cullTimer = 0f;
            TotalOriginShiftZ = 0f;

            for (int i = 0; i < 3; i++) SpawnNextChunk();
            // Nobody is watching yet, so the first rooms can be filled at once.
            for (int i = 0; i < 2; i++) while (_activeChunks[i].PlaceNext()) { }
            if (player == null) return;
            TrackRoom(player.transform.position.z);
            foreach (EndlessChunkInstance room in _activeChunks) room.UpdateVisionCulling(player.transform.position.z, config.visionCullDistanceZ);
        }

        public bool TryPerformOriginShift(bool force = false)
        {
            if (config == null || player == null) return false;

            float playerZ = player.transform.position.z;
            if (!force && playerZ < config.originShiftThresholdZ) return false;

            float shiftZ = playerZ - 2f;
            if (shiftZ <= 1f) return false;

            Vector3 delta = new Vector3(0f, 0f, -shiftZ);
            player.TeleportTo(player.transform.position + delta);
            cameraFollow?.ApplyOriginShift(delta);
            stormController?.ApplyOriginShift(shiftZ);
            Projectile.ApplyOriginShiftToAllActive(delta);
            Bomb.ShiftOrigin(delta);
            player.GetComponent<PlayerAbilities>()?.ShiftOrigin(delta);
            AlarmNet.ShiftOrigin(delta);
            if (_feedback != null) _feedback.ShiftOrigin(delta);
            if (_orbs != null) _orbs.ShiftOrigin(delta);
            foreach (EndlessChunkInstance room in _activeChunks) room.ApplyOriginShift(shiftZ);

            _nextEntrance += delta;
            TotalOriginShiftZ += shiftZ;
            return true;
        }

        public GuardBase FindNearestAliveGuard(Vector3 origin, float maxRadius, bool excludeBoss)
        {
            GuardBase best = null;
            float bestSqr = maxRadius * maxRadius;
            foreach (EndlessChunkInstance room in _activeChunks)
            {
                foreach (GuardBase guard in room.Guards)
                {
                    if (guard == null || !guard.gameObject.activeSelf || guard.CurrentState == GuardState.Dead) continue;
                    if (excludeBoss && guard.IsBoss) continue;
                    float sqr = Flat(guard.transform.position - origin).sqrMagnitude;
                    if (sqr <= 0.05f || sqr > bestSqr) continue;
                    bestSqr = sqr;
                    best = guard;
                }
            }
            return best;
        }

        public void ReduceNearbySentinelAwareness(Vector3 origin, float radius, float fraction)
        {
            foreach (EndlessChunkInstance room in _activeChunks)
            {
                foreach (GuardBase guard in room.Guards)
                {
                    if (guard is SentinelGuard sentinel && sentinel.gameObject.activeSelf && sentinel.CurrentState != GuardState.Dead
                        && Flat(sentinel.transform.position - origin).sqrMagnitude <= radius * radius)
                    {
                        sentinel.ReduceAwareness(fraction);
                    }
                }
            }
        }

        public bool TryEmpNearestLaser(Vector3 origin, float radius, float disableDuration)
        {
            LaserHazard best = null;
            float bestSqr = radius * radius;
            foreach (EndlessChunkInstance room in _activeChunks)
            {
                foreach (LaserHazard laser in room.Lasers)
                {
                    if (!laser.gameObject.activeInHierarchy) continue;
                    float sqr = Flat(laser.transform.position - origin).sqrMagnitude;
                    if (sqr > bestSqr) continue;
                    bestSqr = sqr;
                    best = laser;
                }
            }
            if (best == null) return false;
            best.TriggerEmpDisable(disableDuration);
            return true;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public void StunTurrets(Vector3 origin, float radius, float seconds)
        {
            foreach (EndlessChunkInstance room in _activeChunks) room.StunTurrets(origin, radius, seconds);
        }

        /// <summary>For testing: straight to this zone's boss.</summary>
        public void WarpToNextBossArena() => WarpTo(config.ZoneOf(CurrentRoomIndex) * RoomDeck.RoomsPerZone - 1);

        /// <summary>For testing: straight to the first room of the next zone.</summary>
        public void WarpToNextZone() => WarpTo(config.ZoneOf(CurrentRoomIndex) * RoomDeck.RoomsPerZone);

        private void WarpTo(int index)
        {
            if (player == null || index <= CurrentRoomIndex) return;
            EndlessChunkInstance goal = _activeChunks.Find(r => r.ChunkIndex == index);
            if (goal == null)
            {
                _nextChunkIndex = index;
                SpawnNextChunk();
                goal = _activeChunks[_activeChunks.Count - 1];
            }
            player.TeleportTo(goal.Entrance + new Vector3(0f, 0f, 1f));
            cameraFollow?.SnapToTarget();
        }

        private void PrewarmPools()
        {
            if (config == null) return;

            GameObject poolObj = new GameObject("ChunkPoolRoot");
            poolObj.transform.SetParent(transform, false);
            _poolRoot = poolObj.transform;

            // The deck never deals a room again while it is still standing, so one of each is enough.
            foreach (EndlessChunkDefinition def in config.chunkCatalog)
            {
                if (def == null || def.prefab == null) continue;
                _byId[def.chunkId] = def;
                _cards.Add(new RoomCard
                {
                    Id = def.chunkId, Shape = def.shape, Kind = def.kind, MinZone = def.minZone, In = def.entranceX, Out = def.exitX
                });
                EndlessChunkInstance room = CreateChunk(def);
                room.gameObject.SetActive(false);
                PoolOf(def).Enqueue(room);
            }
        }

        private Queue<EndlessChunkInstance> PoolOf(EndlessChunkDefinition def)
        {
            if (!_pools.TryGetValue(def, out Queue<EndlessChunkInstance> queue)) _pools[def] = queue = new Queue<EndlessChunkInstance>();
            return queue;
        }

        private EndlessChunkInstance CreateChunk(EndlessChunkDefinition def)
        {
            EndlessChunkInstance room = Instantiate(def.prefab, _poolRoot);
            room.InitializeDefinition(def);
            return room;
        }

        private void SpawnNextChunk()
        {
            int index = _nextChunkIndex++;
            int zone = config.ZoneOf(index);
            RoomCard card = _deck.Next(index, _nextEntrance.x, out bool mirrored);
            int theme = _deck.ThemeOf(zone);

            EndlessChunkDefinition def = _byId[card.Id];
            Queue<EndlessChunkInstance> pool = PoolOf(def);
            EndlessChunkInstance room = pool.Count > 0 ? pool.Dequeue() : CreateChunk(def);
            room.Activate(new RoomPlacement
            {
                Index = index,
                Position = new Vector3(_nextEntrance.x - (mirrored ? -card.In : card.In), 0f, _nextEntrance.z),
                Mirrored = mirrored,
                Zone = zone,
                Theme = EndlessZones.Themes[theme],
                Look = config.zoneLooks[theme],
                Config = config,
                Guards = guardPool,
                Rng = _rng
            });
            _nextEntrance = room.Exit;
            _activeChunks.Add(room);
        }

        private void ReturnChunkToPool(EndlessChunkInstance room)
        {
            if (room == null) return;
            room.DeactivateAndReturnToPool();
            PoolOf(room.Definition).Enqueue(room);
        }
    }
}
