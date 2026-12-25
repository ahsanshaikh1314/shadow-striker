using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Level;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Controls the Main Menu and Level Select screens, backed by PlayerPrefs progress.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private const float ResetConfirmSeconds = 3f;
        private const string EndlessSceneName = "EndlessMode";

        [Header("Data")]
        [SerializeField] private LevelRegistry levelRegistry;

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject levelSelectPanel;

        [Header("Main Menu")]
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playDetailLabel;
        [SerializeField] private Button openLevelSelectButton;
        [SerializeField] private Button endlessButton;
        [SerializeField] private TMP_Text endlessDetailLabel;
        [Header("Pages of their own")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button settingsBack;
        [SerializeField] private Button recordsButton;
        [SerializeField] private GameObject recordsPanel;
        [SerializeField] private Button recordsBack;

        [Header("Resetting")]
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private TMP_Text resetProgressLabel;
        [SerializeField] private Button backToMainButton;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private TMP_Text starsLabel;

        [Header("Level Select Grid")]
        [SerializeField] private Transform levelButtonContainer;
        [SerializeField] private LevelCard levelCardTemplate;

        private float _resetConfirmTimer;

        private void Awake()
        {
            LevelProgress.EnsureSaveVersion();
            GameManager.ApplyPerformanceSettings(GameManager.GetSavedTargetFrameRate());

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (openLevelSelectButton != null) openLevelSelectButton.onClick.AddListener(ShowLevelSelect);
            if (endlessButton != null) endlessButton.onClick.AddListener(OnEndlessClicked);
            if (backToMainButton != null) backToMainButton.onClick.AddListener(ShowMain);
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(OnResetProgressClicked);
            Wire(settingsButton, settingsBack, settingsPanel);
            Wire(recordsButton, recordsBack, recordsPanel);
        }

        private void Wire(Button open, Button back, GameObject page)
        {
            if (open == null || page == null) return;
            open.onClick.AddListener(() =>
            {
                page.SetActive(true);
                mainPanel.SetActive(false);
            });
            back.onClick.AddListener(() =>
            {
                page.SetActive(false);
                ShowMain();
            });
        }

        private void Start() => ShowMain();

        private void Update()
        {
            if (_resetConfirmTimer > 0f)
            {
                _resetConfirmTimer -= Time.unscaledDeltaTime;
                if (_resetConfirmTimer <= 0f)
                {
                    SetResetLabel(false);
                }
            }
        }

        public void ShowMain()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            RefreshSummary();
        }

        public void ShowLevelSelect()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
            BuildLevelCards();
        }

        private int TotalLevels => levelRegistry != null && levelRegistry.LevelCount > 0 ? levelRegistry.LevelCount : LevelProgress.LevelCount;

        private int CurrentLevel => Mathf.Clamp(LevelProgress.GetUnlockedLevel(), 1, TotalLevels);

        public void RefreshSummary()
        {
            int stars = 0;
            for (int level = 1; level <= TotalLevels; level++)
            {
                stars += LevelProgress.CountStars(LevelProgress.GetStars(level));
            }

            if (coinsLabel != null) coinsLabel.text = Wallet.Balance.ToString();
            if (starsLabel != null) starsLabel.text = $"{stars}/{TotalLevels * 3}";
            if (endlessDetailLabel != null)
            {
                endlessDetailLabel.text = EndlessProgress.BestDistance > 0
                    ? $"BEST  {EndlessProgress.BestDistance:N0} m"
                    : string.Empty;
            }
            if (playDetailLabel != null)
            {
                playDetailLabel.text = levelRegistry != null && levelRegistry.TryGetLevel(CurrentLevel, out LevelEntry entry)
                    ? $"Level {CurrentLevel} - {entry.displayTitle}"
                    : $"Level {CurrentLevel}";
            }
        }

        private void OnPlayClicked() => LoadLevelNumber(CurrentLevel);

        private void OnEndlessClicked() => SceneManager.LoadScene(EndlessSceneName);

        // Wiping progress takes two taps.
        private void OnResetProgressClicked()
        {
            if (_resetConfirmTimer <= 0f)
            {
                _resetConfirmTimer = ResetConfirmSeconds;
                SetResetLabel(true);
                return;
            }

            _resetConfirmTimer = 0f;
            SetResetLabel(false);
            LevelProgress.ResetProgress();
            EndlessProgress.Reset();
            GetComponent<SuperShopController>()?.Refresh();
            GetComponent<SkinShopController>()?.Wear();
            RefreshSummary();
        }

        private void SetResetLabel(bool confirming)
        {
            if (resetProgressLabel != null)
            {
                resetProgressLabel.text = confirming ? "TAP AGAIN" : "RESET PROGRESS";
                resetProgressLabel.color = confirming ? UITheme.Crimson : UITheme.Muted;
            }
        }

        private void BuildLevelCards()
        {
            if (levelButtonContainer == null || levelRegistry == null || levelCardTemplate == null)
            {
                return;
            }

            for (int i = levelButtonContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(levelButtonContainer.GetChild(i).gameObject);
            }

            int unlockedLevel = LevelProgress.GetUnlockedLevel();
            for (int i = 0; i < levelRegistry.Levels.Count; i++)
            {
                LevelEntry entry = levelRegistry.Levels[i];
                LevelCard card = Instantiate(levelCardTemplate, levelButtonContainer);
                card.name = $"Card_Level_{entry.levelNumber:D2}";
                card.gameObject.SetActive(true);

                bool unlocked = entry.levelNumber <= unlockedLevel;
                card.Show(entry, unlocked, entry.levelNumber == CurrentLevel,
                    LevelProgress.CountStars(LevelProgress.GetStars(entry.levelNumber)));

                int number = entry.levelNumber;
                card.Button.onClick.AddListener(() => LoadLevelNumber(number));
            }
        }

        private void LoadLevelNumber(int levelNumber)
        {
            if (levelRegistry != null && levelRegistry.TryGetLevel(levelNumber, out LevelEntry entry))
            {
                SceneManager.LoadScene(entry.sceneName);
                return;
            }

            SceneManager.LoadScene($"Level_{levelNumber:D2}");
        }
    }
}
