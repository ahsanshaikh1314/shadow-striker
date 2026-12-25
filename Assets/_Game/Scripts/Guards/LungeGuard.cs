using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// The Ninja: stalks the player into range, shows where it will go, and dashes, leading a moving
    /// target. It cannot be hurt mid-dash, and can be struck from any side while it recovers. Once it
    /// has seen the player it keeps track beyond its sight cone, then searches where it lost them.
    /// </summary>
    public class LungeGuard : GuardBase
    {
        private static readonly int AnimStrikeHash = Animator.StringToHash("Strike");

        private enum Phase { Watch, Stalk, WindUp, Dash, Recover }

        private const float LockTime = 0.2f; // the last part of the wind-up no longer tracks
        private const float LeadSeconds = 0.25f;
        private const float HitRadius = 0.9f;
        private const float MemorySeconds = 4f;
        private const float SenseRadius = 7f;
        private const float StalkSpeed = 3.4f;

        private Phase _phase;
        private float _timer;
        private float _remaining;
        private float _memory;
        private float _repathTimer;
        private Vector3 _direction;
        private Vector3 _lastSeen;
        private bool _hasHit;
        private AttackTelegraph _lane;
        private Rigidbody _playerBody;
        private int _chain; // further dashes still to come

        private int Chain => settings.extraDashes + RunModifiers.Active.ExtraLunges;

        public override bool IsShielded => _phase == Phase.Dash;
        protected override bool IsBusy => _phase != Phase.Watch;
        protected override bool HoldsPose => _phase == Phase.Dash;
        protected override bool IsOpenFromAnySide => _phase == Phase.Recover;

        // Its eyes first; once on the trail, anything close with a clear line.
        private bool Sees()
        {
            if (Player == null || Player.IsDead || Player.IsHidden) return false;
            if (Sensor.IsDetectingPlayer) return true;
            return _memory > 0f
                && (Player.transform.position - transform.position).sqrMagnitude <= SenseRadius * SenseRadius
                && Sensor.HasClearStrike(Player.transform.position);
        }

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            bool sees = Sees();
            if (sees)
            {
                _memory = MemorySeconds;
                _lastSeen = Quarry;
            }
            else
            {
                _memory = Mathf.Max(0f, _memory - deltaTime);
            }

            switch (_phase)
            {
                case Phase.Watch:
                    if (!sees)
                    {
                        CurrentState = GuardState.Patrol;
                        UpdatePatrol(deltaTime);
                        return;
                    }
                    NotifySpotted();
                    CurrentState = GuardState.Attack;
                    _phase = Phase.Stalk;
                    _repathTimer = 0f;
                    break;

                case Phase.Stalk:
                    if (!sees)
                    {
                        _phase = Phase.Watch;
                        SearchFor(_lastSeen);
                        return;
                    }
                    Vector3 offset = _lastSeen - transform.position;
                    offset.y = 0f;
                    if (offset.magnitude <= settings.dashDistance * 0.9f && Sensor.HasClearStrike(_lastSeen))
                    {
                        _phase = Phase.WindUp;
                        _timer = settings.dashWindUp;
                        _direction = Flat(offset);
                        _chain = Chain;
                        return;
                    }
                    _repathTimer -= deltaTime;
                    if (_repathTimer <= 0f)
                    {
                        _repathTimer = 0.3f;
                        PlanPathTo(_lastSeen);
                    }
                    FollowPath(StalkSpeed, true, deltaTime);
                    break;

                case Phase.WindUp:
                    _timer -= deltaTime;
                    if (_timer > LockTime && sees) _direction = Flat(Predicted() - transform.position);
                    RotateTowardPosition(transform.position + _direction, 540f, deltaTime);
                    ShowLane();
                    if (_timer <= 0f)
                    {
                        _phase = Phase.Dash;
                        _remaining = ClearDistance();
                        _hasHit = false;
                        if (CharacterAnimator != null) CharacterAnimator.SetTrigger(AnimStrikeHash);
                    }
                    break;

                case Phase.Dash:
                    float step = Mathf.Min(_remaining, settings.dashSpeed * deltaTime);
                    transform.position += _direction * step;
                    _remaining -= step;
                    if (!_hasHit && Player != null && Flat2(Player.transform.position - transform.position) <= HitRadius)
                    {
                        _hasHit = true;
                        using (DamageTag.As("NINJA")) Player.TakeDamage(settings.dashDamage);
                        CharacterVfxHelper.SpawnSlashArc(transform.position, transform.rotation, new Color(1f, 0.3f, 0.3f, 1f), 1.3f);
                    }
                    if (_remaining <= 0.01f)
                    {
                        if (_lane != null) _lane.Hide();
                        if (_chain > 0 && sees)
                        {
                            // Straight round for another, with a shorter warning.
                            _chain--;
                            _phase = Phase.WindUp;
                            _timer = Mathf.Max(LockTime + 0.12f, settings.dashWindUp * 0.55f);
                            _direction = Flat(Predicted() - transform.position);
                            break;
                        }
                        _phase = Phase.Recover;
                        _timer = settings.dashRecovery;
                    }
                    break;

                case Phase.Recover:
                    CurrentState = GuardState.Suspicious;
                    _timer -= deltaTime;
                    if (_timer > 0f) return;
                    if (sees)
                    {
                        CurrentState = GuardState.Attack;
                        _phase = Phase.Stalk;
                        _repathTimer = 0f;
                    }
                    else
                    {
                        _phase = Phase.Watch;
                        SearchFor(_lastSeen);
                    }
                    break;
            }
        }

        // The player, or whatever it has been fooled into taking for them.
        private Vector3 Quarry => Sensor.Decoy != null && Sensor.PlayerTransform != null ? Sensor.PlayerTransform.position : Player.transform.position;

        // Where the player will be shortly if they keep going.
        private Vector3 Predicted()
        {
            if (_playerBody == null) _playerBody = Player.GetComponent<Rigidbody>();
            Vector3 velocity = _playerBody != null ? _playerBody.linearVelocity : Vector3.zero;
            return Sensor.Decoy != null ? Quarry : Player.transform.position + velocity * LeadSeconds;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.normalized;
        }

        private static float Flat2(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        // The dash stops short of walls, windows and crates.
        private float ClearDistance()
        {
            int mask = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            return Physics.SphereCast(origin, 0.35f, _direction, out RaycastHit hit, settings.dashDistance, mask, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(0f, hit.distance - 0.1f)
                : settings.dashDistance;
        }

        private void ShowLane()
        {
            if (telegraphMaterial == null) return;
            if (_lane == null) _lane = AttackTelegraph.Create(name + "_DashLane", telegraphMaterial);
            _lane.Lane(transform.position, _direction, ClearDistance(), 0.9f);
        }

        private void Cancel()
        {
            _phase = Phase.Watch;
            _memory = 0f;
            if (_lane != null) _lane.Hide();
        }

        protected override bool CanBeAutoKilled() => _phase != Phase.Dash;
        protected override void OnStaggered() => Cancel();
        protected override void OnResetGuard() => Cancel();

        protected override void CompleteKill()
        {
            if (_lane != null) _lane.Hide();
            base.CompleteKill();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_lane != null) _lane.Hide();
        }
    }
}
