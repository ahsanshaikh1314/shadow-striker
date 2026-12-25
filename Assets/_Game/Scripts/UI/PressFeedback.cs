using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>Shrinks a button slightly while it is held down, and gives it a voice when it is let go.</summary>
    public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private const float PressedScale = 0.94f;

        [SerializeField] private UiSound sound = UiSound.Tap;

        private Selectable _selectable;

        private void Awake() => _selectable = GetComponent<Selectable>();

        private void OnDisable() => transform.localScale = Vector3.one;

        private bool Works => _selectable == null || _selectable.IsInteractable();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Works) transform.localScale = Vector3.one * PressedScale;
        }

        public void OnPointerUp(PointerEventData eventData) => transform.localScale = Vector3.one;

        public void OnPointerClick(PointerEventData eventData) => UiSounds.Play(Works ? sound : UiSound.Refuse);
    }
}
