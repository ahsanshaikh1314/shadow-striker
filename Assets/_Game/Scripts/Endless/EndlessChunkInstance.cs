using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessChunkInstance : MonoBehaviour
    {
        private GuardBase[] _guards;
        private LaserHazard[] _lasers;
        private HidingSpot[] _hidingSpots;
        private TurretHazard[] _turrets;
        private TurretSwitch[] _switches;
        private BossArenaController _bossArena;

        private Vector3[] _guardLocalPos;
        private Quaternion[] _guardLocalRot;
        private Vector3[] _laserLocalPos;

        public EndlessChunkDefinition Definition { get; private set; }
        public int ChunkIndex { get; private set; }
        public float StartZ { get; private set; }
        public float LengthZ { get; private set; }
        public float EndZ => StartZ + LengthZ;

        public GuardBase[] Guards => _guards;
        public LaserHazard[] Lasers => _lasers;

        public void InitializeDefinition(EndlessChunkDefinition def)
        {
            Definition = def;
            LengthZ = def != null ? def.lengthZ : 24f;
        }

        private void Awake()
        {
            _guards = GetComponentsInChildren<GuardBase>(true);
            _lasers = GetComponentsInChildren<LaserHazard>(true);
            _hidingSpots = GetComponentsInChildren<HidingSpot>(true);
            _bossArena = GetComponentInChildren<BossArenaController>(true);
            _turrets = GetComponentsInChildren<TurretHazard>(true);
            _switches = GetComponentsInChildren<TurretSwitch>(true);

            _guardLocalPos = new Vector3[_guards.Length];
            _guardLocalRot = new Quaternion[_guards.Length];
            for (int i = 0; i < _guards.Length; i++)
            {
                _guardLocalPos[i] = transform.InverseTransformPoint(_guards[i].transform.position);
                _guardLocalRot[i] = Quaternion.Inverse(transform.rotation) * _guards[i].transform.rotation;
            }

            _laserLocalPos = new Vector3[_lasers.Length];
            for (int i = 0; i < _lasers.Length; i++)
            {
                _laserLocalPos[i] = transform.InverseTransformPoint(_lasers[i].transform.position);
            }
        }

        public void Activate(int chunkIndex, float startZ, int tier, int bossMilestoneIndex)
        {
            ChunkIndex = chunkIndex;
            StartZ = startZ;
            if (Definition != null)
            {
                LengthZ = Definition.lengthZ;
            }

            transform.SetPositionAndRotation(new Vector3(0f, 0f, startZ), Quaternion.identity);
            gameObject.SetActive(true);

            for (int i = 0; i < _guards.Length; i++)
            {
                GuardBase guard = _guards[i];
                if (guard == null) continue;

                guard.gameObject.SetActive(true);
                Vector3 worldPos = transform.TransformPoint(_guardLocalPos[i]);
                Quaternion worldRot = transform.rotation * _guardLocalRot[i];
                guard.RebindSpawnPose(worldPos, worldRot);
                guard.ResetState();
            }

            for (int i = 0; i < _lasers.Length; i++)
            {
                LaserHazard laser = _lasers[i];
                if (laser == null) continue;

                laser.gameObject.SetActive(true);
                Vector3 worldPos = transform.TransformPoint(_laserLocalPos[i]);
                laser.RebindStartPosition(worldPos);
                laser.SetAlarm(tier >= 3);
                laser.ResetState();
            }

            for (int i = 0; i < _hidingSpots.Length; i++)
            {
                HidingSpot spot = _hidingSpots[i];
                if (spot == null) continue;

                spot.gameObject.SetActive(true);
                spot.ResetState();
            }

            foreach (TurretHazard turret in _turrets)
            {
                turret.gameObject.SetActive(true);
                turret.Rebase();
                turret.ResetState();
            }
            foreach (TurretSwitch turretSwitch in _switches)
            {
                turretSwitch.gameObject.SetActive(true);
                turretSwitch.ResetState();
            }

            if (_bossArena != null)
            {
                _bossArena.ResetForArena(this, bossMilestoneIndex);
            }
        }

        public void DeactivateAndReturnToPool()
        {
            for (int i = 0; i < _hidingSpots.Length; i++)
            {
                if (_hidingSpots[i] != null)
                {
                    _hidingSpots[i].ForceEvictOccupant();
                }
            }

            gameObject.SetActive(false);
        }

        public void ApplyStormSweep(float stormFrontZ)
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardBase guard = _guards[i];
                if (guard != null && guard.gameObject.activeSelf && guard.CurrentState != GuardState.Dead)
                {
                    if (guard.transform.position.z < stormFrontZ - 1.5f)
                    {
                        guard.ForceConsumeByStorm();
                    }
                }
            }

            for (int i = 0; i < _lasers.Length; i++)
            {
                LaserHazard laser = _lasers[i];
                if (laser != null && laser.gameObject.activeSelf)
                {
                    if (laser.transform.position.z < stormFrontZ - 1.0f)
                    {
                        laser.gameObject.SetActive(false);
                    }
                }
            }

            foreach (TurretHazard turret in _turrets)
            {
                if (turret.transform.position.z < stormFrontZ - 1f) turret.gameObject.SetActive(false);
            }

            for (int i = 0; i < _hidingSpots.Length; i++)
            {
                HidingSpot spot = _hidingSpots[i];
                if (spot != null && spot.gameObject.activeSelf)
                {
                    if (spot.transform.position.z < stormFrontZ)
                    {
                        spot.ForceEvictOccupant();
                        spot.gameObject.SetActive(false);
                    }
                }
            }
        }

        public void UpdateVisionCulling(float playerZ, float cullDistZ)
        {
            for (int i = 0; i < _guards.Length; i++)
            {
                GuardBase guard = _guards[i];
                if (guard != null && guard.gameObject.activeSelf && guard.CurrentState != GuardState.Dead)
                {
                    bool culled = Mathf.Abs(guard.transform.position.z - playerZ) > cullDistZ;
                    guard.SetVisionCulled(culled);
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
            foreach (LaserHazard laser in _lasers)
            {
                if (laser != null) laser.ShiftOrigin(delta);
            }
        }

        public void StunTurrets(Vector3 origin, float radius, float seconds)
        {
            foreach (TurretHazard turret in _turrets)
            {
                if (turret.gameObject.activeInHierarchy && (turret.transform.position - origin).sqrMagnitude <= radius * radius)
                {
                    turret.PowerDown(seconds);
                }
            }
        }
    }
}

