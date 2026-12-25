using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The dash button of endless mode. It acts as the finger lands rather than as it lifts, and a shade
    /// drains from it while the dash is getting ready.
    /// </summary>
    public class DashButton : MonoBehaviour, IPointerDownHandler
    {
        private const float PopSeconds = 0.25f;

        [SerializeField] private Image shade;

        private PlayerDash _dash;
        private bool _wasReady = true;
        private float _pop;

        private void Start() => _dash = FindAnyObjectByType<PlayerDash>();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_dash != null) _dash.Press();
        }

        private void Update()
        {
            if (_dash == null) return;
            float wait = _dash.Wait01;
            shade.fillAmount = wait;
            bool ready = wait <= 0f;
            if (ready && !_wasReady) _pop = PopSeconds;
            _wasReady = ready;

            // A small hop says it is ready without the player having to look.
            _pop = Mathf.Max(0f, _pop - Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(_pop / PopSeconds * Mathf.PI));
        }
    }
}
