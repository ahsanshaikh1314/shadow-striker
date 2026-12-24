using System.Collections.Generic;
using ShadowStrike.Guards;
using ShadowStrike.Level;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        Won,
        Failed
    }

    /// <summary>
    /// Per-scene coordinator handling 30 FPS budget setup, pause, fail/in-place restart,
    /// boss kill win condition, and PlayerPrefs level progression.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string TargetFpsPrefsKey = "ShadowStrike_TargetFPS";

        public static GameManager Instance { get; private set; }

        [Header("Level Configuration")]
        [SerializeField] private int currentLevelNumber = 1;
        [SerializeField] private int totalLevels = 10;
        [SerializeField] private LevelRegistry levelRegistry;
        [SerializeField] private int targetFrameRate = 30;
        [SerializeField] private bool useInPlaceRestart = true;
        [SerializeField] private bool winOnBossKill = true;

        private readonly List<IResettable> _resettables = new List<IResettable>();
        private readonly List<GameObject> _transientObjects = new List<GameObject>();
        private bool _isModalSuspended;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int CurrentLevelNumber => currentLevelNumber;
        public int TotalLevels => levelRegistry != null && levelRegistry.LevelCount > 0 ? levelRegistry.LevelCount : totalLevels;
        public LevelRegistry LevelRegistry => levelRegistry;
        public bool WinOnBossKill => winOnBossKill;
        public bool IsInputActive => CurrentState == GameState.Playing && !_isModalSuspended;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ApplyMobilePerformanceBudget();
            CharacterVfxHelper.Prewarm(3, 6);
            CollectSceneResettables();
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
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
            GameEvents.RaiseLevelStarted(currentLevelNumber);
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

        public void RegisterTransientObject(GameObject obj)
        {
            if (obj != null && !_transientObjects.Contains(obj))
            {
                _transientObjects.Add(obj);
            }
        }

        public void TriggerFail(FailReason reason)
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            CurrentState = GameState.Failed;
            Time.timeScale = 1f;
            GameEvents.RaiseLevelFailed(reason);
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

        public void RestartLevel()
        {
            _isModalSuspended = false;
            Time.timeScale = 1f;

            if (!useInPlaceRestart)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            Projectile.DespawnAllActive();

            for (int i = _transientObjects.Count - 1; i >= 0; i--)
            {
                if (_transientObjects[i] != null)
                {
                    Destroy(_transientObjects[i]);
                }
            }
            _transientObjects.Clear();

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
            GameEvents.RaiseLevelStarted(currentLevelNumber);
        }

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            int nextLevel = currentLevelNumber + 1;
            if (nextLevel > TotalLevels)
            {
                LoadMainMenu();
                return;
            }

            LoadLevel(nextLevel);
        }

        public void LoadLevel(int levelNumber)
        {
            Time.timeScale = 1f;
            if (levelRegistry != null && levelRegistry.TryGetLevel(levelNumber, out LevelEntry entry))
            {
                SceneManager.LoadScene(entry.sceneName);
                return;
            }

            string fallbackName = $"Level_{levelNumber:D2}";
            SceneManager.LoadScene(fallbackName);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            string menuName = levelRegistry != null ? levelRegistry.MainMenuSceneName : "MainMenu";
            SceneManager.LoadScene(menuName);
        }

        private void HandleGuardKilled(bool isBoss)
        {
            if (!winOnBossKill || !isBoss || CurrentState != GameState.Playing)
            {
                return;
            }

            CurrentState = GameState.Won;
            LevelProgress.UnlockUpTo(currentLevelNumber + 1, TotalLevels);
            GameEvents.RaiseLevelCleared(currentLevelNumber);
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
