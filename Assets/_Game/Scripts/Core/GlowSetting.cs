using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShadowStrike.Core
{
    /// <summary>Light that spills from bright things. The player may switch it off in the menu, for slower phones.</summary>
    [RequireComponent(typeof(Camera))]
    public class GlowSetting : MonoBehaviour
    {
        private const string Key = "ShadowStrike_Glow";

        private static event System.Action Changed;

        public static bool IsOn
        {
            get => PlayerPrefs.GetInt(Key, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        private void OnEnable()
        {
            Changed += Apply;
            Apply();
        }

        private void OnDisable() => Changed -= Apply;

        private void Apply() => GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing = IsOn;
    }
}
