using System.Collections.Generic;
using ShadowStrike.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.Endless
{
    public class EndlessHUDController : MonoBehaviour
    {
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
        [SerializeField] private TMP_Text stormStageText;

        [Header("Boss Health")]
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private Image bossFill;
        [SerializeField] private TMP_Text bossText;

        [Header("The way on")]
        [SerializeField] private GameObject objectiveRoot;
        [SerializeField] private Image objectiveBack;
        [SerializeField] private TMP_Text objectiveText;
        [Tooltip("Points at an open gate that is off the screen.")]
        [SerializeField] private RectTransform exitArrow;

        [Header("Status Banner")]
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private TMP_Text bannerText;

        [Header("Buff Draft Modal")]
        [SerializeField] private GameObject draftModalRoot;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardAccentBars;
        [SerializeField] private TMP_Text[] cardRarityTexts;
        [SerializeField] private TMP_Text[] cardTitleTexts;
        [SerializeField] private TMP_Text[] cardDescTexts;
        [SerializeField] private TMP_Text[] cardStackTexts;

        [Header("Run Summary")]
        [SerializeField] private GameObject summaryRoot;
        [SerializeField] private TMP_Text summaryText;

        private readonly EndlessBuffDefinition[] _currentChoices = new EndlessBuffDefinition[3];
        private EndlessProgressionController _progression;
        private float _bannerTimer;
        private float _targetDangerAlpha;
        private float _bossShown = 1f;
        private float _bossTarget = 1f;
        private Transform _openGate;
        private Camera _camera;

        private void Awake()
        {
            _progression = FindAnyObjectByType<EndlessProgressionController>();

            for (int i = 0; i < cardButtons.Length; i++)
            {
                int index = i;
                if (cardButtons[i] != null)
                {
                    cardButtons[i].onClick.AddListener(() => SelectCard(index));
                }
            }

            if (draftModalRoot != null) draftModalRoot.SetActive(false);
            if (bannerRoot != null) bannerRoot.SetActive(false);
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
            EndlessEvents.OnBuffChoicesReady += HandleBuffChoicesReady;
            EndlessEvents.OnObjectiveChanged += HandleObjectiveChanged;
            GameEvents.OnLevelStarted += HandleLevelStarted;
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
            EndlessEvents.OnBuffChoicesReady -= HandleBuffChoicesReady;
            EndlessEvents.OnObjectiveChanged -= HandleObjectiveChanged;
            GameEvents.OnLevelStarted -= HandleLevelStarted;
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
        }

        private void HandleObjectiveChanged(string text, Transform openGate)
        {
            _openGate = openGate;
            if (objectiveRoot == null || objectiveText == null) return;
            objectiveRoot.SetActive(text.Length > 0);
            objectiveText.text = text;
            if (objectiveBack != null) objectiveBack.color = openGate != null ? new Color(0.13f, 0.48f, 0.45f, 0.92f) : new Color(0.42f, 0.13f, 0.18f, 0.92f);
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

        public void ShowRunSummary(int distance, int kills, int bosses, int bestDistance, bool isNewRecord)
        {
            if (summaryRoot == null || summaryText == null)
            {
                return;
            }

            summaryRoot.SetActive(true);
            if (objectiveRoot != null) objectiveRoot.SetActive(false);
            _openGate = null;
            string recordTag = isNewRecord ? "<color=#F2C94C>NEW RECORD!</color>\n" : string.Empty;
            summaryText.text = $"{recordTag}DISTANCE: {distance}m   |   BEST: {bestDistance}m\nKILLS: {kills}   |   BOSSES: {bosses}";
        }

        private void HandleLevelStarted(int levelNumber)
        {
            if (draftModalRoot != null) draftModalRoot.SetActive(false);
            if (summaryRoot != null) summaryRoot.SetActive(false);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (bannerRoot != null) bannerRoot.SetActive(false);
        }

        private void HandleXPChanged(int xp, int xpToNext, int runLevel)
        {
            if (levelText != null) levelText.text = $"LV {runLevel}";
            if (xpFillImage != null) xpFillImage.fillAmount = xpToNext > 0 ? Mathf.Clamp01((float)xp / xpToNext) : 0f;
        }

        private void HandleRunMetricsChanged(int distanceMeters, int tier, int kills)
        {
            if (distanceText != null) distanceText.text = $"{distanceMeters}m";
            if (tierText != null) tierText.text = $"ZONE {tier}";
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
                    ? Color.Lerp(new Color(0.96f, 0.77f, 0.26f), new Color(0.22f, 0.70f, 0.67f), (safe - 0.5f) * 2f)
                    : Color.Lerp(new Color(0.90f, 0.22f, 0.31f), new Color(0.96f, 0.77f, 0.26f), safe * 2f);
            }
            if (stormDistanceText != null) stormDistanceText.text = gap > 0.05f ? $"STORM {gap:0} m" : "IN THE STORM!";
            if (stormStageText != null)
            {
                string now = ShadowStormController.StageNames[(int)stage];
                stormStageText.text = secondsToNext > 0f ? $"{now}  {Mathf.CeilToInt(secondsToNext)}" : now;
            }
        }

        private void HandleLevelUp(int level) => HandleStatusBanner($"LEVEL {level}!");

        private void HandleBossMilestoneUpdated(bool active, int health, int fullHealth)
        {
            if (bossBarRoot != null)
            {
                if (active && !bossBarRoot.activeSelf) _bossShown = 1f;
                bossBarRoot.SetActive(active);
            }
            if (!active) return;
            _bossTarget = fullHealth > 0 ? Mathf.Clamp01(health / (float)fullHealth) : 0f;
            if (bossText != null) bossText.text = $"{health} / {fullHealth}";
        }

        private void HandleStreakChanged(int streakCount, float multiplier)
        {
            if (streakBadge != null)
            {
                streakBadge.SetActive(streakCount >= 2);
            }
            if (streakText != null && streakCount >= 2)
            {
                streakText.text = $"{streakCount}x STREAK ({multiplier:0.0}x)";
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

        private void HandleBuffChoicesReady(IReadOnlyList<EndlessBuffDefinition> choices)
        {
            if (draftModalRoot == null)
            {
                return;
            }

            for (int i = 0; i < cardButtons.Length; i++)
            {
                bool valid = choices != null && i < choices.Count && choices[i] != null;
                _currentChoices[i] = valid ? choices[i] : null;
                if (cardButtons[i] != null)
                {
                    cardButtons[i].gameObject.SetActive(valid);
                }

                if (!valid) continue;

                EndlessBuffDefinition def = choices[i];
                if (cardAccentBars != null && i < cardAccentBars.Length && cardAccentBars[i] != null)
                {
                    cardAccentBars[i].color = def.cardAccentColor;
                }
                if (cardRarityTexts != null && i < cardRarityTexts.Length && cardRarityTexts[i] != null)
                {
                    cardRarityTexts[i].text = def.rarity.ToString().ToUpperInvariant();
                    cardRarityTexts[i].color = def.cardAccentColor;
                }
                if (cardTitleTexts != null && i < cardTitleTexts.Length && cardTitleTexts[i] != null)
                {
                    cardTitleTexts[i].text = def.displayName;
                }
                if (cardDescTexts != null && i < cardDescTexts.Length && cardDescTexts[i] != null)
                {
                    cardDescTexts[i].text = def.description;
                }
                if (cardStackTexts != null && i < cardStackTexts.Length && cardStackTexts[i] != null)
                {
                    int current = _progression != null ? _progression.GetBuffStacks(def) : 0;
                    cardStackTexts[i].text = $"RANK {current}/{def.maxStacks}";
                }
            }

            draftModalRoot.SetActive(true);
        }

        private void SelectCard(int index)
        {
            if (index < 0 || index >= _currentChoices.Length || _currentChoices[index] == null)
            {
                return;
            }

            if (draftModalRoot != null)
            {
                draftModalRoot.SetActive(false);
            }

            EndlessEvents.RaiseBuffSelected(_currentChoices[index]);
        }
    }
}

