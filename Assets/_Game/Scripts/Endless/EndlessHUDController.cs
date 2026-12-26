using ShadowStrike.Core;
using ShadowStrike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.Endless
{
    /// <summary>The run's own HUD: distance, zone and level, the storm, the boss, the way on, and the cards.</summary>
    public class EndlessHUDController : MonoBehaviour
    {
        private const float DraftLockSeconds = 0.35f; // a thumb already on its way down must not pick a card
        private const int MostPips = 5;

        [Tooltip("Everything that belongs to the run itself, hidden while the player is choosing a card.")]
        [SerializeField] private CanvasGroup runGroup;

        [Header("Top Run Bar")]
        [SerializeField] private TMP_Text distanceText;
        [SerializeField] private TMP_Text tierText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image xpFillImage;
        [SerializeField] private GameObject streakBadge;
        [SerializeField] private TMP_Text streakText;

        [Header("Storm")]
        [SerializeField] private Image stormVignetteImage;
        [SerializeField] private Image stormFill;
        [SerializeField] private TMP_Text stormDistanceText;

        [Header("Boss Health")]
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private Image bossFill;
        [SerializeField] private TMP_Text bossText;

        [Header("The way on")]
        [SerializeField] private GameObject objectiveRoot;
        [SerializeField] private TMP_Text objectiveText;
        [Tooltip("Points at an open gate that is off the screen.")]
        [SerializeField] private RectTransform exitArrow;

        [Header("A boss's name")]
        [SerializeField] private GameObject introRoot;
        [SerializeField] private TMP_Text introName;
        [SerializeField] private TMP_Text introHint;

        [Header("Entering a Nightmare")]
        [SerializeField] private GameObject nightmareRoot;
        [SerializeField] private TMP_Text nightmareRank;
        [SerializeField] private TMP_Text nightmareName;
        [SerializeField] private TMP_Text nightmareAbout;
        [SerializeField] private Image nightmareFace;
        [Tooltip("The newcomer of each rank, in the order of Nightmares.Names.")]
        [SerializeField] private Sprite[] nightmareFaces = new Sprite[0];
        [SerializeField] private Button nightmareButton;
        [Tooltip("The mark beside the zone's name while in Nightmare.")]
        [SerializeField] private RectTransform nightmareMark;

        [Header("Status Banner")]
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private TMP_Text bannerText;

        [Header("What the cards have ready")]
        [SerializeField] private TMP_Text statusText;

        [Header("A choice of cards")]
        [SerializeField] private GameObject draftRoot;
        [SerializeField] private TMP_Text draftTitle;
        [SerializeField] private TMP_Text draftNote;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardEdges;
        [SerializeField] private Image[] cardDiscs;
        [SerializeField] private Image[] cardIcons;
        [SerializeField] private TMP_Text[] cardTags;
        [SerializeField] private TMP_Text[] cardNames;
        [SerializeField] private TMP_Text[] cardTexts;
        [Tooltip("Five to a card.")]
        [SerializeField] private Image[] cardPips;
        [Tooltip("In the order of CardSchool, then the weapons.")]
        [SerializeField] private Sprite[] icons;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollText;
        [SerializeField] private Button skipButton;
        [SerializeField] private TMP_Text skipText;

        [Header("Run Summary")]
        [SerializeField] private GameObject summaryRoot;
        [SerializeField] private RunSummaryPage summaryPage;
        [SerializeField] private Button summaryButton;

        [Header("Records")]
        [SerializeField] private Button recordsButton;
        [SerializeField] private GameObject recordsRoot;
        [SerializeField] private Button recordsBack;

        [Tooltip("Flashes red round the screen when the player is hurt.")]
        [SerializeField] private Image hurtFlash;

        private const float SummaryDelay = 1.2f; // the fall is seen before it is counted up
        private const float NightmareLockSeconds = 1f;
        private static readonly Color NightmareRed = new Color(1f, 0.3f, 0.3f, 1f);

        private Draft _draft;
        private float _summaryIn;
        private float _answerableAt;
        private float _bannerTimer;
        private float _introTimer;
        private float _targetDangerAlpha;
        private float _bossShown = 1f;
        private float _bossTarget = 1f;
        private Transform _openGate;
        private Camera _camera;

        private void Awake()
        {
            for (int i = 0; i < cardButtons.Length; i++)
            {
                int index = i;
                cardButtons[i].onClick.AddListener(() => Answer(index));
            }
            rerollButton.onClick.AddListener(() => Answer(Draft.Rerolled));
            skipButton.onClick.AddListener(() => Answer(Draft.Skipped));
            if (nightmareButton != null) nightmareButton.onClick.AddListener(LeaveNightmareScreen);
            if (nightmareRoot != null) nightmareRoot.SetActive(false);
            if (nightmareMark != null) nightmareMark.gameObject.SetActive(false);
            summaryButton.onClick.AddListener(() =>
            {
                if (Time.unscaledTime >= _answerableAt) summaryRoot.SetActive(false);
            });
            recordsButton.onClick.AddListener(() =>
            {
                recordsRoot.SetActive(true);
            });
            recordsBack.onClick.AddListener(() => recordsRoot.SetActive(false));
            recordsRoot.SetActive(false);

            draftRoot.SetActive(false);
            if (statusText != null) statusText.text = string.Empty;
            if (bannerRoot != null) bannerRoot.SetActive(false);
            if (introRoot != null) introRoot.SetActive(false);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (streakBadge != null) streakBadge.SetActive(false);
            if (summaryRoot != null) summaryRoot.SetActive(false);
            if (objectiveRoot != null) objectiveRoot.SetActive(false);
            if (exitArrow != null) exitArrow.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            EndlessEvents.OnXPChanged += HandleXPChanged;
            EndlessEvents.OnRunMetricsChanged += HandleRunMetricsChanged;
            EndlessEvents.OnStormProximityChanged += HandleStormProximityChanged;
            EndlessEvents.OnStormChanged += HandleStormChanged;
            EndlessEvents.OnLevelUp += HandleLevelUp;
            EndlessEvents.OnBossMilestoneUpdated += HandleBossMilestoneUpdated;
            EndlessEvents.OnStreakChanged += HandleStreakChanged;
            EndlessEvents.OnStatusBanner += HandleStatusBanner;
            EndlessEvents.OnNightmare += HandleNightmare;
            EndlessEvents.OnBossIntro += HandleBossIntro;
            EndlessEvents.OnDraftOpened += HandleDraftOpened;
            EndlessEvents.OnStatusesChanged += HandleStatusesChanged;
            EndlessEvents.OnObjectiveChanged += HandleObjectiveChanged;
            GameEvents.OnLevelStarted += HandleLevelStarted;
            GameEvents.OnPlayerHit += HandlePlayerHit;
            GameEvents.OnGamePausedChanged += HandlePaused;
        }

        private void OnDisable()
        {
            EndlessEvents.OnXPChanged -= HandleXPChanged;
            EndlessEvents.OnRunMetricsChanged -= HandleRunMetricsChanged;
            EndlessEvents.OnStormProximityChanged -= HandleStormProximityChanged;
            EndlessEvents.OnStormChanged -= HandleStormChanged;
            EndlessEvents.OnLevelUp -= HandleLevelUp;
            EndlessEvents.OnBossMilestoneUpdated -= HandleBossMilestoneUpdated;
            EndlessEvents.OnStreakChanged -= HandleStreakChanged;
            EndlessEvents.OnStatusBanner -= HandleStatusBanner;
            EndlessEvents.OnNightmare -= HandleNightmare;
            EndlessEvents.OnBossIntro -= HandleBossIntro;
            EndlessEvents.OnDraftOpened -= HandleDraftOpened;
            EndlessEvents.OnStatusesChanged -= HandleStatusesChanged;
            EndlessEvents.OnObjectiveChanged -= HandleObjectiveChanged;
            GameEvents.OnLevelStarted -= HandleLevelStarted;
            GameEvents.OnPlayerHit -= HandlePlayerHit;
            GameEvents.OnGamePausedChanged -= HandlePaused;
        }

        private void Update()
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f && bannerRoot != null)
                {
                    bannerRoot.SetActive(false);
                }
            }

            if (_introTimer > 0f)
            {
                _introTimer -= Time.unscaledDeltaTime;
                if (_introTimer <= 0f && introRoot != null) introRoot.SetActive(false);
            }

            if (stormVignetteImage != null)
            {
                Color c = stormVignetteImage.color;
                c.a = Mathf.Lerp(c.a, _targetDangerAlpha, Time.deltaTime * 8f);
                stormVignetteImage.color = c;
            }

            if (bossFill != null && bossBarRoot != null && bossBarRoot.activeSelf)
            {
                _bossShown = Mathf.MoveTowards(_bossShown, _bossTarget, 0.8f * Time.deltaTime);
                bossFill.fillAmount = _bossShown;
            }

            if (_draft != null) Shimmer();

            if (hurtFlash != null && hurtFlash.color.a > 0f)
            {
                Color flash = hurtFlash.color;
                flash.a = Mathf.MoveTowards(flash.a, 0f, 1.2f * Time.unscaledDeltaTime);
                hurtFlash.color = flash;
            }

            if (_summaryIn > 0f)
            {
                _summaryIn -= Time.unscaledDeltaTime;
                if (_summaryIn <= 0f)
                {
                    summaryRoot.SetActive(true);
                    _answerableAt = Time.unscaledTime + DraftLockSeconds;
                }
            }
        }

        // The edge of a card worth stopping for keeps glowing.
        private void Shimmer()
        {
            float glow = 0.62f + 0.38f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < _draft.Choices.Count && i < cardEdges.Length; i++)
            {
                if (!_draft.Choices[i].Shines) continue;
                Color edge = _draft.Choices[i].TagColour;
                edge = Color.Lerp(edge, Color.white, 0.35f * glow);
                edge.a = glow;
                cardEdges[i].color = edge;
            }
        }

        private void HandleObjectiveChanged(string text, Transform openGate)
        {
            _openGate = openGate;
            if (objectiveRoot == null || objectiveText == null) return;
            objectiveRoot.SetActive(text.Length > 0);
            objectiveText.text = text;
            objectiveText.color = openGate != null ? new Color(0.36f, 0.95f, 0.86f, 1f) : UITheme.Text;
        }

        // An open gate that has slipped off the screen gets an arrow at the edge nearest to it.
        private void LateUpdate()
        {
            if (exitArrow == null) return;
            if (_camera == null) _camera = Camera.main;
            bool show = false;
            if (_openGate != null && _camera != null && (GameManager.Instance == null || GameManager.Instance.IsInputActive))
            {
                Vector3 at = _camera.WorldToViewportPoint(_openGate.position + Vector3.up * 0.8f);
                if (at.z < 0f) at = new Vector3(1f - at.x, 1f - at.y, 1f);
                show = at.x < 0.07f || at.x > 0.93f || at.y < 0.1f || at.y > 0.73f;
                if (show)
                {
                    Vector2 anchor = new Vector2(Mathf.Clamp(at.x, 0.1f, 0.9f), Mathf.Clamp(at.y, 0.3f, 0.69f));
                    Vector2 toward = new Vector2((at.x - 0.5f) * _camera.aspect, at.y - 0.5f);
                    exitArrow.anchorMin = exitArrow.anchorMax = anchor;
                    exitArrow.anchoredPosition = Vector2.zero;
                    // The picture points left.
                    exitArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toward.y, toward.x) * Mathf.Rad2Deg + 180f);
                    exitArrow.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
                }
            }
            if (exitArrow.gameObject.activeSelf != show) exitArrow.gameObject.SetActive(show);
        }

        public void ShowRunSummary(RunResult run)
        {
            if (summaryRoot == null) return;
            summaryPage.Fill(run);
            _summaryIn = SummaryDelay;
            runGroup.alpha = 0f; // the run is over, and the way on lies under its buttons
            runGroup.blocksRaycasts = false;
            if (objectiveRoot != null) objectiveRoot.SetActive(false);
            _openGate = null;
        }

        private void HandlePaused(bool paused)
        {
            runGroup.alpha = paused ? 0f : 1f;
            runGroup.blocksRaycasts = !paused;
        }

        // The harder the blow, the redder.
        private void HandlePlayerHit(int damage)
        {
            if (hurtFlash == null) return;
            Color flash = hurtFlash.color;
            flash.a = Mathf.Max(flash.a, Mathf.Clamp(0.15f + damage * 0.008f, 0.15f, 0.55f));
            hurtFlash.color = flash;
        }

        private void HandleLevelStarted(int levelNumber)
        {
            if (nightmareRoot != null) nightmareRoot.SetActive(false);
            CloseDraft();
            _summaryIn = 0f;
            if (summaryRoot != null) summaryRoot.SetActive(false);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (bannerRoot != null) bannerRoot.SetActive(false);
            if (introRoot != null) introRoot.SetActive(false);
            _introTimer = 0f;
        }

        private void HandleBossIntro(string title, string hint)
        {
            if (introRoot == null) return;
            introName.text = title;
            if (bossText != null) bossText.text = title;
            introHint.text = hint;
            introRoot.SetActive(true);
            _introTimer = 3.5f;
        }

        private void HandleXPChanged(int xp, int xpToNext, int runLevel)
        {
            if (levelText != null) levelText.text = runLevel.ToString();
            if (xpFillImage != null) xpFillImage.fillAmount = xpToNext > 0 ? Mathf.Clamp01((float)xp / xpToNext) : 0f;
        }

        private void HandleRunMetricsChanged(int distanceMeters, int tier, int kills)
        {
            if (distanceText != null) distanceText.text = $"{distanceMeters:N0}<size=60%> m</size>";
            ShowTier(tier);
        }

        // Past the fifth zone the label counts Nightmares instead, in red, with a mark beside it.
        private void ShowTier(int tier)
        {
            if (tierText == null) return;
            int rank = EndlessZones.NightmareRank(tier);
            tierText.text = rank == 0 ? $"ZONE {tier}" : $"NIGHTMARE {Nightmares.Roman(rank)}";
            tierText.color = rank == 0 ? UITheme.Muted : NightmareRed;
            if (nightmareMark == null) return;
            nightmareMark.gameObject.SetActive(rank > 0);
            if (rank > 0) nightmareMark.anchoredPosition = new Vector2(tierText.rectTransform.anchoredPosition.x - tierText.preferredWidth - 14f, nightmareMark.anchoredPosition.y);
        }

        // The screen that stops the run as a new rank begins.
        private void HandleNightmare(int rank)
        {
            if (nightmareRoot == null) return;
            nightmareRank.text = Nightmares.Roman(rank);
            nightmareName.text = Nightmares.Name(rank);
            nightmareAbout.text = Nightmares.About(rank);
            int face = Nightmares.Index(rank);
            Sprite picture = face < nightmareFaces.Length ? nightmareFaces[face] : null;
            nightmareFace.sprite = picture;
            nightmareFace.enabled = picture != null;
            nightmareRoot.SetActive(true);
            _answerableAt = Time.unscaledTime + NightmareLockSeconds;
            GameManager.Instance?.SetModalSuspended(true);
        }

        private void LeaveNightmareScreen()
        {
            if (Time.unscaledTime < _answerableAt) return; // a thumb already on its way down does not count
            nightmareRoot.SetActive(false);
            if (_draft == null) GameManager.Instance?.SetModalSuspended(false);
        }

        private void HandleStormProximityChanged(float danger01)
        {
            _targetDangerAlpha = Mathf.Clamp01(danger01) * 0.38f;
        }

        // The bar is the safe ground left behind the player: it empties and reddens as the storm nears.
        private void HandleStormChanged(float gap, float leash, StormStage stage, float secondsToNext)
        {
            float safe = leash > 0f ? Mathf.Clamp01(gap / leash) : 0f;
            if (stormFill != null)
            {
                stormFill.fillAmount = safe;
                stormFill.color = safe > 0.5f
                    ? Color.Lerp(new Color(0.89f, 0.68f, 0.29f), new Color(0.62f, 0.6f, 0.57f), (safe - 0.5f) * 2f)
                    : Color.Lerp(new Color(0.86f, 0.1f, 0.1f), new Color(0.89f, 0.68f, 0.29f), safe * 2f);
            }
            // Words only when it is worth looking up; each new stage of the storm is announced by a banner.
            if (stormDistanceText != null)
            {
                bool near = safe < 0.5f;
                if (stormDistanceText.enabled != near) stormDistanceText.enabled = near;
                if (near) stormDistanceText.text = gap > 0.05f ? $"STORM  {gap:0} m" : "IN THE STORM";
            }
        }

        private void HandleLevelUp(int level) => HandleStatusBanner($"LEVEL {level}");

        private void HandleBossMilestoneUpdated(bool active, int health, int fullHealth)
        {
            if (bossBarRoot != null)
            {
                if (active && !bossBarRoot.activeSelf) _bossShown = 1f;
                bossBarRoot.SetActive(active);
            }
            if (!active) return;
            _bossTarget = fullHealth > 0 ? Mathf.Clamp01(health / (float)fullHealth) : 0f;
        }

        private void HandleStreakChanged(int streakCount, float multiplier)
        {
            if (streakBadge != null)
            {
                streakBadge.SetActive(streakCount >= 2);
            }
            if (streakText != null && streakCount >= 2)
            {
                streakText.text = $"x{streakCount}";
            }
        }

        private void HandleStatusBanner(string message)
        {
            if (bannerRoot == null || bannerText == null)
            {
                return;
            }

            bannerText.text = message;
            bannerRoot.SetActive(true);
            _bannerTimer = 2.0f;
        }

        private void HandleStatusesChanged(string lines)
        {
            if (statusText != null) statusText.text = lines;
        }

        private void HandleDraftOpened(Draft draft)
        {
            _draft = draft;
            _answerableAt = Time.unscaledTime + DraftLockSeconds;
            draftTitle.text = draft.Title;
            draftNote.text = draft.Note;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                cardButtons[i].gameObject.SetActive(false); // so that each one springs in again
                Place(i, draft.Choices.Count);
                if (i < draft.Choices.Count) Fill(i, draft.Choices[i]);
            }
            Offer(rerollButton, rerollText, draft.Reroll);
            Offer(skipButton, skipText, draft.Skip);
            recordsButton.gameObject.SetActive(draft.Records);
            draftRoot.SetActive(true);
            runGroup.alpha = 0f;
        }

        private void CloseDraft()
        {
            _draft = null;
            if (recordsRoot != null) recordsRoot.SetActive(false);
            draftRoot.SetActive(false);
            runGroup.alpha = 1f;
            runGroup.blocksRaycasts = true;
        }

        // Three cards stand tall; a fourth has them all draw in.
        private void Place(int slot, int count)
        {
            float step = count > 3 ? 0.165f : 0.2f, top = 0.79f - slot * step;
            var rect = (RectTransform)cardButtons[slot].transform;
            rect.anchorMin = new Vector2(rect.anchorMin.x, top - step + 0.022f);
            rect.anchorMax = new Vector2(rect.anchorMax.x, top);
        }

        private void Fill(int slot, Draft.Choice choice)
        {
            cardTags[slot].text = choice.Tag;
            cardTags[slot].color = choice.TagColour;
            cardNames[slot].text = choice.Name;
            cardTexts[slot].text = choice.Text;
            cardIcons[slot].sprite = icons[choice.Icon];
            cardDiscs[slot].color = choice.Colour;
            cardIcons[slot].color = Color.Lerp(choice.Colour, Color.white, 0.55f);
            cardEdges[slot].color = new Color(choice.TagColour.r, choice.TagColour.g, choice.TagColour.b, string.IsNullOrEmpty(choice.Tag) ? 0f : 0.8f);
            for (int pip = 0; pip < MostPips; pip++)
            {
                Image dot = cardPips[slot * MostPips + pip];
                int rank = pip;
                dot.gameObject.SetActive(choice.Rank > 0 && rank < choice.Ranks);
                dot.color = rank < choice.Rank - 1 ? choice.Colour : rank == choice.Rank - 1 ? Color.white : new Color(1f, 1f, 1f, 0.16f);
            }
            cardButtons[slot].gameObject.SetActive(true);
        }

        private static void Offer(Button button, TMP_Text label, string text)
        {
            button.gameObject.SetActive(!string.IsNullOrEmpty(text));
            label.text = text;
        }

        private void Answer(int choice)
        {
            if (_draft == null || Time.unscaledTime < _answerableAt || choice >= _draft.Choices.Count) return;
            CloseDraft();
            UiSounds.Play(choice >= 0 ? UiSound.Card : UiSound.Page);
            EndlessEvents.RaiseDraftAnswered(choice);
        }
    }
}
