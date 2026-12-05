using ShadowStrike.Level;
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

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject levelSelectPanel;

        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button openLevelSelectButton;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Button backToMainButton;

        [Header("Level Select Grid")]
        [SerializeField] private Transform levelButtonContainer;
        [SerializeField] private Color unlockedColor = new Color(0.18f, 0.62f, 0.52f, 1f);
        [SerializeField] private Color lockedColor = new Color(0.24f, 0.25f, 0.29f, 0.85f);

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (openLevelSelectButton != null) openLevelSelectButton.onClick.AddListener(ShowLevelSelect);
            if (backToMainButton != null) backToMainButton.onClick.AddListener(ShowMain);
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(OnResetProgressClicked);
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
            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

                GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelObj.transform.SetParent(btnObj.transform, false);

                RectTransform labelRect = labelObj.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(8f, 8f);
                labelRect.offsetMax = new Vector2(-8f, -8f);

                Text text = labelObj.GetComponent<Text>();
                text.font = builtinFont;
                text.alignment = TextAnchor.MiddleCenter;
                text.fontSize = 30;
                text.fontStyle = FontStyle.Bold;
                text.color = isUnlocked ? Color.white : new Color(0.65f, 0.65f, 0.7f, 1f);
                text.text = isUnlocked ? $"{entry.levelNumber:D2}\n{entry.displayTitle}" : $"{entry.levelNumber:D2}\nLOCKED";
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
