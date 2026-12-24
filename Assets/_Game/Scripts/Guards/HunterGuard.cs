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

        private const float RepathInterval = 0.4f;

        [Header("Room (set by the level builder for bosses)")]
        [SerializeField] private bool confineToRoom;
        [SerializeField] private float roomMinX;
        [SerializeField] private float roomMaxX;
        [SerializeField] private float roomMinZ;
        [SerializeField] private float roomMaxZ;

        private readonly List<Vector3> _path = new List<Vector3>();
        private Mode _mode = Mode.Posted;
        private Vector3 _lastSeenPosition;
        private int _pathIndex;
        private float _repathTimer;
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
                if (!FollowPath(RoamSpeed, faceMovement: true, deltaTime))
                {
                    _mode = Mode.Roaming;
                    _roamPauseTimer = WaypointPauseDuration;
                }
                return;
            }

            Roam(deltaTime);
        }

        protected override void OnResetGuard()
        {
            base.OnResetGuard();
            _mode = Mode.Posted;
            _path.Clear();
            _pathIndex = 0;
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
                _repathTimer = RepathInterval;
                PlanPathTo(_lastSeenPosition);
            }
            FollowPath(ChaseSpeed, faceMovement: false, deltaTime);
        }

        private void Roam(float deltaTime)
        {
            if (FollowPath(RoamSpeed, faceMovement: true, deltaTime))
            {
                return;
            }

            _roamPauseTimer -= deltaTime;
            if (_roamPauseTimer > 0f)
            {
                return;
            }

            _roamPauseTimer = WaypointPauseDuration;
            if (NavGrid.Instance != null && NavGrid.Instance.TryGetRandomPath(transform.position, RoamRadius, _path))
            {
                _pathIndex = 0;
                if (!IsInRoom(_path[_path.Count - 1]))
                {
                    _path.Clear(); // try another spot after the next pause
                }
            }
        }

        private bool IsInRoom(Vector3 position) => !confineToRoom
            || (position.x >= roomMinX && position.x <= roomMaxX && position.z >= roomMinZ && position.z <= roomMaxZ);

        private Vector3 ClampToRoom(Vector3 position)
        {
            if (confineToRoom)
            {
                position.x = Mathf.Clamp(position.x, roomMinX, roomMaxX);
                position.z = Mathf.Clamp(position.z, roomMinZ, roomMaxZ);
            }
            return position;
        }

        private void PlanPathTo(Vector3 destination)
        {
            _pathIndex = 0;
            if (NavGrid.Instance == null || !NavGrid.Instance.TryFindPath(transform.position, ClampToRoom(destination), _path))
            {
                _path.Clear();
            }
        }

        /// <summary>Moves along the current path. Returns false once there is nowhere left to go.</summary>
        private bool FollowPath(float speed, bool faceMovement, float deltaTime)
        {
            while (_pathIndex < _path.Count)
            {
                Vector3 target = new Vector3(_path[_pathIndex].x, transform.position.y, _path[_pathIndex].z);
                if ((target - transform.position).sqrMagnitude <= 0.01f)
                {
                    _pathIndex++;
                    continue;
                }

                if (faceMovement)
                {
                    RotateTowardPosition(target, deltaTime);
                }
                transform.position = Vector3.MoveTowards(transform.position, target, speed * deltaTime);
                _isMoving = true;
                UpdateAnimatorSpeed(1f);
                return true;
            }

            UpdateAnimatorSpeed(0f);
            return false;
        }
    }
}
