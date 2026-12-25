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
        private Loadout _loadout;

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
            _loadout = FindAnyObjectByType<Loadout>();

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
            GroundPattern.SetShift(0f);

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
            player.GetComponent<PlayerDash>()?.ShiftOrigin(delta);
            if (_loadout != null) _loadout.ShiftOrigin(delta);
            AlarmNet.ShiftOrigin(delta);
            if (_feedback != null) _feedback.ShiftOrigin(delta);
            if (_orbs != null) _orbs.ShiftOrigin(delta);
            foreach (EndlessChunkInstance room in _activeChunks) room.ApplyOriginShift(shiftZ);

            _nextEntrance += delta;
            TotalOriginShiftZ += shiftZ;
            GroundPattern.SetShift(TotalOriginShiftZ);
            return true;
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

        /// <summary>Notes down where a room that is standing lies, for a run to be taken up there.</summary>
        public bool Describe(int index, RunSave save)
        {
            EndlessChunkInstance room = _activeChunks.Find(r => r.ChunkIndex == index);
            if (room == null || _deck == null) return false;
            save.room = index;
            save.roomId = room.Definition.chunkId;
            save.mirrored = room.IsMirrored;
            save.entranceX = room.Entrance.x;
            save.shift = room.Entrance.z + TotalOriginShiftZ;
            save.themes = new List<int>(_deck.Themes).ToArray();
            return true;
        }

        /// <summary>Puts the player just inside the door of the room a run was taken up in.</summary>
        public void StandAtDoor(RunSave save)
        {
            player.TeleportTo(new Vector3(save.entranceX, player.transform.position.y, 1.5f));
            cameraFollow?.SnapToTarget();
        }

        /// <summary>
        /// Lays the world out again from the room a run was left in, and puts the player inside its door.
        /// False if that room is no longer in the game.
        /// </summary>
        public bool Resume(RunSave save)
        {
            RoomCard saved = _cards.Find(c => c.Id == save.roomId);
            if (saved == null || player == null) return false;

            for (int i = _activeChunks.Count - 1; i >= 0; i--) ReturnChunkToPool(_activeChunks[i]);
            _activeChunks.Clear();
            CurrentRoom = null;
            _deck = new RoomDeck(_cards, _rng);
            _deck.Restore(save.themes, save.room, saved);
            _nextChunkIndex = save.room;
            _nextEntrance = new Vector3(save.entranceX, 0f, 0f);
            TotalOriginShiftZ = save.shift;
            GroundPattern.SetShift(TotalOriginShiftZ);

            SpawnNextChunk(saved, save.mirrored);
            for (int i = 0; i < 2; i++) SpawnNextChunk();
            for (int i = 0; i < 2; i++) while (_activeChunks[i].PlaceNext()) { }

            StandAtDoor(save);
            TrackRoom(player.transform.position.z);
            foreach (EndlessChunkInstance room in _activeChunks) room.UpdateVisionCulling(player.transform.position.z, config.visionCullDistanceZ);
            return true;
        }

        private void SpawnNextChunk(RoomCard card = null, bool mirrored = false)
        {
            bool first = _activeChunks.Count == 0; // nothing behind it, so its back is walled off
            int index = _nextChunkIndex++;
            int zone = config.ZoneOf(index);
            if (card == null) card = _deck.Next(index, _nextEntrance.x, out mirrored);
            int theme = _deck.ThemeOf(zone);

            EndlessChunkDefinition def = _byId[card.Id];
            Queue<EndlessChunkInstance> pool = PoolOf(def);
            EndlessChunkInstance room = pool.Count > 0 ? pool.Dequeue() : CreateChunk(def);
            room.Activate(new RoomPlacement
            {
                Index = index,
                First = first,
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
