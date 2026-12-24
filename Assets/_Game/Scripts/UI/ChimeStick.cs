using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The chime button works as a small joystick: hold, drag to aim the stone, let go to throw.
    /// Letting go near the middle cancels.
    /// </summary>
    public class ChimeStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float DeadZone = 0.2f;

        [SerializeField] private RectTransform knob;
        [SerializeField] private float range = 170f;

        private PlayerAbilities _abilities;
        private int _pointer = int.MinValue;
        private Vector2 _aim;

        private void Start() => _abilities = FindAnyObjectByType<PlayerAbilities>();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointer != int.MinValue || _abilities == null || !_abilities.CanThrow) return;
            _pointer = eventData.pointerId;
            if (knob != null) knob.gameObject.SetActive(true);
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointer) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;

            Vector2 offset = local - rect.rect.center;
            if (knob != null) knob.anchoredPosition = Vector2.ClampMagnitude(offset, range);
            _aim = Vector2.ClampMagnitude(offset / range, 1f);
            _abilities.Aim(_aim.magnitude < DeadZone ? Vector2.zero : _aim);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointer) return;
            if (_aim.magnitude >= DeadZone) _abilities.ThrowAimed();
            else _abilities.CancelAim();
            Release();
        }

        private void OnDisable()
        {
            if (_abilities != null) _abilities.CancelAim();
            Release();
        }

        private void Release()
        {
            _pointer = int.MinValue;
            _aim = Vector2.zero;
            if (knob != null)
            {
                knob.anchoredPosition = Vector2.zero;
                knob.gameObject.SetActive(false);
            }
        }
    }
}
