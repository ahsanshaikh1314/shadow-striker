using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    // Getting about: patrols and looking round, paths, turning, and making room for one another.
    public abstract partial class GuardBase
    {
        private const float NudgeReach = 0.95f;    // touching
        private const float NudgeSpeed = 1.6f;
        private const float NudgeLeash = 1.5f;     // how far a standing guard can be shoved from its post
        private const float CrowdRadius = 2.5f;    // this near the spot, a guard may settle for standing by
        private const float CrowdGap = 1.3f;       // arm's length from the one in front

        protected float PatrolMoveSpeed => (settings != null ? settings.patrolMoveSpeed : 2.5f) * RunModifiers.Active.GuardPatrolSpeedMultiplier;
        protected float TurnSpeedDegPerSec => settings != null ? settings.turnSpeedDegPerSec : 360f;
        protected float WaypointPauseDuration => settings != null ? settings.waypointPauseDuration : 1.0f;
        protected float WaypointReachThreshold => settings != null ? settings.waypointReachThreshold : 0.15f;
        protected float LookTurnSpeed => settings != null ? settings.lookTurnSpeedDegPerSec : 90f;
        protected float LookPauseDuration => settings != null ? settings.lookPauseDuration : 1.6f;

        // Leaning into a guard shifts it a little, so a doorway is never sealed by someone immovable.
        private void YieldToPlayer(float deltaTime)
        {
            if (Player == null || Player.IsDead) return;
            Vector3 away = transform.position - Player.transform.position;
            away.y = 0f;
            float distance = away.magnitude;
            Vector3 heading = Player.MoveDirection;
            if (distance > NudgeReach || distance < 0.01f || heading.sqrMagnitude < 0.04f) return;
            away /= distance;
            if (Vector3.Dot(heading.normalized, away) < 0.2f) return; // not pushing into it

            // Mostly aside, opposite to where the player is heading, to open a way past.
            Vector3 side = Vector3.Cross(Vector3.up, away);
            if (Vector3.Dot(side, heading) > 0f) side = -side;
            float step = NudgeSpeed * deltaTime;
            if (!TryShove((away * 0.5f + side).normalized * step) && !TryShove((away * 0.5f - side).normalized * step))
            {
                TryShove(away * step);
            }
        }

        private bool TryShove(Vector3 step)
        {
            Vector3 next = transform.position + step;
            bool standing = (waypoints == null || waypoints.Count == 0) && _errand == Errand.None;
            if (standing)
            {
                Vector3 fromPost = next - _spawnPosition;
                fromPost.y = 0f;
                if (fromPost.magnitude > NudgeLeash) return false;
            }
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            if ((next - transform.position).sqrMagnitude < 0.000001f
                || Physics.CheckCapsule(next + Vector3.up * 0.5f, next + Vector3.up * 1.4f, 0.38f, walls, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            transform.position = next;
            return true;
        }

        // Hunting guards spread out instead of walking into one another.
        private void KeepApart(float deltaTime)
        {
            const float Space = 1.1f;
            Vector3 push = Vector3.zero;
            foreach (GuardBase other in All)
            {
                if (other == this || other.CurrentState == GuardState.Dead) continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                if (distance > 0.01f && distance < Space) push += away / distance * (Space - distance);
            }
            if (push.sqrMagnitude < 0.0001f) return;

            // Gentler the smaller the overlap, so a guard squeezed between two others settles instead of shaking.
            Vector3 step = Vector3.ClampMagnitude(push * 8f, 1.5f) * deltaTime;
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);
            Vector3 next = transform.position + step;
            if (!Physics.CheckCapsule(next + Vector3.up * 0.5f, next + Vector3.up * 1.4f, 0.35f, walls, QueryTriggerInteraction.Ignore))
            {
                transform.position = next;
            }
        }

        protected void PlanPathTo(Vector3 destination)
        {
            _pathIndex = 0;
            NavGrid grid = NavGrid.At(transform.position);
            if (grid == null || !grid.TryFindPath(transform.position, destination, _path))
            {
                _path.Clear();
            }
        }

        /// <summary>Picks a random reachable spot to wander to.</summary>
        protected void PlanRandomPath(float radius)
        {
            _pathIndex = 0;
            NavGrid grid = NavGrid.At(transform.position);
            if (grid == null || !grid.TryGetRandomPath(transform.position, radius, _path))
            {
                _path.Clear();
            }
        }

        /// <summary>Moves along the current path. Returns false once there is nowhere left to go.</summary>
        protected bool FollowPath(float speed, bool faceMovement, float deltaTime)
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
                    speed *= Facing(target);
                }
                transform.position = Vector3.MoveTowards(transform.position, target, speed * deltaTime);
                return true;
            }

            return false;
        }

        // When several guards make for one spot, the first takes it and the rest stop round it,
        // rather than shoving one another for it with their legs going every way. Once it has stopped, a
        // guard needs clearly more room to set off again, or it would tremble on the edge of the crowd.
        private bool SpotTaken() => _crowded = InCrowd(_crowded ? 1.35f : 1f);

        private bool InCrowd(float reach)
        {
            if (_pathIndex >= _path.Count) return false;
            Vector3 spot = _path[_path.Count - 1];
            float mine = FlatDistance(transform.position, spot);
            if (mine > CrowdRadius * reach) return false;
            foreach (GuardBase other in All)
            {
                if (other == this || other.CurrentState == GuardState.Dead) continue;
                Vector3 there = other.transform.position;
                if (FlatDistance(there, transform.position) < CrowdGap * reach && FlatDistance(there, spot) < mine) return true;
            }
            return false;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        // A guard comes round before it sets off, instead of gliding backwards: 0 facing away, 1 facing it.
        private float Facing(Vector3 target)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            return Mathf.InverseLerp(100f, 40f, Vector3.Angle(transform.forward, direction));
        }

        protected void UpdatePatrol(float deltaTime)
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                UpdateLookAround(deltaTime);
                return;
            }

            if (waypoints.Count == 1)
            {
                MoveTowardPoint(waypoints[0].position, deltaTime, out bool arrived);
                if (arrived)
                {
                    UpdateLookAround(deltaTime);
                }
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= deltaTime;
                return;
            }

            Transform targetWp = waypoints[_currentWaypointIndex];
            if (targetWp == null)
            {
                AdvanceWaypoint();
                return;
            }

            MoveTowardPoint(targetWp.position, deltaTime, out bool reached);
            if (reached)
            {
                _pauseTimer = WaypointPauseDuration;
                AdvanceWaypoint();
            }
        }

        private void UpdateLookAround(float deltaTime)
        {
            if (lookHeadings == null || lookHeadings.Length == 0)
            {
                RotateToward(_spawnRotation, LookTurnSpeed, deltaTime);
                return;
            }

            Quaternion target = _spawnRotation * Quaternion.Euler(0f, lookHeadings[_lookIndex], 0f);
            if (Quaternion.Angle(transform.rotation, target) > 0.5f)
            {
                RotateToward(target, LookTurnSpeed, deltaTime);
                return;
            }

            _lookPauseTimer -= deltaTime;
            if (_lookPauseTimer <= 0f)
            {
                _lookIndex = (_lookIndex + 1) % lookHeadings.Length;
                _lookPauseTimer = LookPauseDuration;
            }
        }

        protected void RotateTowardPosition(Vector3 worldPosition, float deltaTime)
        {
            RotateTowardPosition(worldPosition, TurnSpeedDegPerSec, deltaTime);
        }

        protected void RotateTowardPosition(Vector3 worldPosition, float degreesPerSecond, float deltaTime)
        {
            Vector3 dir = worldPosition - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                RotateToward(targetRot, degreesPerSecond, deltaTime);
            }
        }

        private void MoveTowardPoint(Vector3 destination, float deltaTime, out bool reached)
        {
            Vector3 targetPos = new Vector3(destination.x, transform.position.y, destination.z);
            Vector3 toTarget = targetPos - transform.position;
            float threshold = WaypointReachThreshold;

            if (toTarget.sqrMagnitude <= threshold * threshold)
            {
                reached = true;
                return;
            }

            reached = false;
            Vector3 dir = toTarget.normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            if (_aboutFace != 0f && Quaternion.Angle(transform.rotation, targetRot) > 178f)
            {
                targetRot *= Quaternion.Euler(0f, _aboutFace, 0f);
            }
            RotateToward(targetRot, TurnSpeedDegPerSec, deltaTime);

            transform.position = Vector3.MoveTowards(transform.position, targetPos, PatrolMoveSpeed * Facing(targetPos) * deltaTime);
        }

        private const float EasedTurn = 80f;
        private float _easedSpeed;
        private float _easedAt = -1f;

        private void RotateToward(Quaternion targetRotation, float degreesPerSecond, float deltaTime)
        {
            // A look round eases in and out; anything quicker is a fight, where a turn must keep its full speed.
            if (degreesPerSecond <= EasedTurn)
            {
                float left = Quaternion.Angle(transform.rotation, targetRotation);
                degreesPerSecond = Mathf.Min(degreesPerSecond, 14f + left * 4.5f);
                _easedSpeed = Time.time - _easedAt > 0.1f ? 0f : _easedSpeed; // a new turn starts from rest
                _easedAt = Time.time;
                _easedSpeed = degreesPerSecond = Mathf.Min(degreesPerSecond, _easedSpeed + degreesPerSecond * 5f * deltaTime + 2f);
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, degreesPerSecond * deltaTime);
        }

        private void AdvanceWaypoint()
        {
            if (waypoints.Count > 0)
            {
                _currentWaypointIndex = (_currentWaypointIndex + 1) % waypoints.Count;
            }
        }
    }
}
