using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The phone's Back, by its button or by a swipe in from the edge. It closes what is open, pauses a game in
    /// play, and from the main menu puts the app away. Android 13 and later hands Back to a callback the app
    /// registers; older phones, and the editor (Escape), report it as a key. Both are listened to.
    /// </summary>
    public class PhoneBack : MonoBehaviour
    {
        private const float Quiet = 0.3f; // one press, however many ways it is reported

        private float _quietUntil;
        private volatile bool _asked; // set from Android's own thread

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("PhoneBack", typeof(PhoneBack)));

        private void Update()
        {
            bool pressed = _asked;
            _asked = false;
            if (Keyboard.current != null) pressed |= Keyboard.current.escapeKey.wasPressedThisFrame;
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Escape); // a phone with no keyboard still reports Back here
#endif
            if (!pressed || Time.unscaledTime < _quietUntil) return;
            _quietUntil = Time.unscaledTime + Quiet;
            GoBack();
        }

        private static void GoBack()
        {
            if (BackButton.GoBack()) return;
            GameManager game = GameManager.Instance;
            if (game != null)
            {
                if (game.IsInputActive) game.PauseGame(); // a card choice on the table waits to be made
                return;
            }
            PutAway();
        }

        private static void PutAway()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call<bool>("moveTaskToBack", true);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private const int OverlayPriority = 1000000; // Android's PRIORITY_OVERLAY: ahead of the engine's own

        private Callback _callback;

        private void Start()
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") < 33) return; // older phones send the key
            }
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            _callback = new Callback(this);
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using AndroidJavaObject dispatcher = activity.Call<AndroidJavaObject>("getOnBackInvokedDispatcher");
                dispatcher.Call("registerOnBackInvokedCallback", OverlayPriority, _callback);
            }));
        }

        private sealed class Callback : AndroidJavaProxy
        {
            private readonly PhoneBack _owner;

            public Callback(PhoneBack owner) : base("android.window.OnBackInvokedCallback") => _owner = owner;

            [Preserve] // Android calls it by its name, so code stripping must leave it in
            public void onBackInvoked() => _owner._asked = true;
        }
#endif
    }
}
