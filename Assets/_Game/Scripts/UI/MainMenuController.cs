using ShadowStrike.Core;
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
        [Header("Data")]
        [SerializeField] private LevelRegistry levelRegistry;
        [SerializeField] private TMP_FontAsset uiFont;

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject levelSelectPanel;

        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button openLevelSelectButton;
        [SerializeField] private Button fpsToggleButton;
        [SerializeField] private TMP_Text fpsToggleLabel;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Button backToMainButton;

        [Header("Level Select Grid")]
        [SerializeField] private Transform levelButtonContainer;
        [SerializeField] private Color unlockedColor = new Color(0.18f, 0.62f, 0.52f, 1f);
        [SerializeField] private Color lockedColor = new Color(0.24f, 0.25f, 0.29f, 0.85f);

        private void Awake()
        {
            GameManager.ApplyPerformanceSettings(GameManager.GetSavedTargetFrameRate());

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (openLevelSelectButton != null) openLevelSelectButton.onClick.AddListener(ShowLevelSelect);
            if (fpsToggleButton != null) fpsToggleButton.onClick.AddListener(OnToggleFpsClicked);
            if (backToMainButton != null) backToMainButton.onClick.AddListener(ShowMain);
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(OnResetProgressClicked);
            RefreshFpsToggleLabel();
        }

        private void Start()
        {
            ShowMain();
            BuildLevelButtons();
        }

        public void ShowMain()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        }

        public void ShowLevelSelect()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
            BuildLevelButtons();
        }

        private void OnPlayClicked()
        {
            int unlocked = LevelProgress.GetUnlockedLevel();
            int total = levelRegistry != null ? levelRegistry.LevelCount : 10;
            int targetLevel = Mathf.Clamp(unlocked, 1, Mathf.Max(1, total));
            LoadLevelNumber(targetLevel);
        }

        private void OnResetProgressClicked()
        {
            LevelProgress.ResetProgress();
            BuildLevelButtons();
        }

        private void OnToggleFpsClicked()
        {
            int nextFps = GameManager.GetSavedTargetFrameRate() >= 60 ? 30 : 60;
            GameManager.SetTargetFrameRate(nextFps);
            RefreshFpsToggleLabel();
        }

        private void RefreshFpsToggleLabel()
        {
            if (fpsToggleLabel != null)
            {
                fpsToggleLabel.text = $"FPS: {GameManager.GetSavedTargetFrameRate()}";
            }
        }

        private void BuildLevelButtons()
        {
            if (levelButtonContainer == null || levelRegistry == null)
            {
                return;
            }

            for (int i = levelButtonContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(levelButtonContainer.GetChild(i).gameObject);
            }

            int unlockedLevel = LevelProgress.GetUnlockedLevel();
            if (uiFont == null)
            {
                uiFont = TMP_Settings.defaultFontAsset;
            }

            for (int i = 0; i < levelRegistry.Levels.Count; i++)
            {
                LevelEntry entry = levelRegistry.Levels[i];
                bool isUnlocked = entry.levelNumber <= unlockedLevel;

                GameObject btnObj = new GameObject($"Btn_Level_{entry.levelNumber:D2}", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(levelButtonContainer, false);

                Image img = btnObj.GetComponent<Image>();
                img.color = isUnlocked ? unlockedColor : lockedColor;

                Button btn = btnObj.GetComponent<Button>();
                btn.interactable = isUnlocked;
                if (isUnlocked)
                {
                    int capturedLevel = entry.levelNumber;
                    btn.onClick.AddListener(() => LoadLevelNumber(capturedLevel));
                }

                GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObj.transform.SetParent(btnObj.transform, false);

                RectTransform labelRect = labelObj.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(8f, 8f);
                labelRect.offsetMax = new Vector2(-8f, -8f);

                TextMeshProUGUI text = labelObj.GetComponent<TextMeshProUGUI>();
                text.font = uiFont;
                text.alignment = TextAlignmentOptions.Center;
                text.fontSize = 30;
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.color = isUnlocked ? Color.white : new Color(0.65f, 0.65f, 0.7f, 1f);
                int stars = LevelProgress.CountStars(LevelProgress.GetStars(entry.levelNumber));
                text.text = isUnlocked
                    ? $"{entry.levelNumber:D2}\n{entry.displayTitle}\nSTARS {stars}/3"
                    : $"{entry.levelNumber:D2}\nLOCKED";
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
