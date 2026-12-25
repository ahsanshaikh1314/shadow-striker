using System;
using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// What the player has set for sound and feel. Effects are the listener's volume; music takes no notice of
    /// that and keeps its own, so the two move apart.
    /// </summary>
    public static class Preferences
    {
        private const string OldSoundKey = "ShadowStrike_Sound"; // the single switch there used to be
        private const string MusicKey = "ShadowStrike_Music";
        private const string EffectsKey = "ShadowStrike_Effects";
        private const string VibrationKey = "ShadowStrike_Vibration";
        private const string ShakeKey = "ShadowStrike_Shake";

        /// <summary>Raised when a volume moves.</summary>
        public static event Action Changed;

        private static float Before => PlayerPrefs.GetInt(OldSoundKey, 1) != 0 ? 1f : 0f;

        public static float Music
        {
            get => PlayerPrefs.GetFloat(MusicKey, Before);
            set => SetVolume(MusicKey, value);
        }

        public static float Effects
        {
            get => PlayerPrefs.GetFloat(EffectsKey, Before);
            set => SetVolume(EffectsKey, value);
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(VibrationKey, 1) != 0;
            set => PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0);
        }

        public static bool Shake
        {
            get => PlayerPrefs.GetInt(ShakeKey, 1) != 0;
            set => PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0);
        }

        private static void SetVolume(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            AudioListener.volume = Effects;
            Changed?.Invoke();
        }

        /// <summary>Applied as the game starts, whichever scene comes first.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply() => AudioListener.volume = Effects;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;
    }
}
