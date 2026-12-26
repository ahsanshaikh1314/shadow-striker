using System.Collections.Generic;
using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>The player's character standing behind the menu, or the skin being looked at, which slowly turns. A finger drawn across the screen spins it.</summary>
    public class MenuStage : MonoBehaviour
    {
        private const float TurnSpeed = 38f;
        private const float SettleSpeed = 6f;
        private const float DegreesAcross = 360f; // for a drag the width of the screen

        [SerializeField] private GameObject[] models = new GameObject[0]; // in the order of SkinShop.Names
        [SerializeField] private Transform turntable;

        private Quaternion _front;
        private bool _turning;
        private bool _held, _returning;
        private float _heldX;
        private Quaternion _before; // how it stood when it was taken hold of
        private readonly List<RaycastResult> _under = new List<RaycastResult>();
        private UniversalRenderPipelineAsset _pipeline;
        private float _renderScale;
        private int _smoothing;

        private void Awake() => _front = turntable.localRotation;

        // Little else is drawn here, so the menu is rendered at full size with smoothed edges, and play is left as it was.
        private void OnEnable()
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null) return;
            _renderScale = _pipeline.renderScale;
            _smoothing = _pipeline.msaaSampleCount;
            _pipeline.renderScale = 1f;
            _pipeline.msaaSampleCount = 4;
        }

        private void OnDisable()
        {
            _held = _returning = false;
            if (_pipeline == null) return;
            _pipeline.renderScale = _renderScale;
            _pipeline.msaaSampleCount = _smoothing;
            _pipeline = null;
        }

        public void Show(int skin, bool turning, bool lightBlades)
        {
            _turning = turning;
            for (int i = 0; i < models.Length; i++) models[i].SetActive(i == skin);
            if (skin >= 0 && skin < models.Length) PlayerSwords.Show(models[skin].transform, PlayerSwords.Katana, lightBlades);
        }

        private void Update()
        {
            if (Drag()) return;
            if (_returning)
            {
                Quaternion home = _turning ? _before : _front;
                turntable.localRotation = Quaternion.Slerp(turntable.localRotation, home, SettleSpeed * Time.unscaledDeltaTime);
                _returning = Quaternion.Angle(turntable.localRotation, home) > 1f;
            }
            else if (_turning) turntable.Rotate(0f, TurnSpeed * Time.unscaledDeltaTime, 0f, Space.World);
            else turntable.localRotation = Quaternion.Slerp(turntable.localRotation, _front, SettleSpeed * Time.unscaledDeltaTime);
        }

        // Turns with the finger while it is down, and goes back when it is lifted.
        private bool Drag()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                if (_held) _returning = true;
                _held = false;
                return false;
            }
            Vector2 at = pointer.position.ReadValue();
            if (!_held)
            {
                if (!pointer.press.wasPressedThisFrame || OnButton(at)) return false;
                if (!_returning) _before = turntable.localRotation;
                _held = true;
                _returning = false;
                _heldX = at.x;
            }
            turntable.Rotate(0f, (_heldX - at.x) * DegreesAcross / Screen.width, 0f, Space.World);
            _heldX = at.x;
            return true;
        }

        private bool OnButton(Vector2 at)
        {
            if (EventSystem.current == null) return false;
            _under.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, _under);
            return _under.Count > 0 && _under[0].gameObject.GetComponentInParent<Selectable>() != null;
        }
    }
}
