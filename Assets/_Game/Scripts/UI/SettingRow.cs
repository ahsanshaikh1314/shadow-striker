using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    public enum SettingKind { Smooth, Glow, Vibration, Shake, FloorShine, FrontStrike }

    /// <summary>One switch on the settings page. It reads and writes its own setting.</summary>
    [RequireComponent(typeof(Button))]
    public class SettingRow : MonoBehaviour
    {
        [SerializeField] private SettingKind kind;
        [SerializeField] private Image box;
        [SerializeField] private Sprite on;
        [SerializeField] private Sprite off;

        private bool Value
        {
            get
            {
                switch (kind)
                {
                    case SettingKind.Smooth: return GameManager.GetSavedTargetFrameRate() >= 60;
                    case SettingKind.Glow: return GlowSetting.IsOn;
                    case SettingKind.Vibration: return Preferences.Vibration;
                    case SettingKind.FloorShine: return Preferences.FloorShine;
                    case SettingKind.FrontStrike: return Preferences.FrontStrike;
                    default: return Preferences.Shake;
                }
            }
            set
            {
                switch (kind)
                {
                    case SettingKind.Smooth: GameManager.SetTargetFrameRate(value ? 60 : 30); break;
                    case SettingKind.Glow: GlowSetting.IsOn = value; break;
                    case SettingKind.Vibration: Preferences.Vibration = value; break;
                    case SettingKind.FloorShine: Preferences.FloorShine = value; break;
                    case SettingKind.FrontStrike: Preferences.FrontStrike = value; break;
                    default: Preferences.Shake = value; break;
                }
            }
        }

        private void Awake() => GetComponent<Button>().onClick.AddListener(() =>
        {
            Value = !Value;
            Show();
        });

        private void OnEnable() => Show();

        private void Show() => box.sprite = Value ? on : off;
    }
}
