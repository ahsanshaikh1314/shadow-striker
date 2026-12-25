using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessSpecialEffects : MonoBehaviour, IResettable
    {
        private struct ActiveSmoke
        {
            public HidingSpot Spot;
            public float Remaining;
        }

        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private EndlessWorldStreamer streamer;
        [SerializeField] private ShadowStormController storm;

        private readonly ActiveSmoke[] _smokePool = new ActiveSmoke[3];
        private int _smokeCursor;
        private int _chainDepth;
        private float _deflectCooldown;
        private float _shadowSurgeTimer;
        private float _empCooldown;
        private float _empCheckTimer;
        private int _obstacleMask;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (streamer == null) streamer = FindAnyObjectByType<EndlessWorldStreamer>();
            if (storm == null) storm = FindAnyObjectByType<ShadowStormController>();

            int obsLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            _obstacleMask = obsLayer >= 0 ? (1 << obsLayer) : 0;

            PrewarmSmokeShrouds();
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
            GameEvents.OnPlayerHiddenChanged += HandlePlayerHiddenChanged;
            RunModifiers.TryConsumeBladeDeflect = HandleTryConsumeBladeDeflect;
            GameEvents.OnAlarmRaised += HandleAlarm;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
            GameEvents.OnPlayerHiddenChanged -= HandlePlayerHiddenChanged;
            if (RunModifiers.TryConsumeBladeDeflect == HandleTryConsumeBladeDeflect)
            {
                RunModifiers.TryConsumeBladeDeflect = null;
            }
            GameEvents.OnAlarmRaised -= HandleAlarm;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (_deflectCooldown > 0f)
            {
                _deflectCooldown = Mathf.Max(0f, _deflectCooldown - dt);
            }

            if (_shadowSurgeTimer > 0f)
            {
                _shadowSurgeTimer -= dt;
                if (_shadowSurgeTimer <= 0f)
                {
                    RunModifiers.Active.TempSpeedBonus = Mathf.Max(0f, RunModifiers.Active.TempSpeedBonus - 0.35f);
                }
            }

            for (int i = 0; i < _smokePool.Length; i++)
            {
                if (_smokePool[i].Spot != null && _smokePool[i].Spot.gameObject.activeSelf)
                {
                    _smokePool[i].Remaining -= dt;
                    if (_smokePool[i].Remaining <= 0f)
                    {
                        _smokePool[i].Spot.ForceEvictOccupant();
                        _smokePool[i].Spot.gameObject.SetActive(false);
                    }
                }
            }

            if (_empCooldown > 0f)
            {
                _empCooldown = Mathf.Max(0f, _empCooldown - dt);
            }

            int empStacks = RunModifiers.Active.GetEffectStacks(BuffEffectType.EmpStep);
            if (empStacks > 0 && _empCooldown <= 0f && player != null && streamer != null)
            {
                _empCheckTimer -= dt;
                if (_empCheckTimer <= 0f)
                {
                    _empCheckTimer = 0.2f;
                    float duration = RunModifiers.Active.GetEffectValue(BuffEffectType.EmpStep);
                    streamer.StunTurrets(player.transform.position, 4f, 1.5f);
                    if (streamer.TryEmpNearestLaser(player.transform.position, 2.2f, Mathf.Max(1.0f, duration)))
                    {
                        _empCooldown = Mathf.Max(3.0f, 8.0f - 1.5f * (empStacks - 1));
                        EndlessEvents.RaiseStatusBanner("EMP STEP!");
                    }
                }
            }
        }

        public void ResetState()
        {
            _chainDepth = 0;
            _deflectCooldown = 0f;
            _shadowSurgeTimer = 0f;
            _empCooldown = 0f;
            _empCheckTimer = 0f;

            for (int i = 0; i < _smokePool.Length; i++)
            {
                if (_smokePool[i].Spot != null)
                {
                    _smokePool[i].Spot.ForceEvictOccupant();
                    _smokePool[i].Spot.gameObject.SetActive(false);
                }
                _smokePool[i].Remaining = 0f;
            }
        }

        private void PrewarmSmokeShrouds()
        {
            for (int i = 0; i < _smokePool.Length; i++)
            {
                GameObject obj = new GameObject($"SmokeShroud_{i}");
                obj.transform.SetParent(transform, false);
                obj.tag = GameTagsAndLayers.TagHidingSpot;

                SphereCollider col = obj.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 1.6f;

                HidingSpot spot = obj.AddComponent<HidingSpot>();
                obj.SetActive(false);
                _smokePool[i].Spot = spot;
            }
        }

        private void HandleGuardKilled(bool isBoss)
        {
            if (player == null)
            {
                return;
            }

            if (RunModifiers.Active.HealOnKill > 0) player.Heal(RunModifiers.Active.HealOnKill);

            int smokeStacks = RunModifiers.Active.GetEffectStacks(BuffEffectType.SmokeShroud);
            if (smokeStacks > 0)
            {
                SpawnSmokeShroud(player.transform.position, Mathf.Max(1.5f, RunModifiers.Active.GetEffectValue(BuffEffectType.SmokeShroud)));
            }

            int chainStacks = RunModifiers.Active.GetEffectStacks(BuffEffectType.ChainBlink);
            if (chainStacks > 0 && _chainDepth < chainStacks && streamer != null)
            {
                float range = 3.5f + 0.8f * (chainStacks - 1);
                GuardBase target = streamer.FindNearestAliveGuard(player.transform.position, range, excludeBoss: true);
                if (target != null && TryFindBlinkPosition(target, out Vector3 dest))
                {
                    _chainDepth++;
                    CharacterVfxHelper.SpawnSmokePuff(player.transform.position, new Color(0.22f, 0.70f, 0.67f, 1f), 6, 0.35f);
                    player.TeleportTo(dest);
                    CharacterVfxHelper.SpawnSmokePuff(dest, new Color(0.22f, 0.70f, 0.67f, 1f), 6, 0.35f);
                    target.ForceInstantBackstabKill(player);
                    _chainDepth--;
                }
            }
        }

        private bool TryFindBlinkPosition(GuardBase target, out Vector3 dest)
        {
            dest = Vector3.zero;
            Vector3 chest = Vector3.up * 1.1f;
            int walls = _obstacleMask | LayerMask.GetMask(GameTagsAndLayers.LayerGlass);
            if (Physics.Linecast(player.transform.position + chest, target.transform.position + chest, walls, QueryTriggerInteraction.Ignore))
            {
                return false; // never through a wall, a sealed gate or into the other side of a fork
            }

            Vector3 back = -target.transform.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.001f) back = Vector3.back;
            back.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, back).normalized;
            Vector3 basePos = target.transform.position + back * 0.9f;

            Vector3[] candidates =
            {
                basePos,
                basePos + right * 0.6f,
                basePos - right * 0.6f
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 p0 = candidates[i] + Vector3.up * 0.4f;
                Vector3 p1 = candidates[i] + Vector3.up * 1.4f;
                if (!Physics.CheckCapsule(p0, p1, 0.35f, _obstacleMask, QueryTriggerInteraction.Ignore))
                {
                    dest = candidates[i];
                    return true;
                }
            }

            return false;
        }

        private void SpawnSmokeShroud(Vector3 position, float duration)
        {
            ActiveSmoke slot = _smokePool[_smokeCursor];
            _smokeCursor = (_smokeCursor + 1) % _smokePool.Length;

            if (slot.Spot != null)
            {
                slot.Spot.ForceEvictOccupant();
                slot.Spot.transform.position = position;
                slot.Spot.gameObject.SetActive(true);
                slot.Spot.ResetState();
                _smokePool[(_smokeCursor + _smokePool.Length - 1) % _smokePool.Length].Remaining = duration;
                CharacterVfxHelper.SpawnSmokePuff(position, new Color(0.15f, 0.18f, 0.24f, 1f), 8, 0.55f);
            }
        }

        private bool HandleTryConsumeBladeDeflect(Vector3 projPos, Vector3 projDir)
        {
            int stacks = RunModifiers.Active.GetEffectStacks(BuffEffectType.BladeDeflect);
            if (stacks <= 0 || player == null || !player.IsMoving || _deflectCooldown > 0f)
            {
                return false;
            }

            _deflectCooldown = Mathf.Max(0.4f, 1.5f - 0.35f * (stacks - 1));
            EndlessEvents.RaiseStatusBanner("BLADE DEFLECT!");
            return true;
        }

        private void HandlePlayerHiddenChanged(bool isHidden)
        {
            if (isHidden || RunModifiers.Active.GetEffectStacks(BuffEffectType.ShadowSurge) <= 0)
            {
                return;
            }

            if (_shadowSurgeTimer <= 0f)
            {
                RunModifiers.Active.TempSpeedBonus += 0.35f;
            }
            _shadowSurgeTimer = Mathf.Max(1.5f, RunModifiers.Active.GetEffectValue(BuffEffectType.ShadowSurge));

            if (player != null && streamer != null)
            {
                streamer.ReduceNearbySentinelAwareness(player.transform.position, 10f, 0.5f);
                ShadowStrike.Guards.AlarmNet.Shorten(2f);
            }
            EndlessEvents.RaiseStatusBanner("SHADOW SURGE!");
        }

        // Every alarm costs ground: the storm surges forward.
        private void HandleAlarm()
        {
            if (storm != null && config != null)
            {
                storm.LurchForward(config.stormAlarmLurch);
            }
            EndlessEvents.RaiseStatusBanner("ALARM! STORM CLOSING IN");
        }
    }
}

