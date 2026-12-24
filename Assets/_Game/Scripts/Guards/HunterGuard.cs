using System.Collections.Generic;
using ShadowStrike.Level;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// A Gunner that gives chase (also used by gunner bosses, which stay in their own room). While it sees the player it closes in (slower than the player) and fires.
    /// Once it loses track it checks the last seen spot, then roams at random until restart.
    /// Its vision range never changes, so running far enough always shakes it.
    /// </summary>
    public class HunterGuard : GunnerGuard
    {
        private enum Mode
        {
            Posted,
            Chasing,
            Searching,
            Roaming
        }

        private const float HuntRepath = 0.4f;
        private const float RoamSecondsBeforeHome = 8f;

        private Mode _mode = Mode.Posted;
        private Vector3 _lastSeenPosition;
        private float _repathTimer;
        private float _roamTimer;
        private float _roamPauseTimer;
        private bool _isMoving;

        private float ChaseSpeed => settings != null ? settings.chaseMoveSpeed : 2.2f;
        private float RoamSpeed => settings != null ? settings.roamMoveSpeed : 1.4f;
        private float StopDistance => settings != null ? settings.chaseStopDistance : 2.5f;
        private float RoamRadius => settings != null ? settings.roamRadius : 5f;

        public bool IsRoaming => _mode == Mode.Roaming;

        // The aim and shot poses are standing animations, so keep the walk cycle while moving.
        protected override bool ShowAttackPose => !_isMoving;

        protected override void UpdateGuardBehavior(float deltaTime)
        {
            _isMoving = false;

            if (Sensor.IsDetectingPlayer && Sensor.PlayerTransform != null)
            {
                Chase(deltaTime);
                return;
            }

            // An alarm can move a Hunter that never saw anyone itself.
            if (_mode == Mode.Posted)
            {
                base.UpdateGuardBehavior(deltaTime);
                return;
            }

            StandDown();

            if (_mode == Mode.Chasing)
            {
                _mode = Mode.Searching;
                PlanPathTo(_lastSeenPosition);
            }

            if (_mode == Mode.Searching)
            {
                _isMoving = true;
                if (!FollowPath(RoamSpeed, true, deltaTime))
                {
                    _mode = Mode.Roaming;
                    _roamPauseTimer = WaypointPauseDuration;
                    _roamTimer = RoamSecondsBeforeHome;
                }
                return;
            }

            Roam(deltaTime);
        }

        protected override void OnResetGuard()
        {
            base.OnResetGuard();
            _mode = Mode.Posted;
            _repathTimer = 0f;
            _isMoving = false;
        }

        private void Chase(float deltaTime)
        {
            _lastSeenPosition = Sensor.PlayerTransform.position;
            if (_mode != Mode.Chasing)
            {
                _mode = Mode.Chasing;
                _repathTimer = 0f;
            }

            Vector3 toPlayer = _lastSeenPosition - transform.position;
            toPlayer.y = 0f;
            // A room-bound guard stands its ground at the edge when the player is beyond it.
            Vector3 toGoal = ClampToRoom(_lastSeenPosition) - transform.position;
            toGoal.y = 0f;
            _isMoving = toPlayer.sqrMagnitude > StopDistance * StopDistance && toGoal.sqrMagnitude > 0.09f;

            // Aim, turn and fire exactly like a Gunner, then close the gap without changing facing.
            base.UpdateGuardBehavior(deltaTime);

            if (!_isMoving)
            {
                return;
            }

            _repathTimer -= deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = HuntRepath;
                PlanPathTo(_lastSeenPosition);
            }
            FollowPath(ChaseSpeed, false, deltaTime);
        }

        private void Roam(float deltaTime)
        {
            _roamTimer -= deltaTime;
            if (_roamTimer <= 0f)
            {
                _mode = Mode.Posted;
                ReturnToPost();
                return;
            }

            if (FollowPath(RoamSpeed, true, deltaTime))
            {
                return;
            }

            _roamPauseTimer -= deltaTime;
            if (_roamPauseTimer > 0f)
            {
                return;
            }

            _roamPauseTimer = WaypointPauseDuration;
            PlanRandomPath(RoamRadius);
        }
    }
}
