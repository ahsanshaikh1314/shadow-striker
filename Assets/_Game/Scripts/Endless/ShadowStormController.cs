using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public enum StormStage { RisingWind, Downpour, BlackLightning, TheMaw }

    /// <summary>
    /// The storm that hunts the player north. It paces itself to the room the player is in, never falls
    /// far behind, and grows worse in four announced stages until the zone's boss is dead. Round a boss
    /// fight it closes in as a ring.
    /// </summary>
    public class ShadowStormController : MonoBehaviour, IResettable
    {
        private const float HurtInterval = 0.5f;
        private const float SurgeSpeed = 8f;
        private const float PlayerBoltDelay = 0.05f;

        public static readonly string[] StageNames = { "RISING WIND", "DOWNPOUR", "BLACK LIGHTNING", "THE MAW" };

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private EndlessWorldStreamer streamer;
        [SerializeField] private StormVisuals visuals;
        [SerializeField] private Material boltMarkMaterial;
        [SerializeField] private Material boltMaterial;

        private float _zoneClock;
        private float _holdTimer;
        private float _hurtTimer;
        private float _boltTimer;
        private float _surgeTimer;
        private float _surgeLeft;
        private bool _surgeWarned;
        private bool _stageWarned;
        private float _reportTimer;

        private bool _ringActive;
        private Vector3 _ringCenter;
        private float _ringTime;
        private float _wallLimitZ;

        /// <summary>Raised where one of the storm's own bolts has struck.</summary>
        public event System.Action<Vector3> BoltLanded;

        public float StormFrontZ { get; private set; }
        public StormStage Stage { get; private set; }
        public float Gap => playerTransform != null ? playerTransform.position.z - StormFrontZ : 0f;
        public bool RingActive => _ringActive;
        /// <summary>Safe ground left between the player and the storm, or its ring, in metres.</summary>
        public float Distance => _ringActive ? RingRadius - Flat(playerTransform.position - _ringCenter).magnitude : Gap;
        public float RingRadius => config == null ? 0f
            : Mathf.Lerp(config.ringStartRadius, config.ringEndRadius, _ringTime / config.ringSeconds);

        private int Room => streamer != null ? streamer.CurrentRoomIndex : 0;
        private int Zone => config.ZoneOf(Room);

        /// <summary>Metres a second right now, before any surge.</summary>
        public float Speed
        {
            get
            {
                EndlessChunkInstance room = streamer != null ? streamer.CurrentRoom : null;
                float length = room != null ? room.LengthZ : 24f;
                float best = room != null && room.Definition != null ? room.Definition.bestSeconds : 10f;
                return length / (Mathf.Max(1f, best) * config.StormSlack(Zone));
            }
        }

        /// <summary>Seconds until the storm worsens; zero once it cannot.</summary>
        public float SecondsToNextStage => (int)Stage < config.stormStageSeconds.Length
            ? Mathf.Max(0f, config.stormStageSeconds[(int)Stage] - _zoneClock) : 0f;

        private void Awake()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
            if (playerTransform == null && playerController != null) playerTransform = playerController.transform;
            if (streamer == null) streamer = FindAnyObjectByType<EndlessWorldStreamer>();
        }

        private void OnEnable()
        {
            GameEvents.OnGuardDefeated += HandleGuardDefeated;
            GameEvents.OnAlarmRaised += HandleAlarm;
            GameEvents.OnBoltCalled += Bolt;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardDefeated -= HandleGuardDefeated;
            GameEvents.OnAlarmRaised -= HandleAlarm;
            GameEvents.OnBoltCalled -= Bolt;
            StormStrike.ClearAll();
        }

        private void Update()
        {
            if (config == null || playerTransform == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            float dt = Time.deltaTime;
            if (_ringActive)
            {
                _ringTime = Mathf.Min(config.ringSeconds, _ringTime + dt);
            }
            else if (_holdTimer > 0f)
            {
                _holdTimer -= dt;
            }
            else
            {
                _zoneClock += dt;
                UpdateStage();
                Advance(dt);
                Bolts(dt);
            }

            Hurt(dt);
            Report(dt);
        }

        private void UpdateStage()
        {
            if ((int)Stage >= config.stormStageSeconds.Length) return;
            float left = SecondsToNextStage;
            if (!_stageWarned && left <= config.stormStageWarning)
            {
                _stageWarned = true;
                EndlessEvents.RaiseStatusBanner($"{StageNames[(int)Stage + 1]} IN {Mathf.CeilToInt(left)} SECONDS");
            }
            if (left > 0f) return;

            Stage++;
            _stageWarned = false;
            _boltTimer = 1f;
            _surgeTimer = config.surgeInterval;
            EndlessEvents.RaiseStatusBanner(StageNames[(int)Stage]);
            if (visuals != null) visuals.Thunder(1f);
        }

        private void Advance(float dt)
        {
            float step = Speed * dt;
            if (Stage == StormStage.TheMaw)
            {
                _surgeTimer -= dt;
                if (!_surgeWarned && _surgeTimer <= config.surgeWarning)
                {
                    _surgeWarned = true;
                    EndlessEvents.RaiseStatusBanner("STORM SURGE!");
                    if (visuals != null) visuals.Flash(config.surgeWarning);
                }
                if (_surgeTimer <= 0f)
                {
                    _surgeTimer = config.surgeInterval;
                    _surgeWarned = false;
                    _surgeLeft = config.surgeMetres;
                }
            }
            if (_surgeLeft > 0f)
            {
                float surge = Mathf.Min(_surgeLeft, SurgeSpeed * dt);
                _surgeLeft -= surge;
                step += surge;
            }

            // Always close enough to matter, however far ahead the player runs.
            StormFrontZ = Mathf.Max(StormFrontZ + step, playerTransform.position.z - config.StormLeash(Zone));
        }

        private void Bolts(float dt)
        {
            if (Stage == StormStage.RisingWind) return;
            _boltTimer -= dt;
            if (_boltTimer > 0f) return;

            Vector3 at = playerTransform.position;
            if (Stage == StormStage.Downpour)
            {
                // Only the ground nearest the storm is unsafe.
                _boltTimer = config.downpourInterval;
                at.x += Random.Range(-4f, 4f);
                at.z = StormFrontZ + Random.Range(0.5f, 6f);
            }
            else
            {
                _boltTimer = config.lightningInterval;
            }
            Bolt(at);
        }

        /// <summary>Marks a circle, then strikes it.</summary>
        public void Bolt(Vector3 at)
        {
            StormStrike.Call(at, config.boltWarning, config.boltRadius, config.boltDamage, playerController,
                boltMarkMaterial, boltMaterial, HandleBoltLanded);
        }

        private void HandleBoltLanded(Vector3 at)
        {
            if (visuals != null) visuals.Thunder(0.5f);
            BoltLanded?.Invoke(at);
        }

        /// <summary>Lightning the player calls down. It harms nobody by itself; the caller decides who.</summary>
        public void PlayerBolt(Vector3 at, float radius, System.Action<Vector3> landed) =>
            StormStrike.Call(at, PlayerBoltDelay, radius, 0, null, boltMarkMaterial, boltMaterial, spot =>
            {
                if (visuals != null) visuals.Thunder(0.3f);
                landed(spot);
            });

        private void Hurt(float dt)
        {
            _hurtTimer -= dt;
            if (!PlayerCaught || _hurtTimer > 0f || playerController == null || playerController.IsDead) return;
            _hurtTimer = HurtInterval;
            using (DamageTag.As("THE STORM")) playerController.TakeStormDamage(config.StormDamage(Room));
        }

        public bool PlayerCaught
        {
            get
            {
                if (playerTransform.position.z < StormFrontZ) return true;
                if (!_ringActive) return false;
                Vector3 offset = playerTransform.position - _ringCenter;
                offset.y = 0f;
                return offset.magnitude > RingRadius;
            }
        }

        private void LateUpdate()
        {
            if (visuals == null || playerTransform == null || config == null) return;
            visuals.Show(StormFrontZ, playerTransform.position, Distance, Danger(Distance), _ringActive, _ringCenter, RingRadius);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // None at the end of its leash, everything at arm's length.
        private float Danger(float distance) =>
            Mathf.InverseLerp(_ringActive ? 5f : config.StormLeash(Zone) - 0.5f, 1.5f, distance);

        private void Report(float dt)
        {
            _reportTimer -= dt;
            if (_reportTimer > 0f) return;
            _reportTimer = 0.1f;
            EndlessEvents.RaiseStormProximityChanged(Danger(Distance));
            EndlessEvents.RaiseStormChanged(Mathf.Max(0f, Distance), _ringActive ? config.ringStartRadius : config.StormLeash(Zone),
                Stage, _ringActive ? 0f : SecondsToNextStage);
        }

        /// <summary>Closes in on a boss fight from every side.</summary>
        public void BeginRing(Vector3 center, float wallLimitZ)
        {
            _ringActive = true;
            _ringCenter = Flat(center);
            _ringTime = 0f;
            _wallLimitZ = wallLimitZ;
            _surgeLeft = 0f;
            StormFrontZ = Mathf.Min(StormFrontZ, wallLimitZ);
            StormStrike.ClearAll();
        }

        /// <summary>The boss is dead: the storm draws breath and starts the next zone afresh.</summary>
        public void EndRing()
        {
            _ringActive = false;
            _holdTimer = config.stormHoldAfterBoss;
            ResetStage();
        }

        public void Store(RunSave save)
        {
            save.stormClock = _zoneClock;
            save.stormStage = (int)Stage;
        }

        /// <summary>Takes up a run that was put by: as fierce as it had grown, but starting from behind again.</summary>
        public void Restore(RunSave save)
        {
            _zoneClock = save.stormClock;
            Stage = (StormStage)save.stormStage;
            _surgeTimer = config.surgeInterval;
            _boltTimer = 2f;
        }

        private void ResetStage()
        {
            _zoneClock = 0f;
            _stageWarned = false;
            _surgeWarned = false;
            _surgeLeft = 0f;
            Stage = StormStage.RisingWind;
        }

        /// <summary>An alarm gives ground away, though never all of it.</summary>
        public void LurchForward(float meters)
        {
            if (_ringActive || playerTransform == null) return;
            StormFrontZ = Mathf.Max(StormFrontZ, Mathf.Min(StormFrontZ + Mathf.Max(0f, meters), playerTransform.position.z - 1.5f));
        }

        /// <summary>Room to breathe after a death cheated: the front falls back, or a boss's ring opens out again.</summary>
        public void Relent(float meters)
        {
            if (_ringActive) _ringTime *= 0.4f;
            PushBack(meters);
        }

        public void PushBack(float meters)
        {
            if (!_ringActive) StormFrontZ -= Mathf.Max(0f, meters);
        }

        /// <summary>Brings the storm up to ground that has just been removed.</summary>
        public void AdvanceTo(float z)
        {
            if (_ringActive) z = Mathf.Min(z, _wallLimitZ);
            StormFrontZ = Mathf.Max(StormFrontZ, z);
        }

        public void Hold(float seconds) => _holdTimer = Mathf.Max(_holdTimer, seconds);

        /// <summary>For testing: jumps to the moment before the next stage.</summary>
        public void SkipToNextStage()
        {
            if ((int)Stage < config.stormStageSeconds.Length) _zoneClock = config.stormStageSeconds[(int)Stage];
        }

        public void ApplyOriginShift(float shiftZ)
        {
            StormFrontZ -= shiftZ;
            _wallLimitZ -= shiftZ;
            _ringCenter.z -= shiftZ;
            StormStrike.ShiftOrigin(new Vector3(0f, 0f, -shiftZ));
        }

        public void ResetState()
        {
            StormFrontZ = config != null ? config.stormStartZ : -8f;
            _holdTimer = 0f;
            _hurtTimer = 0f;
            _boltTimer = 0f;
            _ringActive = false;
            _ringTime = 0f;
            ResetStage();
            StormStrike.ClearAll();
            EndlessEvents.RaiseStormProximityChanged(0f);
        }

        // Every kill buys ground, a quiet one more, a champion most.
        private void HandleGuardDefeated(GuardBase guard, bool ambush)
        {
            if (config == null) return;
            PushBack(guard.IsElite ? config.stormElitePushback : ambush ? config.stormAmbushPushback : config.stormKillPushback);
        }

        private void HandleAlarm()
        {
            LurchForward(config.stormAlarmLurch);
            EndlessEvents.RaiseStatusBanner("ALARM! STORM CLOSING IN");
        }
    }
}
