using System;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Level;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>What a room is told when it takes its place in a run.</summary>
    public sealed class RoomPlacement
    {
        public int Index;
        public bool First; // nothing stands behind it
        public Vector3 Position; // the south end of its porch, on the room's own middle line
        public bool Mirrored;
        public int Zone;
        public ZoneTheme Theme;
        public ZoneLook Look;
        public EndlessModeConfig Config;
        public GuardPool Guards;
        public System.Random Rng;
    }

    /// <summary>
    /// One room of an endless run. The walls are hand-made; which guards and dangers fill it, its colours
    /// and whether it is mirrored are decided each time it is used. It also keeps the gate shut until
    /// enough guards have fallen.
    /// </summary>
    public class EndlessChunkInstance : MonoBehaviour
    {
        [Serializable]
        public sealed class Hazard
        {
            public HazardType type;
            public GameObject[] parts = new GameObject[0];     // shown while it is on
            public MeshRenderer[] walls = new MeshRenderer[0]; // taken away while it is on, leaving windows
        }

        [SerializeField] private RoomSlot[] slots = new RoomSlot[0];
        [SerializeField] private Hazard[] hazards = new Hazard[0];
        [SerializeField] private EndlessGate gate;
        [SerializeField] private SealPlate lever;
        [SerializeField] private GameObject backWall; // only the first room of a run has nothing behind it
        [SerializeField] private Material roomMaterial;
        [SerializeField] private Material groundMaterial;
        [SerializeField] private Material accentMaterial;
        [SerializeField] private Material outsideMaterial;
        [SerializeField] private GameObject landBehind; // under the first room's back wall

        private NavGrid _nav;
        private GuardBase[] _residents; // built into the room, such as a boss
        private Vector3[] _residentPositions;
        private Quaternion[] _residentRotations;
        private LaserHazard[] _lasers;
        private HidingSpot[] _hidingSpots;
        private TurretHazard[] _turrets;
        private TurretSwitch[] _switches;
        private ThunderPlate[] _plates;
        private ForkRoom _fork;
        private ShrineRoom _shrine;
        private BossArenaController _bossArena;
        private Transform[] _parts;
        private Vector3[] _partPositions;
        private Quaternion[] _partRotations;
        private readonly List<MeshRenderer> _shell = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _grounds = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _accents = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _outsides = new List<MeshRenderer>();

        private readonly List<GuardBase> _guards = new List<GuardBase>();
        private readonly List<int> _lanes = new List<int>(); // of each guard, in step with the list above
        private readonly Queue<GuardOrder> _waiting = new Queue<GuardOrder>();
        private readonly List<List<Transform>> _rounds = new List<List<Transform>>();
        private readonly int[] _placed = new int[2];
        private RoomPlacement _placement;
        private bool _isCurrent;
        private int _shownOwed;

        public EndlessChunkDefinition Definition { get; private set; }
        public int ChunkIndex => _placement != null ? _placement.Index : 0;
        public int Zone => _placement != null ? _placement.Zone : 1;
        public ZoneTheme Theme => _placement?.Theme;
        public bool IsMirrored => _placement != null && _placement.Mirrored;
        public float StartZ { get; private set; }
        public float LengthZ => Definition != null ? Definition.lengthZ : 24f;
        public float EndZ => StartZ + LengthZ;

        public List<GuardBase> Guards => _guards;
        public LaserHazard[] Lasers => _lasers;
        public EndlessGate Gate => gate;
        public ForkRoom Fork => _fork;
        public ShrineRoom Shrine => _shrine;
        /// <summary>Guards still to be placed.</summary>
        public int Waiting => _waiting.Count;

        /// <summary>Where the middle of the entrance and of the gate are in the world.</summary>
        public Vector3 Entrance => FromRoom(Definition.entranceX, 0f);
        public Vector3 Exit => FromRoom(Definition.exitX, LengthZ);

        public void InitializeDefinition(EndlessChunkDefinition def) => Definition = def;

        private void Awake()
        {
            _nav = GetComponentInChildren<NavGrid>(true);
            // A boss's puppets are its own to bring out.
            _residents = Array.FindAll(GetComponentsInChildren<GuardBase>(true), g => !(g is PuppetCopy));
            _lasers = GetComponentsInChildren<LaserHazard>(true);
            _hidingSpots = GetComponentsInChildren<HidingSpot>(true);
            _turrets = GetComponentsInChildren<TurretHazard>(true);
            _switches = GetComponentsInChildren<TurretSwitch>(true);
            _plates = GetComponentsInChildren<ThunderPlate>(true);
            _fork = GetComponentInChildren<ForkRoom>(true);
            _shrine = GetComponentInChildren<ShrineRoom>(true);
            _bossArena = GetComponentInChildren<BossArenaController>(true);

            _residentPositions = Array.ConvertAll(_residents, g => transform.InverseTransformPoint(g.transform.position));
            _residentRotations = Array.ConvertAll(_residents, g => Quaternion.Inverse(transform.rotation) * g.transform.rotation);

            foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (part.GetComponentInParent<GuardBase>(true) != null) continue;
                if (part.sharedMaterial == roomMaterial) _shell.Add(part);
                else if (part.sharedMaterial == groundMaterial) _grounds.Add(part);
                else if (part.sharedMaterial == accentMaterial) _accents.Add(part);
                else if (part.sharedMaterial == outsideMaterial) _outsides.Add(part);
            }

            // The room as it was drawn, to put back or flip each time it is used.
            _parts = Array.FindAll(GetComponentsInChildren<Transform>(true),
                t => t != transform && t.GetComponentInParent<GuardBase>(true) == null);
            _partPositions = Array.ConvertAll(_parts, t => t.localPosition);
            _partRotations = Array.ConvertAll(_parts, t => t.localRotation);
        }

        /// <summary>A point given in the room's own coordinates, wherever and whichever way round it stands.</summary>
        public Vector3 FromRoom(float x, float z) => transform.position + new Vector3(IsMirrored ? -x : x, 0f, z);

        public Vector2 ToRoom(Vector3 world)
        {
            Vector3 local = world - transform.position;
            return new Vector2(IsMirrored ? -local.x : local.x, local.z);
        }

        public void Activate(RoomPlacement placement)
        {
            _placement = placement;
            _isCurrent = false;
            _shownOwed = -1;
            StartZ = placement.Position.z;
            transform.SetPositionAndRotation(placement.Position, Quaternion.identity);
            gameObject.SetActive(true);

            PutPartsBack();
            _nav.SetMirrored(placement.Mirrored);
            Dress(placement.Look);
            SetHazards();
            if (backWall != null) backWall.SetActive(placement.First);
            if (landBehind != null) landBehind.SetActive(placement.First);

            foreach (LaserHazard laser in _lasers)
            {
                laser.RebindStartPosition(laser.transform.position);
                laser.SetMirrored(placement.Mirrored);
                laser.SetAlarm(placement.Zone >= 3);
                laser.ResetState();
            }
            foreach (HidingSpot spot in _hidingSpots)
            {
                spot.gameObject.SetActive(true);
                spot.ResetState();
            }
            foreach (TurretHazard turret in _turrets)
            {
                turret.Rebase(placement.Mirrored);
                turret.ResetState();
            }
            foreach (TurretSwitch turretSwitch in _switches) turretSwitch.ResetState();
            foreach (ThunderPlate plate in _plates) plate.ResetState();

            ChooseGuards();
            SettleResidents();
            if (lever != null) lever.Rearm();
            if (_fork != null) _fork.Begin(this, placement.Rng);
            if (_shrine != null) _shrine.Begin();
            gate.Shut(NeedsKills ? SealOf(0) : 0);
            if (_bossArena != null) _bossArena.ResetForArena(this);
        }

        // Every part back to where it was drawn; in a mirrored room, to the same place on the other side.
        private void PutPartsBack()
        {
            bool flip = _placement.Mirrored;
            for (int i = 0; i < _parts.Length; i++)
            {
                Vector3 position = _partPositions[i];
                Quaternion rotation = _partRotations[i];
                if (flip)
                {
                    position.x = -position.x;
                    rotation = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
                }
                _parts[i].localPosition = position;
                _parts[i].localRotation = rotation;
            }
            Physics.SyncTransforms();
        }

        private void Dress(ZoneLook look)
        {
            foreach (MeshRenderer part in _shell) part.sharedMaterial = look.rooms;
            foreach (MeshRenderer part in _grounds) part.sharedMaterial = look.ground;
            foreach (MeshRenderer part in _accents) part.sharedMaterial = look.accent;
            foreach (MeshRenderer part in _outsides) part.sharedMaterial = look.outside;
        }

        private void SetHazards()
        {
            // The storm may have switched some off the last time round.
            foreach (LaserHazard laser in _lasers) laser.gameObject.SetActive(true);
            foreach (TurretHazard turret in _turrets) turret.gameObject.SetActive(true);

            int glassLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGlass);
            int wallLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            List<int> on = RoomFiller.Hazards(Array.ConvertAll(hazards, h => h.type), Definition.kind, _placement.Theme, _placement.Rng);
            for (int i = 0; i < hazards.Length; i++)
            {
                bool active = on.Contains(i);
                foreach (GameObject part in hazards[i].parts) part.SetActive(active);
                foreach (MeshRenderer wall in hazards[i].walls)
                {
                    wall.enabled = !active; // its window is among the parts
                    wall.gameObject.layer = active ? glassLayer : wallLayer;
                }
            }
        }

        private void ChooseGuards()
        {
            _waiting.Clear();
            _placed[0] = _placed[1] = 0;
            int lanes = Mathf.Max(1, Definition.lanes.Length);
            for (int lane = 0; lane < lanes; lane++)
            {
                int least = Definition.lanes.Length > 0 ? Definition.lanes[lane].seal : Definition.seal;
                List<GuardOrder> orders = RoomFiller.Guards(slots, lane, Definition.kind, ChunkIndex, Zone, _placement.Theme, least, _placement.Rng);
                _placed[lane] = orders.Count;
                foreach (GuardOrder order in orders) _waiting.Enqueue(order);
            }
        }

        // A boss belongs to its arena, so it only needs waking.
        private void SettleResidents()
        {
            for (int i = 0; i < _residents.Length; i++)
            {
                GuardBase guard = _residents[i];
                guard.gameObject.SetActive(true);
                guard.RebindSpawnPose(transform.TransformPoint(_residentPositions[i]), transform.rotation * _residentRotations[i]);
                guard.SetHealth(_placement.Config.BossHealth(guard.KindHealth, ChunkIndex));
                guard.ResetState();
                _guards.Add(guard);
                _lanes.Add(0);
            }
        }

        /// <summary>Brings in the next guard, one at a time so that no frame has to carry them all.</summary>
        public bool PlaceNext()
        {
            if (_waiting.Count == 0) return false;
            GuardOrder order = _waiting.Dequeue();
            GuardBase guard = _placement.Guards.Rent(order.Kind, transform);
            float[] route = order.Route();
            float yaw = order.Yaw();
            float[] turns = order.Headings();
            if (IsMirrored)
            {
                yaw = -yaw;
                for (int i = 0; i < turns.Length; i++) turns[i] = -turns[i];
            }
            guard.Station(FromRoom(route[0], route[1]), Quaternion.Euler(0f, yaw, 0f), order.Walks ? Round(route) : Array.Empty<Transform>(), turns, IsMirrored);
            guard.SetRank(order.Armoured, order.Elite);
            guard.SetHealth(_placement.Config.EnemyHealth(guard.KindHealth, order.Armoured, order.Elite, ChunkIndex));
            guard.ResetState();
            // A champion carries one trait, shown over its head.
            if (order.Elite) guard.SetTrait((EliteTrait)(1 + _placement.Rng.Next(Enum.GetValues(typeof(EliteTrait)).Length - 1)));
            _guards.Add(guard);
            _lanes.Add(order.Slot.lane);
            return true;
        }

        /// <summary>Brings in one more guard during a fight. It goes back to the pool with the rest.</summary>
        public GuardBase Reinforce(GuardKind kind, Vector3 position, float yaw)
        {
            GuardBase guard = _placement.Guards.Rent(kind, transform);
            guard.Station(position, Quaternion.Euler(0f, yaw, 0f), Array.Empty<Transform>(), Array.Empty<float>(), IsMirrored);
            guard.SetRank(false, false);
            guard.SetHealth(_placement.Config.EnemyHealth(guard.KindHealth, false, false, ChunkIndex));
            guard.ResetState();
            _guards.Add(guard);
            _lanes.Add(0);
            return guard;
        }

        private IReadOnlyList<Transform> Round(float[] route)
        {
            int index = _guards.Count;
            while (_rounds.Count <= index) _rounds.Add(new List<Transform>());
            List<Transform> points = _rounds[index];
            int count = route.Length / 2;
            while (points.Count < count)
            {
                Transform point = new GameObject($"Round_{index}_{points.Count}").transform;
                point.SetParent(transform, false);
                points.Add(point);
            }
            for (int i = 0; i < count; i++) points[i].position = FromRoom(route[i * 2], route[i * 2 + 1]);
            return count == points.Count ? points : points.GetRange(0, count);
        }

        private bool NeedsKills => Definition.kind != RoomKind.Fork && Definition.kind != RoomKind.Shrine && Definition.kind != RoomKind.Boss;

        /// <summary>Kills asked for on one side of a fork, or of the whole room.</summary>
        public int SealOf(int lane)
        {
            int asked = Definition.lanes.Length > 0 ? Definition.lanes[lane].seal : Definition.seal;
            return Mathf.Min(asked, _placed[lane]);
        }

        /// <summary>How many guards have still to fall there. One taken by the storm counts, so nobody is ever stuck.</summary>
        public int Owed(int lane)
        {
            int fallen = 0;
            for (int i = 0; i < _guards.Count; i++)
            {
                if (_lanes[i] == lane && (_guards[i] == null || _guards[i].CurrentState == GuardState.Dead)) fallen++;
            }
            return Mathf.Max(0, SealOf(lane) - fallen);
        }

        private void Update()
        {
            if (_placement == null || gate.IsOpen || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;

            bool open;
            if (_fork != null) open = _fork.PrizeTaken;
            else if (_shrine != null) open = _shrine.HasChosen;
            else if (_bossArena != null) return; // it opens the gate itself
            else
            {
                int owed = Owed(0);
                if (owed != _shownOwed)
                {
                    _shownOwed = owed;
                    gate.ShowOwed(owed);
                    ObjectiveChanged();
                }
                open = owed == 0 || (lever != null && lever.IsPressed);
            }
            if (open) OpenGate();
        }

        public void OpenGate()
        {
            if (gate.IsOpen) return;
            gate.Open(burst: true);
            EndlessEvents.RaiseGateOpened(this);
            ObjectiveChanged();
        }

        /// <summary>The player has just come in.</summary>
        public void Enter()
        {
            _isCurrent = true;
            if (_shrine != null) _shrine.Welcome();
            ObjectiveChanged();
        }

        public void Leave() => _isCurrent = false;

        /// <summary>Tells the HUD what stands between the player and the next room.</summary>
        public void ObjectiveChanged()
        {
            if (!_isCurrent) return;
            string text = string.Empty;
            if (gate.IsOpen) text = "GATE OPEN";
            else if (_fork != null) text = _fork.Chosen < 0 ? "CHOOSE A DOOR" : "TAKE THE REWARD";
            else if (_shrine != null) text = "PICK ONE REWARD";
            else if (_bossArena == null)
            {
                int owed = Owed(0);
                text = lever != null ? $"KILL {owed} OR USE PLATE" : $"KILL {owed} TO OPEN";
            }
            EndlessEvents.RaiseObjectiveChanged(text, gate.IsOpen ? gate.transform : null);
        }

        /// <summary>Gives the borrowed guards back once the room is well behind.</summary>
        public void ReleaseGuards()
        {
            _waiting.Clear();
            for (int i = _guards.Count - 1; i >= 0; i--)
            {
                if (Array.IndexOf(_residents, _guards[i]) < 0) _placement.Guards.Return(_guards[i]);
            }
            _guards.Clear();
            _lanes.Clear();
        }

        public void DeactivateAndReturnToPool()
        {
            foreach (HidingSpot spot in _hidingSpots) spot.ForceEvictOccupant();
            ReleaseGuards();
            _isCurrent = false;
            gameObject.SetActive(false);
        }

        public void ApplyStormSweep(float stormFrontZ)
        {
            foreach (GuardBase guard in _guards)
            {
                if (guard != null && guard.gameObject.activeSelf && guard.CurrentState != GuardState.Dead
                    && guard.transform.position.z < stormFrontZ - 1.5f)
                {
                    guard.ForceConsumeByStorm();
                }
            }

            foreach (LaserHazard laser in _lasers)
            {
                if (laser.gameObject.activeSelf && laser.transform.position.z < stormFrontZ - 1f) laser.gameObject.SetActive(false);
            }

            foreach (TurretHazard turret in _turrets)
            {
                if (turret.gameObject.activeSelf && turret.transform.position.z < stormFrontZ - 1f) turret.gameObject.SetActive(false);
            }

            foreach (HidingSpot spot in _hidingSpots)
            {
                if (!spot.gameObject.activeSelf || spot.transform.position.z >= stormFrontZ) continue;
                spot.ForceEvictOccupant();
                spot.gameObject.SetActive(false);
            }
        }

        public void UpdateVisionCulling(float playerZ, float cullDistZ)
        {
            foreach (GuardBase guard in _guards)
            {
                if (guard != null && guard.gameObject.activeSelf && guard.CurrentState != GuardState.Dead)
                {
                    guard.SetVisionCulled(Mathf.Abs(guard.transform.position.z - playerZ) > cullDistZ);
                }
            }
        }

        public void ApplyOriginShift(float shiftZ)
        {
            StartZ -= shiftZ;
            Vector3 delta = new Vector3(0f, 0f, -shiftZ);
            transform.position += delta;

            foreach (GuardBase guard in _guards)
            {
                if (guard != null) guard.ShiftOrigin(delta);
            }
            foreach (LaserHazard laser in _lasers) laser.ShiftOrigin(delta);
        }
    }
}
