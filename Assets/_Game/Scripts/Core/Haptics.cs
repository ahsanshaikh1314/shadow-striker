namespace ShadowStrike.Core
{
    /// <summary>
    /// Short Android vibration pulses. No-op in the Editor and on other platforms.
    /// </summary>
    public static class Haptics
    {
        public static void Vibrate(int milliseconds)
        {
            if (!Preferences.Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<UnityEngine.AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new UnityEngine.AndroidJavaClass("android.os.Build$VERSION");

                if (version.GetStatic<int>("SDK_INT") >= 26)
                {
                    using var effectClass = new UnityEngine.AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = effectClass.CallStatic<UnityEngine.AndroidJavaObject>("createOneShot", (long)milliseconds, -1);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch (UnityEngine.AndroidJavaException e)
            {
                UnityEngine.Debug.LogWarning($"[Shadow Strike] Vibration unavailable: {e.Message}");
            }
#endif
        }

#if UNITY_ANDROID
        // Referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the manifest.
        private static void RequestVibratePermission() => UnityEngine.Handheld.Vibrate();
#endif
    }
}
