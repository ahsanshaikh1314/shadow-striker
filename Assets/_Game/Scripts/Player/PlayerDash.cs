using System;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Guards;
using ShadowStrike.Level;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Endless mode's dash: a burst the way the stick points, untouchable, through guards but not walls.
    /// With a guard in the way it ends just behind it, where the automatic strike can reach its back.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Rigidbody))]
    public class PlayerDash : MonoBehaviour, IResettable
    {
        private const float Distance = 4.5f;
        private const float Seconds = 0.18f;
        private const float UntouchableSeconds = 0.3f;
        private const float Cooldown = 4f;
        private const float EarlyPress = 0.25f; // a press this long before it is ready still counts
        private const float Shoulder = 0.34f;   // a little slimmer than the body, so brushing a wall does not stop it
        private const float PassWidth = 0.75f;  // nearer to the line than this, a guard is in the way
        private const float StopBehind = 0.95f;
        private const float ShortDash = 1.2f;   // with less room than this, it slides along the wall instead
        private const float Lean = 24f;

        [SerializeField] private Material trailMaterial;
        [SerializeField] private AudioClip clip;

        private PlayerController _player;
        private PlayerAbilities _abilities;
        private GhostLook _ghost;
        private Rigidbody _rb;
        private TrailRenderer _trail;
        private AudioSource _audio;
        private int _playerLayer;
        private int _guardLayer;
        private int _walls;

        private readonly List<GuardBase> _passed = new List<GuardBase>();
        private readonly List<(float along, GuardBase guard)> _inTheWay = new List<(float, GuardBase)>();
        private Vector3 _from;
        private Vector3 _to;
        private float _left;
        private float _wait;          // until the next spent dash is back
        private int _spent;
        private float _fullWait = 1f;
        private float _pressed;
        private bool _phasing;
        private int _wallLayer;
        private int _glassLayer;
        private readonly List<Vector3> _path = new List<Vector3>();

        /// <summary>Raised as the dash ends: where it began, where it ended and the guards it went through.</summary>
        public event Action<Vector3, Vector3, IReadOnlyList<GuardBase>> Ended;

        public bool IsDashing { get; private set; }
        /// <summary>1 just after a dash, 0 once one is ready again.</summary>
        public float Wait01 => Charges > 0 ? 0f : Mathf.Clamp01(_wait / _fullWait);
        /// <summary>Dashes ready to use.</summary>
        public int Charges => MostCharges - _spent;
        private static int MostCharges => 1 + RunModifiers.Active.ExtraDashes;
        private bool CanDash => !IsDashing && Charges > 0 && !_player.IsDead && (_abilities == null || !_abilities.Casting);

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _abilities = GetComponent<PlayerAbilities>();
            _ghost = GetComponent<GhostLook>();
            _rb = GetComponent<Rigidbody>();
            _playerLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerPlayer);
            _guardLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGuard);
            _walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            _wallLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            _glassLayer = LayerMask.NameToLayer(GameTagsAndLayers.LayerGlass);
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            CreateTrail();
        }

        private void Start() => GameManager.Instance?.RegisterResettable(this);

        private void OnDisable() => Stop();

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;
            if (_spent > 0)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f) Recover();
            }
            _pressed -= Time.deltaTime;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Press();
            if (_pressed > 0f && CanDash) Begin();
        }

        public void Press() => _pressed = EarlyPress;

        /// <summary>Ready again at once.</summary>
        public void Refresh()
        {
            _spent = 0;
            _wait = 0f;
        }

        private void Recover()
        {
            _spent = Mathf.Max(0, _spent - 1);
            _wait = _spent > 0 ? _fullWait : 0f;
        }

        /// <summary>Leaves only this share of the wait.</summary>
        public void Shorten(float share) => _wait *= share;

        private void Begin()
        {
            _pressed = 0f;
            Vector3 heading = _player.MoveDirection;
            if (heading.sqrMagnitude < 0.01f) heading = transform.forward;
            heading.y = 0f;
            heading.Normalize();

            _from = transform.position;
            _to = Landing(_from, heading);
            _phasing = RunModifiers.Active.PhaseDash && CanPhase(_from, heading);
            if (_phasing) _to = _from + heading * Distance;
            Vector3 way = _to - _from;
            if (way.sqrMagnitude < 0.04f) return; // boxed in: not worth spending it

            _fullWait = Cooldown * RunModifiers.Active.DashCooldown;
            if (_spent++ == 0) _wait = _fullWait;
            _left = Seconds;
            IsDashing = true;
            _player.IsCarried = true;
            _player.Dodge(UntouchableSeconds);
            Physics.IgnoreLayerCollision(_playerLayer, _guardLayer, true);
            if (_phasing) PassWalls(true);

            Quaternion facing = Quaternion.LookRotation(way);
            transform.rotation = facing;
            _rb.rotation = facing;
            if (_player.Visual != null) _player.Visual.localRotation = Quaternion.Euler(Lean, 0f, 0f);
            if (_ghost != null) _ghost.Show(UntouchableSeconds);
            _trail.Clear();
            _trail.emitting = true;
            if (clip != null) _audio.PlayOneShot(clip, 0.7f);
            CharacterVfxHelper.SpawnSmokePuff(_from, new Color(0.22f, 0.70f, 0.67f, 1f), 6, 0.35f);
        }

        // Aims at the landing point every step, so it arrives exactly there whatever the frame rate.
        private void FixedUpdate()
        {
            if (!IsDashing) return;
            if (_player.IsDead)
            {
                Stop();
                return;
            }
            if (_left <= 0f)
            {
                _player.TeleportTo(_to);
                Vector3 from = _from, to = _to;
                Stop();
                Ended?.Invoke(from, to, _passed);
                return;
            }
            _rb.linearVelocity = (_to - _rb.position) / Mathf.Max(_left, Time.fixedDeltaTime);
            _left -= Time.fixedDeltaTime;
        }

        private void Stop()
        {
            if (!IsDashing) return;
            IsDashing = false;
            _player.IsCarried = false;
            _rb.linearVelocity = Vector3.zero;
            Physics.IgnoreLayerCollision(_playerLayer, _guardLayer, false);
            PassWalls(false);
            if (_player.Visual != null) _player.Visual.localRotation = Quaternion.identity;
            _trail.emitting = false;
        }

        private void PassWalls(bool pass)
        {
            Physics.IgnoreLayerCollision(_playerLayer, _wallLayer, pass);
            Physics.IgnoreLayerCollision(_playerLayer, _glassLayer, pass);
        }

        // The full length, if it ends on open floor that could be walked to from here: an inner wall or a window,
        // then, and never the outside wall or a sealed gate.
        private bool CanPhase(Vector3 from, Vector3 heading)
        {
            Vector3 end = from + heading * Distance;
            if (Physics.CheckCapsule(end + Vector3.up * 0.45f, end + Vector3.up * 1.4f, Shoulder, _walls, QueryTriggerInteraction.Ignore)) return false;
            foreach (RaycastHit hit in Physics.RaycastAll(from + Vector3.up * 0.9f, heading, Distance, _walls, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<EndlessGate>() != null) return false;
            }
            NavGrid grid = NavGrid.At(from);
            return grid != null && grid.TryFindPath(from, end, _path);
        }

        // Where a dash that way comes down.
        private Vector3 Landing(Vector3 from, Vector3 heading)
        {
            _passed.Clear();
            float reach = Clear(from, heading, Distance, out Vector3 wall);
            if (reach < ShortDash)
            {
                Vector3 along = Vector3.ProjectOnPlane(heading, wall);
                along.y = 0f;
                if (along.sqrMagnitude > 0.05f)
                {
                    along.Normalize();
                    float slide = Clear(from, along, Distance, out _);
                    if (slide > reach)
                    {
                        heading = along;
                        reach = slide;
                    }
                }
            }

            _inTheWay.Clear();
            foreach (GuardBase guard in GuardBase.All)
            {
                if (guard.CurrentState == GuardState.Dead) continue;
                Vector3 offset = guard.transform.position - from;
                offset.y = 0f;
                float along = Vector3.Dot(offset, heading);
                if (along > 0.1f && (offset - heading * along).sqrMagnitude <= PassWidth * PassWidth) _inTheWay.Add((along, guard));
            }
            _inTheWay.Sort((a, b) => a.along.CompareTo(b.along));
            if (_inTheWay.Count == 0 || _inTheWay[0].along > reach + StopBehind) return from + heading * reach;

            // Past the first guard, and past any standing too close behind it to fit between, if there is room.
            // Otherwise up to the first, but never inside one.
            float nearest = _inTheWay[0].along;
            float past = nearest;
            foreach ((float along, GuardBase guard) in _inTheWay)
            {
                if (_passed.Count > 0 && along > past + StopBehind) break;
                past = along + StopBehind;
                _passed.Add(guard);
            }
            if (nearest <= Distance && Clear(from, heading, past, out _) >= past - 0.01f) return from + heading * past;
            _passed.Clear();
            return from + heading * Mathf.Clamp(nearest - StopBehind, 0f, reach);
        }

        private float Clear(Vector3 from, Vector3 heading, float distance, out Vector3 wall)
        {
            wall = -heading;
            // The sweep below cannot see a wall it is already touching, so a ray from the middle looks first.
            if (Physics.Raycast(from + Vector3.up * 0.9f, heading, out RaycastHit ahead, distance + Shoulder, _walls, QueryTriggerInteraction.Ignore))
            {
                wall = ahead.normal;
                distance = Mathf.Max(0f, ahead.distance - Shoulder);
            }
            if (!Physics.CapsuleCast(from + Vector3.up * 0.45f, from + Vector3.up * 1.4f, Shoulder, heading, out RaycastHit hit,
                    distance + 0.08f, _walls, QueryTriggerInteraction.Ignore)) return distance;
            wall = hit.normal;
            return Mathf.Clamp(hit.distance - 0.08f, 0f, distance);
        }

        private void CreateTrail()
        {
            var obj = new GameObject("DashTrail");
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            _trail = obj.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = trailMaterial;
            _trail.time = 0.2f;
            _trail.minVertexDistance = 0.2f;
            _trail.widthCurve = AnimationCurve.Linear(0f, 0.95f, 1f, 0.1f);
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.emitting = false;
        }

        /// <summary>Keeps a dash on course when endless mode moves the world.</summary>
        public void ShiftOrigin(Vector3 delta)
        {
            _from += delta;
            _to += delta;
            _trail.Clear();
        }

        public void ResetState()
        {
            Stop();
            Refresh();
            _pressed = 0f;
            _trail.Clear();
        }
    }
}
