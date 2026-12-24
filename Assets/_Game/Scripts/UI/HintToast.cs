using TMPro;
using UnityEngine;

namespace ShadowStrike.UI
{
    /// <summary>Shows the level hint for a few seconds, then fades it out of the way.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HintToast : MonoBehaviour
    {
        private const float VisibleSeconds = 6f;
        private const float FadeSeconds = 0.6f;

        [SerializeField] private TMP_Text label;

        private CanvasGroup _group;
        private float _remaining;

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                gameObject.SetActive(false);
                return;
            }

            label.text = message;
            _remaining = VisibleSeconds;
            gameObject.SetActive(true);
            SetAlpha(1f);
        }

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }
            SetAlpha(Mathf.Clamp01(_remaining / FadeSeconds));
        }

        private void SetAlpha(float alpha)
        {
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
            }
            _group.alpha = alpha;
        }
    }
}
