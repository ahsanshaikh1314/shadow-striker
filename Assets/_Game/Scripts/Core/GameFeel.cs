using System.Collections;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Impact feedback for kills and hits: brief hit-stop, camera shake and a short vibration.
    /// Added to the GameManager object at runtime.
    /// </summary>
    public class GameFeel : MonoBehaviour
    {
        private const float HitStopTimeScale = 0.05f;

        private TopDownCameraFollow _camera;
        private Coroutine _hitStop;

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
            GameEvents.OnPlayerHit += HandlePlayerHit;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
            GameEvents.OnPlayerHit -= HandlePlayerHit;
        }

        private void HandleGuardKilled(bool isBoss)
        {
            HitStop(isBoss ? 0.14f : 0.06f);
            Shake(isBoss ? 0.35f : 0.16f, isBoss ? 0.35f : 0.18f);
            Haptics.Vibrate(isBoss ? 80 : 30);
        }

        private void HandlePlayerHit(int damage)
        {
            Shake(0.3f, 0.25f);
            Haptics.Vibrate(60);
        }

        private void Shake(float amplitude, float duration)
        {
            if (_camera == null)
            {
                _camera = FindAnyObjectByType<TopDownCameraFollow>();
            }

            if (_camera != null)
            {
                _camera.Shake(amplitude, duration);
            }
        }

        // A menu that has stopped the clock owns the time scale until it closes.
        private static bool TimeHeld => GameManager.Instance != null && GameManager.Instance.IsTimeHeld;

        private void HitStop(float duration)
        {
            if (TimeHeld) return;
            if (_hitStop != null)
            {
                StopCoroutine(_hitStop);
            }
            _hitStop = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = HitStopTimeScale;
            yield return new WaitForSecondsRealtime(duration);

            if (!TimeHeld) Time.timeScale = 1f;
            _hitStop = null;
        }
    }
}
