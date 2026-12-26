using System.Collections.Generic;
using ShadowStrike.Guards;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        Failed
    }

    /// <summary>
    /// Per-scene coordinator for a run and the tutorial: the 30 FPS budget, pause, death, restarting in place
    /// and the way back to the menu.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string TargetFpsPrefsKey = "ShadowStrike_TargetFPS";
        private const string MainMenuScene = "MainMenu";

        public static GameManager Instance { get; private set; }

        [SerializeField] private int targetFrameRate = 30;

        private readonly List<IResettable> _resettables = new List<IResettable>();
        private bool _isModalSuspended;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public bool IsInputActive => CurrentState == GameState.Playing && !_isModalSuspended;
        /// <summary>True while a menu has stopped the clock: the pause screen or the upgrade cards.</summary>
        public bool IsTimeHeld => CurrentState == GameState.Paused || _isModalSuspended;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            AlarmNet.Reset();
            ApplyMobilePerformanceBudget();
            CharacterVfxHelper.Prewarm(3, 6);
            CollectSceneResettables();
            if (GetComponent<GameFeel>() == null)
            {
                gameObject.AddComponent<GameFeel>();
            }
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing && !_isModalSuspended) AlarmNet.Tick(Time.deltaTime);
        }

        private void OnDisable()
        {
            _isModalSuspended = false;
            if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.RaiseLevelStarted();
        }

        private void ApplyMobilePerformanceBudget()
        {
            ApplyPerformanceSettings(GetSavedTargetFrameRate(targetFrameRate));
        }

        public static int GetSavedTargetFrameRate(int defaultFps = 30)
        {
            int saved = PlayerPrefs.GetInt(TargetFpsPrefsKey, defaultFps);
            return saved >= 60 ? 60 : 30;
        }

        public static void SetTargetFrameRate(int fps)
        {
            int clamped = fps >= 60 ? 60 : 30;
            PlayerPrefs.SetInt(TargetFpsPrefsKey, clamped);
            PlayerPrefs.Save();
            ApplyPerformanceSettings(clamped);
        }

        public static void ApplyPerformanceSettings(int fps)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            QualitySettings.vSyncCount = fps >= 60 ? 1 : 0;
#else
            QualitySettings.vSyncCount = 0;
#endif
            Application.targetFrameRate = fps;
        }

        public void RegisterResettable(IResettable resettable)
        {
            if (resettable != null && !_resettables.Contains(resettable))
            {
                _resettables.Add(resettable);
            }
        }

        public void TriggerFail()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            CurrentState = GameState.Failed;
            Time.timeScale = 1f;
            GameEvents.RaiseLevelFailed();
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            CurrentState = GameState.Paused;
            Time.timeScale = 0f;
            GameEvents.RaiseGamePausedChanged(true);
        }

        public void SetModalSuspended(bool suspended)
        {
            _isModalSuspended = suspended;
            Time.timeScale = suspended ? 0f : (CurrentState == GameState.Paused ? 0f : 1f);
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused)
            {
                return;
            }

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.RaiseGamePausedChanged(false);
        }

        /// <summary>Puts everything back where it was, without loading the scene again.</summary>
        public void RestartLevel()
        {
            _isModalSuspended = false;
            Time.timeScale = 1f;

            Projectile.DespawnAllActive();
            Bomb.DespawnAll();
            AlarmNet.Reset();

            for (int i = 0; i < _resettables.Count; i++)
            {
                if (_resettables[i] is Object unityObj && unityObj == null)
                {
                    continue;
                }
                _resettables[i].ResetState();
            }

            CurrentState = GameState.Playing;
            GameEvents.RaiseGamePausedChanged(false);
            GameEvents.RaiseLevelStarted();
        }

        public void LoadMainMenu()
        {
            GameEvents.RaiseLeaving(); // while everything still stands
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuScene);
        }

        private void CollectSceneResettables()
        {
            _resettables.Clear();
            MonoBehaviour[] allBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
            for (int i = 0; i < allBehaviours.Length; i++)
            {
                if (allBehaviours[i] is IResettable resettable)
                {
                    _resettables.Add(resettable);
                }
            }
        }
    }
}
