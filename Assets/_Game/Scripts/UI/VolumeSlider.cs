using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>One of the two volumes on the settings page.</summary>
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour
    {
        [SerializeField] private bool music;

        private void Awake() => GetComponent<Slider>().onValueChanged.AddListener(value =>
        {
            if (music) Preferences.Music = value;
            else Preferences.Effects = value;
        });

        private void OnEnable() => GetComponent<Slider>().SetValueWithoutNotify(music ? Preferences.Music : Preferences.Effects);

        private void OnDisable() => PlayerPrefs.Save();
    }
}
