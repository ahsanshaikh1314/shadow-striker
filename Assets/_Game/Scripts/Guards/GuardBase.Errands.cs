using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    // What takes a guard off its round: the alarm, a noise, a body, a search, and the way home.
    public abstract partial class GuardBase
    {
        private const float BodyCheckInterval = 0.2f;
        // A body is easier to notice than a person who is trying not to be.
        private const float BodySenseRadius = 3f;  // all round
        private const float BodyExtraRange = 2f;   // beyond the vision cone
        private const float BodyExtraAngle = 40f;  // either side of the vision cone
        private const float SearchTurnSpeed = 220f;
        private const float SearchMoveSpeed = 2.6f;
        private const float LookSeconds = 0.8f;
        private static readonly float[] LookAngles = { 0f, 110f, -110f, 180f };
        private const float RepathInterval = 0.4f;
        private const float SearchSeconds = 3f;

        private enum Errand { None, Alerted, Investigate, Search, Returning }
        private float _errandTimer;
        private float _repathTimer;
        private float _lookYaw;
        /// <summary>True while this guard has no idea anyone is there.</summary>
        public bool IsUnaware => CurrentState == GuardState.Patrol && !IsAlerted && !IsSearching
            && (Sensor == null || !Sensor.IsDetectingPlayer);
        public bool IsAlerted => _errand == Errand.Alerted;
        /// <summary>Hunting whoever struck it.</summary>
        public bool IsSearching => _errand == Errand.Search;
        /// <summary>Gone to see what made a noise.</summary>
        public bool IsInvestigating => _errand == Errand.Investigate;
        /// <summary>Back to its own post or round, with nothing on its mind.</summary>
        public bool IsIdle => _errand == Errand.None;
        /// <summary>Stays at what it went to look at for at least this long. For the tutorial, which allows time.</summary>
        public void KeepLooking(float seconds)
        {
            if (_errand == Errand.Investigate) _errandTimer = Mathf.Max(_errandTimer, seconds);
        }
        /// <summary>Runs in place of the normal behaviour while the guard is off searching or hunting.</summary>
        protected virtual void OnErrand() { }

        /// <summary>True for a guard that turns toward a noise but never leaves its post.</summary>
        protected virtual bool HoldsPosition => IsBoss;

        /// <summary>Joins the hunt. False for guards that never leave their post.</summary>
        public bool Alert()
        {
            if (CurrentState == GuardState.Dead || HoldsPosition || !isActiveAndEnabled)
            {
                return false;
            }
            if (_errand != Errand.Alerted)
            {
                _errand = Errand.Alerted;
                _errandTimer = SearchSeconds;
                _repathTimer = 0f;
                if (alertMark != null) alertMark.Show();
            }
            return true;
        }

        /// <summary>Sends an unsuspecting guard to look at a noise. A boss is never drawn by one.</summary>
        public void Distract(Vector3 point, float seconds)
        {
            if (IsBoss || CurrentState != GuardState.Patrol || _errand == Errand.Alerted || Sensor.IsDetectingPlayer)
            {
                return;
            }
            _errand = Errand.Investigate;
            _errandPoint = point;
            _errandTimer = seconds;
            if (alertMark != null) alertMark.Show();
            PlanPathTo(HoldsPosition ? transform.position : point);
        }

        /// <summary>Walks back to the post along the floor plan, never through walls.</summary>
        protected void ReturnToPost()
        {
            _errand = Errand.Returning;
            PlanPathTo(_spawnPosition);
            if (_path.Count > 0 || !RunModifiers.Active.IsEndlessMode || FlatDistance(transform.position, _spawnPosition) < 1.5f) return;

            // Carried into another room, by a dash say, with no way back: this is its post now.
            _spawnPosition = transform.position;
            waypoints.Clear();
        }

        /// <summary>Goes to where someone was, looks all round, then walks home.</summary>
        protected void SearchFor(Vector3 point)
        {
            if (CurrentState == GuardState.Dead || _errand == Errand.Alerted)
            {
                return;
            }
            _errand = Errand.Search;
            _errandPoint = point;
            _replanSearch = true;
            _lookTime = 0f;
            CurrentState = GuardState.Suspicious;
            if (alertMark != null) alertMark.Show();
        }

        private void Search(float deltaTime)
        {
            CurrentState = GuardState.Suspicious;
            if (_replanSearch)
            {
                _replanSearch = false;
                PlanPathTo(HoldsPosition ? transform.position : _errandPoint);
            }

            if (_lookTime <= 0f)
            {
                if (_pathIndex < _path.Count && !SpotTaken())
                {
                    Vector3 next = _path[_pathIndex];
                    RotateTowardPosition(next, SearchTurnSpeed, deltaTime);
                    if (FollowPath(SearchMoveSpeed * Facing(next), false, deltaTime)) return;
                }
                Vector3 toward = _errandPoint - transform.position;
                toward.y = 0f;
                _lookYaw = HoldsPosition && toward.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(toward).eulerAngles.y
                    : transform.eulerAngles.y;
            }

            _lookTime += deltaTime;
            int look = (int)(_lookTime / LookSeconds);
            if (look >= LookAngles.Length)
            {
                ReturnToPost();
                return;
            }
            RotateToward(Quaternion.Euler(0f, _lookYaw + LookAngles[look], 0f), SearchTurnSpeed, deltaTime);
        }

        // Chasing, investigating and going home. False leaves the guard to its normal behaviour,
        // which is also how it attacks a player it can see while on an errand.
        private bool RunErrand(float deltaTime)
        {
            if (_errand == Errand.None)
            {
                return false;
            }
            if (Sensor.IsDetectingPlayer)
            {
                if (_errand == Errand.Investigate) _errand = Errand.Returning;
                if (_errand == Errand.Search && Sensor.PlayerTransform != null)
                {
                    // Found them: should they slip away, look there next.
                    _errandPoint = Sensor.PlayerTransform.position;
                    _replanSearch = true;
                    _lookTime = 0f;
                }
                _repathTimer = 0f; // plan afresh the moment sight is lost
                return false;
            }

            switch (_errand)
            {
                case Errand.Alerted:
                    CurrentState = GuardState.Suspicious;
                    if (AlarmNet.Active)
                    {
                        _errandTimer = SearchSeconds;
                        _repathTimer -= deltaTime;
                        if (_repathTimer <= 0f)
                        {
                            _repathTimer = RepathInterval;
                            PlanPathTo(AlarmNet.LastSeen);
                        }
                    }
                    else
                    {
                        _errandTimer -= deltaTime;
                        if (_errandTimer <= 0f) ReturnToPost();
                    }
                    if (SpotTaken() || !FollowPath(settings != null ? settings.chaseMoveSpeed : 2.2f, true, deltaTime))
                    {
                        transform.Rotate(0f, 90f * deltaTime, 0f);
                    }
                    break;

                case Errand.Investigate:
                    CurrentState = GuardState.Patrol;
                    if (HoldsPosition || IsBoss)
                    {
                        RotateTowardPosition(_errandPoint, LookTurnSpeed, deltaTime);
                        _errandTimer -= deltaTime;
                    }
                    else if (SpotTaken() || !FollowPath(2f, true, deltaTime))
                    {
                        RotateTowardPosition(_errandPoint, LookTurnSpeed, deltaTime);
                        _errandTimer -= deltaTime;
                    }
                    if (_errandTimer <= 0f) ReturnToPost();
                    break;

                case Errand.Search:
                    Search(deltaTime);
                    break;

                case Errand.Returning:
                    CurrentState = GuardState.Patrol;
                    if (!FollowPath(1.6f, true, deltaTime))
                    {
                        _errand = Errand.None;
                        _currentWaypointIndex = 0;
                        _lookIndex = 0;
                    }
                    break;
            }
            return true;
        }

        /// <summary>
        /// True while a boss is fighting. The chime can be thrown then whoever has seen the player: nobody is lured,
        /// but what cards add to it still lands.
        /// </summary>
        public static bool BossFight
        {
            get
            {
                foreach (GuardBase guard in All) if (guard.InBossFight) return true;
                return false;
            }
        }

        /// <summary>True for a boss whose fight is on.</summary>
        protected virtual bool InBossFight => false;

        /// <summary>True while any guard has noticed something and not yet settled down.</summary>
        public static bool AnyoneAware
        {
            get
            {
                if (AlarmNet.Active) return true;
                foreach (GuardBase guard in All)
                {
                    if (guard.CurrentState != GuardState.Dead && guard.Sensor != null
                        && (guard.IsAlerted || guard.Sensor.IsDetectingPlayer
                            || (guard.CurrentState != GuardState.Patrol && !guard.IsSearching)))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Sends a guard brought in mid-fight to where the trouble is.</summary>
        public void Hunt(Vector3 point) => SearchFor(point);

        // Only the guard that sees a fallen comrade is put on alert; it goes to look. No one is called.
        private void LookForBodies(float deltaTime)
        {
            _bodyCheckTimer -= deltaTime;
            // Mid-hunt it has no time for the dead; it will still notice them afterwards.
            if (_bodyCheckTimer > 0f || !Sensor.enabled || _errand == Errand.Alerted) return;
            _bodyCheckTimer = BodyCheckInterval;

            foreach (GuardBase other in All)
            {
                if (!other.HasBody || _seenBodies.Contains(other) || !Notices(other.transform.position)) continue;
                _seenBodies.Add(other);
                SearchFor(other.transform.position);
                return;
            }
        }

        private bool Notices(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            bool near = distance <= BodySenseRadius;
            bool inSight = distance <= Sensor.EffectiveVisionRange + BodyExtraRange
                && Vector3.Angle(transform.forward, offset) <= Sensor.VisionHalfAngle + BodyExtraAngle;
            return (near || inSight) && Sensor.HasLineOfSight(point);
        }
    }
}
