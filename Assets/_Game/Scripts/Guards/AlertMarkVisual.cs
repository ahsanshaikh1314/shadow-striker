using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// The "!" that pops above a guard when it spots the player, then hides itself.
    /// </summary>
    public class AlertMarkVisual : MonoBehaviour
    {
        private const float Duration = 0.9f;
        private const float PopDuration = 0.15f;

        private float _elapsed;
        private Camera _camera;

        public void Show()
        {
            _elapsed = 0f;
            gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= Duration)
            {
                gameObject.SetActive(false);
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }
            if (_camera != null)
            {
                transform.rotation = _camera.transform.rotation;
            }

            float pop = Mathf.Clamp01(_elapsed / PopDuration);
            transform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, pop);
        }
    }
}
