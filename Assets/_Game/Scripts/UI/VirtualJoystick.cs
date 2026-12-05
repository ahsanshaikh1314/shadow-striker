using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Touch/pointer virtual joystick confined to the bottom-third thumb zone,
    /// with optional keyboard (WASD/Arrows) fallback for desktop/Editor playtesting.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("UI References")]
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;

        [Header("Behavior")]
        [SerializeField] private float handleRange = 90f;
        [SerializeField] [Range(0f, 0.5f)] private float deadZone = 0.1f;
        [SerializeField] private bool floatingMode = true;
        [SerializeField] private bool hideWhenIdle = false;
        [SerializeField] private bool allowKeyboardFallback = true;

        private RectTransform _touchArea;
        private Canvas _rootCanvas;
        private Camera _uiCamera;
        private Vector2 _restAnchoredPosition;
        private Vector2 _pointerInput;
        private bool _isDragging;
        private int _activePointerId = int.MinValue;

        public Vector2 Direction
        {
            get
            {
                if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
                {
                    return Vector2.zero;
                }

                if (_isDragging && _pointerInput.sqrMagnitude > 0.0001f)
                {
                    return _pointerInput;
                }

                if (allowKeyboardFallback)
                {
                    Vector2 kb = ReadKeyboardDirection();
                    if (kb.sqrMagnitude > 0.0001f)
                    {
                        return kb;
                    }
                }

                return Vector2.zero;
            }
        }

        private void Awake()
        {
            _touchArea = GetComponent<RectTransform>();
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _uiCamera = _rootCanvas.worldCamera;
            }

            if (background != null)
            {
                _restAnchoredPosition = background.anchoredPosition;
                if (hideWhenIdle)
                {
                    background.gameObject.SetActive(false);
                }
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetJoystick();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ResetJoystick();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isDragging)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            _isDragging = true;
            _activePointerId = eventData.pointerId;

            if (background != null)
            {
                background.gameObject.SetActive(true);
                if (floatingMode && _touchArea != null &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _touchArea, eventData.position, _uiCamera, out Vector2 localPoint))
                {
                    background.anchoredPosition = localPoint;
                }
            }

            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId || background == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, _uiCamera, out Vector2 localOffset))
            {
                return;
            }

            Vector2 normalized = localOffset / Mathf.Max(1f, handleRange);
            float magnitude = normalized.magnitude;

            if (magnitude < deadZone)
            {
                _pointerInput = Vector2.zero;
            }
            else if (magnitude > 1f)
            {
                _pointerInput = normalized / magnitude;
            }
            else
            {
                float rescaled = (magnitude - deadZone) / (1f - deadZone);
                _pointerInput = (normalized / magnitude) * rescaled;
            }

            if (handle != null)
            {
                Vector2 clampedOffset = Vector2.ClampMagnitude(localOffset, handleRange);
                handle.anchoredPosition = clampedOffset;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetJoystick();
        }

        public void ResetJoystick()
        {
            _isDragging = false;
            _activePointerId = int.MinValue;
            _pointerInput = Vector2.zero;

            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }

            if (background != null)
            {
                background.anchoredPosition = _restAnchoredPosition;
                if (hideWhenIdle)
                {
                    background.gameObject.SetActive(false);
                }
            }
        }

        private static Vector2 ReadKeyboardDirection()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;

            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            Vector2 dir = new Vector2(x, y);
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }
    }
}
