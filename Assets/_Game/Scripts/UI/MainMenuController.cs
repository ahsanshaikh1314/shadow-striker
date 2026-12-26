using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The main menu: playing or taking up a run, the mode of a new one, and the pages behind the buttons.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private const float ResetConfirmSeconds = 3f;
        private const string EndlessSceneName = "EndlessMode";

        [Header("Main Menu")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private Button endlessButton;
        [SerializeField] private TMP_Text endlessDetailLabel;
        [SerializeField] private TMP_Text endlessLabel;
        [Tooltip("Shown beside the play button while a run is put by.")]
        [SerializeField] private Button newRunButton;
        [SerializeField] private TMP_Text newRunLabel;
        [Header("The mode of a new run")]
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private Image normalMark;
        [SerializeField] private Image hardMark;
        [SerializeField] private TMP_Text modeHint;
        [Header("Pages of their own")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button settingsBack;
        [SerializeField] private Button recordsButton;
        [SerializeField] private GameObject recordsPanel;
        [SerializeField] private Button recordsBack;
        [SerializeField] private Button buffsButton;
        [SerializeField] private GameObject buffsPanel;
        [SerializeField] private Button buffsBack;
        [Tooltip("Goes through the tutorial again.")]
        [SerializeField] private Button tutorialButton;

        [Header("Resetting")]
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private TMP_Text resetProgressLabel;
        [SerializeField] private TMP_Text coinsLabel;

        private const float FullWidth = 900f, BesideWidth = 636f, Gap = 14f;

        private float _resetConfirmTimer;
        private float _newRunTimer; // a second tap within it gives the saved run up

        private void Awake()
        {
            GameManager.ApplyPerformanceSettings(GameManager.GetSavedTargetFrameRate());

            if (endlessButton != null) endlessButton.onClick.AddListener(OnEndlessClicked);
            if (newRunButton != null) newRunButton.onClick.AddListener(OnNewRunClicked);
            if (normalButton != null) normalButton.onClick.AddListener(() => ChooseMode(false));
            if (hardButton != null) hardButton.onClick.AddListener(() => ChooseMode(true));
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(OnResetProgressClicked);
            Wire(settingsButton, settingsBack, settingsPanel);
            Wire(recordsButton, recordsBack, recordsPanel);
            Wire(buffsButton, buffsBack, buffsPanel);
            if (tutorialButton != null) tutorialButton.onClick.AddListener(() => SceneManager.LoadScene(TutorialProgress.Scene));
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
            // For testing: F9 lets this player off the tutorial.
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                TutorialProgress.MarkDone();
                if (endlessDetailLabel != null) endlessDetailLabel.text = "TUTORIAL OFF";
            }
            if (_newRunTimer > 0f)
            {
                _newRunTimer -= Time.unscaledDeltaTime;
                if (_newRunTimer <= 0f) ShowNewRun(false);
            }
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
            RefreshSummary();
        }

        public void RefreshSummary()
        {
            if (coinsLabel != null) coinsLabel.text = Wallet.Balance.ToString();
            ShowPlay(RunSave.Load());
        }

        private void ChooseMode(bool hard)
        {
            Preferences.HardMode = hard;
            ShowPlay(RunSave.Load());
        }

        // A run put by keeps the mode it was begun in, so the choice then is for the next new one.
        private void ShowMode(RunSave save)
        {
            bool hard = Preferences.HardMode;
            if (normalMark != null) normalMark.enabled = !hard;
            if (hardMark != null) hardMark.enabled = hard;
            if (modeHint == null) return;
            string rule = hard ? "strike only from behind" : "strike from any side";
            modeHint.text = save != null ? $"New runs: {rule}" : char.ToUpperInvariant(rule[0]) + rule.Substring(1);
        }

        // With a run put by, the big button takes it up again and a small one beside it starts afresh.
        private void ShowPlay(RunSave save)
        {
            ShowMode(save);
            if (endlessDetailLabel != null)
            {
                int themes = EndlessZones.Themes.Length;
                bool hard = Preferences.HardMode;
                int best = hard ? EndlessProgress.BestHardDistance : EndlessProgress.BestDistance;
                endlessDetailLabel.text = save != null
                    ? $"{(save.zone > themes ? $"NIGHTMARE {save.zone - themes}" : $"ZONE {save.zone}")}  -  {save.distance:N0} m{(save.hard ? "  -  HARD" : string.Empty)}"
                    : best > 0 ? $"{(hard ? "HARD BEST" : "BEST")}  {best:N0} m" : string.Empty;
            }
            if (endlessLabel != null)
            {
                endlessLabel.text = save != null ? "CONTINUE" : "PLAY";
                endlessLabel.fontSize = save != null ? 62f : 92f;
                endlessLabel.characterSpacing = save != null ? 8f : 24f;
            }
            if (endlessButton != null)
            {
                var rect = (RectTransform)endlessButton.transform;
                rect.sizeDelta = new Vector2(save != null ? BesideWidth : FullWidth, rect.sizeDelta.y);
                rect.anchoredPosition = new Vector2(save != null ? (BesideWidth - FullWidth) * 0.5f : 0f, rect.anchoredPosition.y);
            }
            if (newRunButton != null)
            {
                newRunButton.gameObject.SetActive(save != null);
                var rect = (RectTransform)newRunButton.transform;
                rect.sizeDelta = new Vector2(FullWidth - BesideWidth - Gap, rect.sizeDelta.y);
                rect.anchoredPosition = new Vector2((BesideWidth + Gap) * 0.5f, rect.anchoredPosition.y);
            }
            _newRunTimer = 0f;
            ShowNewRun(false);
        }

        private void ShowNewRun(bool confirming)
        {
            if (newRunLabel == null) return;
            newRunLabel.text = confirming ? "TAP\nAGAIN" : "NEW\nRUN";
            newRunLabel.color = confirming ? UITheme.Crimson : UITheme.Text;
        }

        private void OnEndlessClicked()
        {
            // Someone who has never run is shown how first; once in the game they are not asked again.
            if (!TutorialProgress.Done && !RunSave.Exists && EndlessProgress.BestDistance == 0 && Application.CanStreamedLevelBeLoaded(TutorialProgress.Scene))
            {
                SceneManager.LoadScene(TutorialProgress.Scene);
                return;
            }
            TutorialProgress.MarkDone();
            RunSave.Resume = RunSave.Exists;
            SceneManager.LoadScene(EndlessSceneName);
        }

        // Giving up a run takes two taps.
        private void OnNewRunClicked()
        {
            if (_newRunTimer <= 0f)
            {
                _newRunTimer = ResetConfirmSeconds;
                ShowNewRun(true);
                return;
            }
            TutorialProgress.MarkDone(); // they have run before
            RunSave.Clear();
            OnEndlessClicked();
        }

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
            Wallet.Reset();
            SkinShop.Reset();
            TutorialProgress.Reset(); // wiped clean, the player is new again
            EndlessProgress.Reset();
            CardLog.Clear();
            RunSave.Clear();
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
    }
}
