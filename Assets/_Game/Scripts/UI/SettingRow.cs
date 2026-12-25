using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    public enum SettingKind { Smooth, Glow, Sound }

    /// <summary>One switch on the settings page. It reads and writes its own setting.</summary>
    [RequireComponent(typeof(Button))]
    public class SettingRow : MonoBehaviour
    {
        private const string SoundKey = "ShadowStrike_Sound";

        [SerializeField] private SettingKind kind;
        [SerializeField] private Image box;
        [SerializeField] private Sprite on;
        [SerializeField] private Sprite off;

        /// <summary>Applied as the game starts, whichever scene comes first.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplySound() => AudioListener.volume = PlayerPrefs.GetInt(SoundKey, 1) != 0 ? 1f : 0f;

        private bool Value
        {
            get
            {
                switch (kind)
                {
                    case SettingKind.Smooth: return GameManager.GetSavedTargetFrameRate() >= 60;
                    case SettingKind.Glow: return GlowSetting.IsOn;
                    default: return PlayerPrefs.GetInt(SoundKey, 1) != 0;
                }
            }
            set
            {
                switch (kind)
                {
                    case SettingKind.Smooth: GameManager.SetTargetFrameRate(value ? 60 : 30); break;
                    case SettingKind.Glow: GlowSetting.IsOn = value; break;
                    default:
                        PlayerPrefs.SetInt(SoundKey, value ? 1 : 0);
                        PlayerPrefs.Save();
                        ApplySound();
                        break;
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
