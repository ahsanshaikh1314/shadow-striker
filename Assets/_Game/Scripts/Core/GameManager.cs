using System.Collections.Generic;
using ShadowStrike.Guards;
using ShadowStrike.Level;
using ShadowStrike.Player;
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

    /// <summary>Outcome of the last cleared attempt, read by the win screen.</summary>
    public struct RunResult
    {
        public int Stars;
        public int CoinsEarned;
        public float Time;
        public float BestTime;
        public bool IsNewBest;
    }

    /// <summary>
    /// Per-scene coordinator handling 30 FPS budget setup, pause, fail/in-place restart,
    /// boss kill win condition, star scoring, coin rewards, paid healing and level progression.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string TargetFpsPrefsKey = "ShadowStrike_TargetFPS";
        private const int BaseHealCost = 50;
        private const int HealAmount = 35;
        private const int ClearReward = 15;
        private const int BonusStarReward = 10;

        public static GameManager Instance { get; private set; }

        [Header("Level Configuration")]
        [SerializeField] private int currentLevelNumber = 1;
        [SerializeField] private int totalLevels = LevelProgress.LevelCount;
        [SerializeField] private LevelRegistry levelRegistry;
        [SerializeField] private int targetFrameRate = 30;
        [SerializeField] private bool useInPlaceRestart = true;
        [SerializeField] private bool winOnBossKill = true;

        private readonly List<IResettable> _resettables = new List<IResettable>();
        private readonly List<GameObject> _transientObjects = new List<GameObject>();
        private bool _isModalSuspended;

        private GuardBase[] _guards = new GuardBase[0];
        private PlayerController _player;
        private bool _wasSpotted;
        private bool _wasHurt;
        private int _healsUsed;
        private int _pickupCoins;
        private float _runTime;

        public RunResult LastResult { get; private set; }
        /// <summary>Price of the next heal; doubles with each use in the same attempt.</summary>
        public int HealCost => BaseHealCost << Mathf.Min(_healsUsed, 10);
        public bool CanHeal => winOnBossKill && CurrentState == GameState.Playing && _player != null && !_player.IsDead
            && _player.CurrentHP < _player.MaxHP && Wallet.Balance >= HealCost;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int CurrentLevelNumber => currentLevelNumber;
        public int TotalLevels => levelRegistry != null && levelRegistry.LevelCount > 0 ? levelRegistry.LevelCount : totalLevels;
        public LevelRegistry LevelRegistry => levelRegistry;
        public bool WinOnBossKill => winOnBossKill;
        public bool IsInputActive => CurrentState == GameState.Playing && !_isModalSuspended;
        /// <summary>True while a menu has stopped the clock: the pause screen or endless mode's upgrade cards.</summary>
        public bool IsTimeHeld => CurrentState == GameState.Paused || _isModalSuspended;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LevelProgress.EnsureSaveVersion();
            AlarmNet.Reset();
            ApplyMobilePerformanceBudget();
            CharacterVfxHelper.Prewarm(3, 6);
            CollectSceneResettables();
            _guards = FindObjectsByType<GuardBase>(FindObjectsInactive.Include);
            _player = FindAnyObjectByType<PlayerController>();
            if (GetComponent<GameFeel>() == null)
            {
                gameObject.AddComponent<GameFeel>();
            }
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                _runTime += Time.deltaTime;
                if (!_isModalSuspended) AlarmNet.Tick(Time.deltaTime);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
            GameEvents.OnPlayerSpotted += HandlePlayerSpotted;
            GameEvents.OnPlayerHit += HandlePlayerHit;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
            _isModalSuspended = false;
            GameEvents.OnPlayerSpotted -= HandlePlayerSpotted;
            GameEvents.OnPlayerHit -= HandlePlayerHit;
            if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            ResetRunStats();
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
            Bomb.DespawnAll();
            AlarmNet.Reset();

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
            ResetRunStats();
            GameEvents.RaiseGamePausedChanged(false);
            GameEvents.RaiseLevelStarted(currentLevelNumber);
        }

        /// <summary>A floor coin pays the moment it is picked up, and only once ever.</summary>
        public void CollectPickup(int index)
        {
            if (LevelProgress.ClaimPickups(currentLevelNumber, 1 << index) == 0)
            {
                return;
            }
            _pickupCoins += CoinPickup.Value;
            Wallet.Add(CoinPickup.Value);
        }

        public bool TryHeal()
        {
            if (!CanHeal || !Wallet.TrySpend(HealCost))
            {
                return false;
            }

            _healsUsed++;
            _player.Heal(HealAmount);
            GameEvents.RaisePlayerHealed();
            return true;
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
            GameEvents.RaiseLeaving(); // while everything still stands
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
            LastResult = ScoreRun();
            LevelProgress.UnlockUpTo(currentLevelNumber + 1, TotalLevels);
            GameEvents.RaiseLevelCleared(currentLevelNumber);
        }

        private void HandlePlayerSpotted() => _wasSpotted = true;

        private void HandlePlayerHit(int damage) => _wasHurt = true;

        private void ResetRunStats()
        {
            _wasSpotted = false;
            _wasHurt = false;
            _healsUsed = 0;
            _pickupCoins = 0;
            _runTime = 0f;
        }

        private RunResult ScoreRun()
        {
            int stars = LevelProgress.StarClear;
            bool killedAll = true;
            for (int i = 0; i < _guards.Length; i++)
            {
                killedAll &= _guards[i] == null || _guards[i].IsKilledOrDying;
            }

            if (killedAll) stars |= LevelProgress.StarAllGuards;
            if (!_wasSpotted && !_wasHurt) stars |= LevelProgress.StarGhost;

            // Coins are paid only for stars never earned before, so replays cannot be farmed.
            int newStars = LevelProgress.AddStars(currentLevelNumber, stars);
            int coins = 0;
            if ((newStars & LevelProgress.StarClear) != 0) coins += ClearReward;
            if ((newStars & LevelProgress.StarAllGuards) != 0) coins += BonusStarReward;
            if ((newStars & LevelProgress.StarGhost) != 0) coins += BonusStarReward;
            Wallet.Add(coins);

            bool isNewBest = LevelProgress.SubmitTime(currentLevelNumber, _runTime);
            return new RunResult
            {
                Stars = stars,
                CoinsEarned = coins + _pickupCoins, // floor coins were paid as they were picked up
                Time = _runTime,
                BestTime = LevelProgress.GetBestTime(currentLevelNumber),
                IsNewBest = isNewBest
            };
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
