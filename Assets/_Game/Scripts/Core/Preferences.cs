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
        private const string FrontKey = "ShadowStrike_FrontStrike";
        private const string ShineKey = "ShadowStrike_FloorShine";
        private static readonly int ShineId = Shader.PropertyToID("_GroundShine");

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

        /// <summary>Relief and glints on the floor.</summary>
        public static bool FloorShine
        {
            get => PlayerPrefs.GetInt(ShineKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(ShineKey, value ? 1 : 0);
                Shader.SetGlobalFloat(ShineId, value ? 1f : 0f);
            }
        }

        /// <summary>Strikes land from any side, not only from behind. Being tried out; off to begin with.</summary>
        public static bool FrontStrike
        {
            get => PlayerPrefs.GetInt(FrontKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(FrontKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private static void SetVolume(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            AudioListener.volume = Effects;
            Changed?.Invoke();
        }

        /// <summary>Applied as the game starts, whichever scene comes first.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            AudioListener.volume = Effects;
            Shader.SetGlobalFloat(ShineId, FloorShine ? 1f : 0f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;
    }
}
