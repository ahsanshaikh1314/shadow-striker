using UnityEngine;

namespace ShadowStrike.UI
{
    public enum UiSound { Tap, Page, Card, Buy, Refuse, None }

    /// <summary>
    /// The clicks and rustles of the menus. The one asset lies in a Resources folder, so any button can play
    /// them without being wired up.
    /// </summary>
    public class UiSounds : ScriptableObject
    {
        private const float Volume = 0.55f;

        [SerializeField] private AudioClip[] clips = new AudioClip[0]; // in the order of UiSound

        private static UiSounds _asset;
        private static AudioSource _voice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            _asset = null;
            _voice = null;
        }

        public static void Play(UiSound sound)
        {
            if (sound == UiSound.None) return;
            if (_asset == null) _asset = Resources.Load<UiSounds>("UiSounds");
            if (_asset == null || (int)sound >= _asset.clips.Length || _asset.clips[(int)sound] == null) return;
            if (_voice == null)
            {
                var obj = new GameObject("UiSounds", typeof(AudioSource));
                DontDestroyOnLoad(obj);
                _voice = obj.GetComponent<AudioSource>();
                _voice.playOnAwake = false;
                _voice.ignoreListenerPause = true;
            }
            _voice.PlayOneShot(_asset.clips[(int)sound], Volume);
        }
    }
}
