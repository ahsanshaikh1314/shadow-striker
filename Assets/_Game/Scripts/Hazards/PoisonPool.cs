using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>
    /// Poisons whoever wades through it, for as long as they stay and a moment after. Hiding cures it, as
    /// with a Spitter's dart, and it never takes the last point of health.
    /// </summary>
    public class PoisonPool : MonoBehaviour
    {
        private const float PerSecond = 9f;
        private const float LingerSeconds = 1.5f;
        private const float BubbleSeconds = 1.8f;

        [SerializeField] private Vector2 size = new Vector2(2f, 2f);
        [SerializeField] private Transform[] bubbles = new Transform[0];

        private PlayerController _player;

        private void Awake() => _player = FindAnyObjectByType<PlayerController>();

        private void Update()
        {
            if (_player == null || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;

            Vector3 offset = _player.transform.position - transform.position;
            float x = offset.x / (size.x * 0.5f), z = offset.z / (size.y * 0.5f);
            if (x * x + z * z <= 1f) _player.ApplyPoison(PerSecond, LingerSeconds);

            for (int i = 0; i < bubbles.Length; i++)
            {
                // Each swells, bursts and starts again, out of step with the others.
                float t = Mathf.Repeat(Time.time / BubbleSeconds + i / (float)bubbles.Length, 1f);
                bubbles[i].localScale = Vector3.one * (0.26f * Mathf.Sin(t * Mathf.PI * 0.5f) * (t < 0.92f ? 1f : 0f));
            }
        }
    }
}
