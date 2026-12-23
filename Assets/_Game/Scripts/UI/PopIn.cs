using UnityEngine;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Scales (and optionally fades) its object in each time it is enabled.
    /// Uses unscaled time so it also plays on the pause screen.
    /// </summary>
    public class PopIn : MonoBehaviour
    {
        [SerializeField] [Min(0f)] private float delay;
        [SerializeField] [Min(0.05f)] private float duration = 0.25f;
        [SerializeField] private float startScale = 0.85f;
        [SerializeField] private CanvasGroup fade;

        private float _elapsed;

        private void OnEnable()
        {
            _elapsed = 0f;
            Apply(0f);
        }

        private void OnDisable() => transform.localScale = Vector3.one;

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01((_elapsed - delay) / duration));
        }

        private void Apply(float t)
        {
            // Ease-out with a small overshoot.
            float u = t - 1f;
            float eased = 1f + u * u * (2.7f * u + 1.7f);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
            if (fade != null)
            {
                fade.alpha = t;
            }
        }
    }
}
