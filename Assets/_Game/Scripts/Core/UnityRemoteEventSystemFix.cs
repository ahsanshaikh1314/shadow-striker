#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Swaps InputSystemUIInputModule for StandaloneInputModule during Editor Play mode
    /// so Unity Remote 5 (which forwards touches via legacy UnityEngine.Input) works
    /// across all scenes without altering Android APK builds.
    /// </summary>
    internal static class UnityRemoteEventSystemFix
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureStandaloneInputModule();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureStandaloneInputModule();
        }

        private static void EnsureStandaloneInputModule()
        {
            EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include);

            for (int i = 0; i < eventSystems.Length; i++)
            {
                EventSystem es = eventSystems[i];
                InputSystemUIInputModule newModule = es.GetComponent<InputSystemUIInputModule>();
                if (newModule != null)
                {
                    newModule.enabled = false;
                    Object.Destroy(newModule);
                }

                if (es.GetComponent<StandaloneInputModule>() == null)
                {
                    es.gameObject.AddComponent<StandaloneInputModule>();
                }
            }
        }
    }
}
#endif
