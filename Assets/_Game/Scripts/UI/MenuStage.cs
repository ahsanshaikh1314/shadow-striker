using UnityEngine;

namespace ShadowStrike.UI
{
    /// <summary>The player's character standing behind the menu, or the skin being looked at, which slowly turns.</summary>
    public class MenuStage : MonoBehaviour
    {
        private const float TurnSpeed = 38f;
        private const float SettleSpeed = 6f;

        [SerializeField] private GameObject[] models = new GameObject[0]; // in the order of SkinShop.Names
        [SerializeField] private Transform turntable;

        private Quaternion _front;
        private bool _turning;

        private void Awake() => _front = turntable.localRotation;

        public void Show(int skin, bool turning)
        {
            _turning = turning;
            for (int i = 0; i < models.Length; i++) models[i].SetActive(i == skin);
        }

        private void Update()
        {
            if (_turning) turntable.Rotate(0f, TurnSpeed * Time.unscaledDeltaTime, 0f, Space.World);
            else turntable.localRotation = Quaternion.Slerp(turntable.localRotation, _front, SettleSpeed * Time.unscaledDeltaTime);
        }
    }
}
