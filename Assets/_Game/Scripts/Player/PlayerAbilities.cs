using System.Collections;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// The two tap abilities: the chime (a thrown distraction with limited charges) and the super
    /// attack, charged by stealth kills and by striking a boss from behind.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAbilities : MonoBehaviour, IResettable
    {
        public const int StartingCharges = 2;
        public const int MaxCharges = 3;
        public const int MeterFull = 3;

        private const float MinThrow = 1.5f;
        private const float MaxThrow = 8f;
        private const float FlightSeconds = 0.6f;
        private const float HearingRadius = 5f;
        private const float InvestigateSeconds = 3f;
        private const float DashRange = 6f;
        private const float WhirlRange = 3.5f;
        private const float FlurryRange = 7f;
        private const int FlurryTargets = 4;
        private const float SpinSeconds = 0.9f;
        private const int SpinTurns = 5;
        private const float SpinTilt = 14f;

        [SerializeField] private Material chimeMaterial;

        private PlayerController _player;
        private ChimeAim _preview;
        private GameObject _stone;
        private bool _aiming;
        private bool _inFlight;
        private Vector2 _drag;
        private Vector3 _landing;
        private Vector3 _shift;
        private readonly List<GuardBase> _targets = new List<GuardBase>();
        private readonly List<GuardBase> _swept = new List<GuardBase>();

        /// <summary>When set, the super cast is this one whatever is equipped. For the tutorial.</summary>
        public SuperType? Lesson { get; set; }

        private SuperType Super => Lesson ?? RunModifiers.Active.Super;

        public int Charges { get; private set; } = StartingCharges;
        public int Meter { get; private set; }
        public bool Casting { get; private set; }

        private bool CanAct => GameManager.Instance != null && GameManager.Instance.IsInputActive && !_player.IsDead && !Casting;
        /// <summary>
        /// Stones only work on guards who have no idea you are there. In a boss fight one can always be thrown: it
        /// lures nobody, but what cards add to the chime still lands.
        /// </summary>
        public bool CanThrow => CanAct && Charges > 0 && !_inFlight
            && (GuardBase.BossFight || !GuardBase.AnyoneAware && !TurretHazard.AnyTracking);
        /// <summary>Full meter and something in reach, so a super is never wasted.</summary>
        public bool CanCast => CanAct && Meter >= MeterFull && FindTargets().Count > 0;

        private void Awake() => _player = GetComponent<PlayerController>();

        private void OnEnable()
        {
            GameEvents.OnStealthKill += HandleStealthKill;
            GameEvents.OnBossBackstab += HandleBossBackstab;
        }

        private void OnDisable()
        {
            GameEvents.OnStealthKill -= HandleStealthKill;
            GameEvents.OnBossBackstab -= HandleBossBackstab;
        }

        private void Start() => GameManager.Instance?.RegisterResettable(this);

        private void HandleStealthKill() => SetMeter(Meter + 1);

        // A boss always knows where you are, so getting round behind it is the ambush. The super's own blows do
        // not count, or it would half refill itself.
        private void HandleBossBackstab()
        {
            if (!Casting) SetMeter(Meter + 1);
        }

        private void SetMeter(int value)
        {
            Meter = Mathf.Clamp(value, 0, MeterFull);
            GameEvents.RaiseAbilitiesChanged();
        }

        public void AddCharge()
        {
            Charges = Mathf.Min(MaxCharges, Charges + 1);
            GameEvents.RaiseAbilitiesChanged();
        }

        /// <summary>Readies the super at once.</summary>
        public void FillMeter() => SetMeter(MeterFull);

        public void Restore(int charges, int meter)
        {
            Charges = Mathf.Clamp(charges, 0, MaxCharges);
            SetMeter(meter);
        }

        /// <summary>Shows where the stone would land. The drag gives the direction and how far.</summary>
        public void Aim(Vector2 drag)
        {
            _aiming = drag.sqrMagnitude > 0f && CanThrow;
            if (!_aiming)
            {
                _preview?.Hide();
                return;
            }
            _drag = drag;
            ShowPreview();
        }

        public void CancelAim()
        {
            _aiming = false;
            _preview?.Hide();
        }

        /// <summary>Throws the stone along the aim; guards within earshot of where it lands go to look.</summary>
        public void ThrowAimed()
        {
            if (!_aiming || !CanThrow)
            {
                CancelAim();
                return;
            }
            _aiming = false;
            _preview?.Hide();
            Charges--;
            GameEvents.RaiseAbilitiesChanged();
            StartCoroutine(Flight(LandingPoint(_drag)));
        }

        private void Update()
        {
            if (!_aiming) return;
            if (!CanThrow) CancelAim(); // spotted mid-aim
            else ShowPreview();
        }

        private void ShowPreview()
        {
            if (chimeMaterial == null) return;
            _preview ??= new ChimeAim(chimeMaterial);
            _preview.Show(transform.position + Vector3.up * 1.4f, LandingPoint(_drag), HearingRadius);
        }

        // The camera never turns, so up on the screen is north. The throw arcs over walls but must
        // come down on open floor.
        private Vector3 LandingPoint(Vector2 drag)
        {
            Vector3 direction = new Vector3(drag.x, 0f, drag.y).normalized;
            float distance = Mathf.Lerp(MinThrow, MaxThrow, drag.magnitude);
            int ground = ~LayerMask.GetMask(GameTagsAndLayers.LayerPlayer, GameTagsAndLayers.LayerGuard, GameTagsAndLayers.LayerProjectile);
            for (; distance > 0f; distance -= 0.25f)
            {
                Vector3 point = transform.position + direction * distance;
                if (Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 5f, ground, QueryTriggerInteraction.Ignore)
                    && hit.point.y < 0.3f)
                {
                    return new Vector3(point.x, 0.1f, point.z);
                }
            }
            return new Vector3(transform.position.x, 0.1f, transform.position.z);
        }

        private IEnumerator Flight(Vector3 target)
        {
            _inFlight = true;
            _landing = target;
            if (_stone == null) _stone = CreateStone();
            _stone.SetActive(true);

            Vector3 from = transform.position + Vector3.up * 1.4f;
            Vector3 shiftAtStart = _shift;
            for (float time = 0f; time < FlightSeconds; time += Time.deltaTime)
            {
                Vector3 shifted = _shift - shiftAtStart;
                _stone.transform.position = ChimeAim.Arc(from + shifted, _landing, time / FlightSeconds);
                yield return null;
            }

            _stone.SetActive(false);
            Noise(_landing);
            _inFlight = false;
        }

        private void Noise(Vector3 point)
        {
            foreach (GuardBase guard in GuardBase.All)
            {
                if ((guard.transform.position - point).sqrMagnitude <= HearingRadius * HearingRadius)
                {
                    guard.Distract(point, InvestigateSeconds);
                }
            }
            RunModifiers.Active.Blade?.Chimed(point, HearingRadius);
            CharacterVfxHelper.SpawnSmokePuff(point + Vector3.up * 0.3f, new Color(0.5f, 0.85f, 1f, 1f), 8, 0.8f);
            if (chimeMaterial != null)
            {
                _preview ??= new ChimeAim(chimeMaterial);
                _preview.ShowRing(point, HearingRadius);
                CancelInvoke(nameof(HideRing));
                Invoke(nameof(HideRing), 0.6f);
            }
        }

        private void HideRing()
        {
            if (!_aiming) _preview?.Hide();
        }

        private GameObject CreateStone()
        {
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stone.name = "ChimeStone";
            Destroy(stone.GetComponent<Collider>());
            stone.transform.localScale = Vector3.one * 0.3f;
            stone.GetComponent<MeshRenderer>().sharedMaterial = chimeMaterial;
            return stone;
        }

        /// <summary>Keeps a stone in flight on course when endless mode moves the world.</summary>
        public void ShiftOrigin(Vector3 delta)
        {
            _shift += delta;
            _landing += delta;
        }

        public void CastSuper()
        {
            if (!CanCast) return;
            SuperType type = Super;
            var targets = new List<GuardBase>(FindTargets());
            SetMeter(0);
            StartCoroutine(Strike(type, targets));
        }

        // Living guards the equipped super could hit now, nearest first.
        private List<GuardBase> FindTargets()
        {
            SuperType type = Super;
            float range = type == SuperType.Whirlwind ? WhirlRange : type == SuperType.ShadowFlurry ? FlurryRange : DashRange;
            Vector3 eye = Vector3.up * 1.2f;
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);

            _targets.Clear();
            foreach (GuardBase guard in GuardBase.All)
            {
                if (guard.CurrentState == GuardState.Dead || guard.IsKilledOrDying || guard.IsSuperProof) continue;
                if ((guard.transform.position - transform.position).sqrMagnitude > range * range) continue;
                if (Physics.Linecast(transform.position + eye, guard.transform.position + eye, walls, QueryTriggerInteraction.Ignore)) continue;
                _targets.Add(guard);
            }
            _targets.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude
                .CompareTo((b.transform.position - transform.position).sqrMagnitude));

            int limit = type == SuperType.ShadowDash ? 1 : type == SuperType.ShadowFlurry ? FlurryTargets : _targets.Count;
            if (_targets.Count > limit) _targets.RemoveRange(limit, _targets.Count - limit);
            return _targets;
        }

        private IEnumerator Strike(SuperType type, List<GuardBase> targets)
        {
            Casting = true;
            _player.GrantInvincibility(0.3f + 0.2f * targets.Count);
            Color flash = new Color(0.25f, 0.92f, 0.85f, 1f);

            if (type == SuperType.Whirlwind)
            {
                yield return Spin(flash);
            }
            else
            {
                foreach (GuardBase guard in targets)
                {
                    if (guard == null || guard.CurrentState == GuardState.Dead) continue;
                    CharacterVfxHelper.SpawnSmokePuff(transform.position, flash, 5, 0.3f);
                    _player.TeleportTo(BlinkSpot(guard.transform));
                    guard.DropGuard();
                    using (DamageTag.As("SUPER")) guard.ForceInstantBackstabKill(_player, SuperHits(type));
                    yield return new WaitForSeconds(0.2f);
                }
            }

            foreach (TurretHazard turret in FindObjectsByType<TurretHazard>())
            {
                if ((turret.transform.position - transform.position).sqrMagnitude <= DashRange * DashRange) turret.PowerDown(8f);
            }
            Casting = false;
        }

        // Strikes' worth of damage. A super takes three kills to charge, so it has to count in a run too.
        private static int SuperHits(SuperType type)
        {
            if (!RunModifiers.Active.IsEndlessMode) return 1; // the tutorial's guards fall to one
            return type == SuperType.ShadowDash ? 5 : type == SuperType.ShadowFlurry ? 5 : 3;
        }

        // A spinning top: the body whirls with a wobble, trailing blades, and hits each guard it
        // sweeps past once. The player can still steer.
        private IEnumerator Spin(Color flash)
        {
            _player.GrantInvincibility(SpinSeconds + 0.3f);
            _player.SetSpinning(true);
            Transform body = _player.Visual;
            var struck = new HashSet<GuardBase>();
            float nextArc = 0f;

            for (float time = 0f; time < SpinSeconds; time += Time.deltaTime)
            {
                float u = time / SpinSeconds;
                float angle = 360f * SpinTurns * Mathf.SmoothStep(0f, 1f, u);
                if (body != null)
                {
                    body.localRotation = Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.Euler(SpinTilt * Mathf.Sin(u * Mathf.PI), 0f, 0f);
                }
                if (time >= nextArc)
                {
                    nextArc += 0.07f;
                    CharacterVfxHelper.SpawnSlashArc(transform.position, Quaternion.Euler(0f, angle, 0f), flash, WhirlRange * 0.7f);
                }

                _swept.Clear();
                _swept.AddRange(FindTargets());
                foreach (GuardBase guard in _swept)
                {
                    if (!struck.Add(guard)) continue;
                    using var tag = DamageTag.As("SUPER");
                    guard.DropGuard();
                    guard.ForceInstantBackstabKill(null, SuperHits(SuperType.Whirlwind));
                }
                yield return null;
            }
            _player.SetSpinning(false);
        }

        // Beside the target on the side we came from, or behind it if that spot is blocked.
        private Vector3 BlinkSpot(Transform target)
        {
            Vector3 toward = transform.position - target.position;
            toward.y = 0f;
            Vector3 spot = target.position + toward.normalized * 0.9f;
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            if (Physics.CheckCapsule(spot + Vector3.up * 0.5f, spot + Vector3.up * 1.4f, 0.35f, walls, QueryTriggerInteraction.Ignore))
            {
                spot = target.position - target.forward * 0.9f;
            }
            spot.y = transform.position.y;
            return spot;
        }

        public void ResetState()
        {
            StopAllCoroutines();
            _player.SetSpinning(false);
            Casting = false;
            Charges = StartingCharges;
            Meter = 0;
            _inFlight = false;
            CancelAim();
            if (_stone != null) _stone.SetActive(false);
            GameEvents.RaiseAbilitiesChanged();
        }
    }
}
