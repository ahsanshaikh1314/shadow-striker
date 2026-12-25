using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>Shrinks a button slightly while it is held down.</summary>
    public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const float PressedScale = 0.94f;

        private Selectable _selectable;

        private void Awake() => _selectable = GetComponent<Selectable>();

        private void OnDisable() => transform.localScale = Vector3.one;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable == null || _selectable.IsInteractable())
            {
                transform.localScale = Vector3.one * PressedScale;
            }
        }

        public void OnPointerUp(PointerEventData eventData) => transform.localScale = Vector3.one;
    }
}
