using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// The shared alarm. A shout recruits nearby guards, which hunt the last place anyone saw the
    /// player until nobody has seen them for the cool-down. Used by both campaign and endless.
    /// </summary>
    public static class AlarmNet
    {
        public const float ShoutRadius = 10f;
        private const int MaxFollowers = 4;

        public static bool Active => _timer > 0f;
        public static float Remaining01 => Duration > 0f ? Mathf.Clamp01(_timer / Duration) : 0f;
        public static Vector3 LastSeen { get; private set; }
        private static float Duration => RunModifiers.Active.IsEndlessMode ? 5f : 8f;

        private static float _timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => _timer = 0f;

        public static void Raise(Vector3 from, Vector3 playerPosition)
        {
            bool wasActive = Active;
            _timer = Duration;
            LastSeen = playerPosition;

            int followers = 0;
            foreach (GuardBase guard in GuardBase.All)
            {
                if (followers >= MaxFollowers) break;
                Vector3 offset = guard.transform.position - from;
                offset.y = 0f;
                if (offset.sqrMagnitude <= ShoutRadius * ShoutRadius && guard.Alert())
                {
                    followers++;
                }
            }

            if (!wasActive)
            {
                GameEvents.RaiseAlarmRaised();
            }
        }

        /// <summary>A guard can see the player, so the hunt carries on from there.</summary>
        public static void Report(Vector3 playerPosition)
        {
            if (Active)
            {
                _timer = Duration;
                LastSeen = playerPosition;
            }
        }

        public static void Tick(float deltaTime)
        {
            if (_timer > 0f) _timer -= deltaTime;
        }

        public static void Shorten(float seconds) => _timer -= seconds;

        public static void ShiftOrigin(Vector3 delta) => LastSeen += delta;
    }
}
