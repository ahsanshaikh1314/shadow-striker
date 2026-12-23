using System.Collections;
using ShadowStrike.Core;
using ShadowStrike.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Drives the gameplay HUD (HP pips, level indicator, hidden badge) and overlay panels
    /// (Pause, Win, and one-tap Fail restart).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("HUD Elements")]
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private Image[] hpPips;
        [SerializeField] private Color hpActiveColor = new Color(0.95f, 0.25f, 0.28f, 1f);
        [SerializeField] private Color hpLostColor = new Color(0.25f, 0.25f, 0.28f, 0.45f);
        [SerializeField] private GameObject hiddenBadge;
        [SerializeField] private Button pauseButton;

        [Header("Coins")]
        [SerializeField] private Button healButton;
        [SerializeField] private TMP_Text healButtonLabel;
        [SerializeField] private TMP_Text coinsLabel;

        [Header("Overlay Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject failPanel;
        [SerializeField] private TMP_Text failReasonLabel;
        [SerializeField] private TMP_Text winSubtitleLabel;
        [SerializeField] private TMP_Text winDetailLabel;
        [SerializeField] [Min(0f)] private float resultPanelDelay = 0.8f;

        [Header("Overlay Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseMenuButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button winReplayButton;
        [SerializeField] private Button winMenuButton;
        [SerializeField] private Button failOneTapRestartButton;
        [SerializeField] private Button failMenuButton;

        private Coroutine _pendingPanel;

        private void Awake()
        {
            BindButtons();
            HideAllOverlays();
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerHPChanged += HandleHPChanged;
            GameEvents.OnPlayerHiddenChanged += HandleHiddenChanged;
            GameEvents.OnLevelStarted += HandleLevelStarted;
            GameEvents.OnLevelCleared += HandleLevelCleared;
            GameEvents.OnLevelFailed += HandleLevelFailed;
            GameEvents.OnGamePausedChanged += HandlePausedChanged;
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerHPChanged -= HandleHPChanged;
            GameEvents.OnPlayerHiddenChanged -= HandleHiddenChanged;
            GameEvents.OnLevelStarted -= HandleLevelStarted;
            GameEvents.OnLevelCleared -= HandleLevelCleared;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
            GameEvents.OnGamePausedChanged -= HandlePausedChanged;
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
        }

        private void BindButtons()
        {
            if (healButton != null) healButton.onClick.AddListener(() => GameManager.Instance?.TryHeal());
            if (pauseButton != null) pauseButton.onClick.AddListener(() => GameManager.Instance?.PauseGame());
            if (resumeButton != null) resumeButton.onClick.AddListener(() => GameManager.Instance?.ResumeGame());
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
            if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());

            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(() => GameManager.Instance?.LoadNextLevel());
            if (winReplayButton != null) winReplayButton.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
            if (winMenuButton != null) winMenuButton.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());

            if (failOneTapRestartButton != null) failOneTapRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
            if (failMenuButton != null) failMenuButton.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());
        }

        private void HandleLevelStarted(int levelNumber)
        {
            HideAllOverlays();

            if (levelLabel != null)
            {
                levelLabel.text = $"LEVEL {levelNumber:D2}";
            }

            if (hintLabel != null)
            {
                LevelRegistry registry = GameManager.Instance != null ? GameManager.Instance.LevelRegistry : null;
                if (registry != null && registry.TryGetLevel(levelNumber, out LevelEntry entry) && !string.IsNullOrEmpty(entry.hintText))
                {
                    hintLabel.text = entry.hintText;
                    hintLabel.gameObject.SetActive(true);
                }
                else
                {
                    hintLabel.gameObject.SetActive(false);
                }
            }

            RefreshHealUI();
        }

        private void HandleHPChanged(int currentHP, int maxHP)
        {
            if (hpPips == null)
            {
                return;
            }

            for (int i = 0; i < hpPips.Length; i++)
            {
                if (hpPips[i] == null)
                {
                    continue;
                }
                bool active = i < currentHP;
                hpPips[i].color = active ? hpActiveColor : hpLostColor;
                hpPips[i].gameObject.SetActive(i < maxHP);
            }

            RefreshHealUI();
        }

        private void HandleCoinsChanged(int balance) => RefreshHealUI();

        private void RefreshHealUI()
        {
            GameManager manager = GameManager.Instance;
            if (coinsLabel != null)
            {
                coinsLabel.text = $"COINS {Wallet.Balance}";
            }
            if (manager == null)
            {
                return;
            }
            if (healButtonLabel != null)
            {
                healButtonLabel.text = $"+1 HP  ({manager.HealCost})";
            }
            if (healButton != null)
            {
                healButton.interactable = manager.CanHeal;
            }
        }

        private void HandleHiddenChanged(bool isHidden)
        {
            if (hiddenBadge != null)
            {
                hiddenBadge.SetActive(isHidden);
            }
        }

        private void HandlePausedChanged(bool isPaused)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(isPaused);
            }
        }

        private void HandleLevelCleared(int levelNumber)
        {
            HideAllOverlays();
            ShowAfterDelay(winPanel);

            if (winDetailLabel != null && GameManager.Instance != null)
            {
                winDetailLabel.text = FormatResult(GameManager.Instance.LastResult);
            }

            bool isFinalLevel = GameManager.Instance != null && levelNumber >= GameManager.Instance.TotalLevels;
            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(!isFinalLevel);
            }

            if (winSubtitleLabel != null)
            {
                winSubtitleLabel.text = isFinalLevel
                    ? "All contracts complete!"
                    : $"Target eliminated. Level {levelNumber + 1} unlocked.";
            }
        }

        private void HandleLevelFailed(FailReason reason)
        {
            HideAllOverlays();
            ShowAfterDelay(failPanel);

            if (failReasonLabel != null)
            {
                failReasonLabel.text = reason switch
                {
                    FailReason.SentinelAlert => "SPOTTED BY SENTINEL",
                    FailReason.LaserContact => "LASER TRIGGERED",
                    FailReason.OutOfHealth => "TAKEN DOWN",
                    _ => "MISSION FAILED"
                };
            }
        }

        private static string FormatResult(RunResult result)
        {
            string text =
                $"{StarLine(result.Stars, LevelProgress.StarClear, "Target eliminated")}\n" +
                $"{StarLine(result.Stars, LevelProgress.StarAllGuards, "Every guard down")}\n" +
                $"{StarLine(result.Stars, LevelProgress.StarGhost, "Unseen and unhurt")}\n" +
                $"Time {result.Time:0.0}s  " + (result.IsNewBest ? "NEW BEST!" : $"(best {result.BestTime:0.0}s)");

            return result.CoinsEarned > 0 ? $"{text}\n+{result.CoinsEarned} coins" : text;
        }

        private static string StarLine(int stars, int star, string label)
        {
            return (stars & star) != 0
                ? $"<color=#F2C94C>[x] {label}</color>"
                : $"<color=#7A8090>[  ] {label}</color>";
        }

        // Lets the kill or death animation play before the panel covers it.
        private void ShowAfterDelay(GameObject panel)
        {
            if (panel != null)
            {
                _pendingPanel = StartCoroutine(ShowPanelRoutine(panel));
            }
            RefreshHealUI();
        }

        private IEnumerator ShowPanelRoutine(GameObject panel)
        {
            yield return new WaitForSecondsRealtime(resultPanelDelay);
            panel.SetActive(true);
            _pendingPanel = null;
        }

        private void HideAllOverlays()
        {
            if (_pendingPanel != null)
            {
                StopCoroutine(_pendingPanel);
                _pendingPanel = null;
            }
            if (pausePanel != null) pausePanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (failPanel != null) failPanel.SetActive(false);
        }
    }
}
