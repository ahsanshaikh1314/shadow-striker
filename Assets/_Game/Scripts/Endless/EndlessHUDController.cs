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

        [Header("Storm Danger Vignette")]
        [SerializeField] private Image stormVignetteImage;

        [Header("Boss Armor Pips")]
        [SerializeField] private GameObject bossPipBarRoot;
        [SerializeField] private Image[] bossPipImages;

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
            if (bossPipBarRoot != null) bossPipBarRoot.SetActive(false);
            if (streakBadge != null) streakBadge.SetActive(false);
            if (summaryRoot != null) summaryRoot.SetActive(false);
        }

        private void OnEnable()
        {
            EndlessEvents.OnXPChanged += HandleXPChanged;
            EndlessEvents.OnRunMetricsChanged += HandleRunMetricsChanged;
            EndlessEvents.OnStormProximityChanged += HandleStormProximityChanged;
            EndlessEvents.OnBossMilestoneUpdated += HandleBossMilestoneUpdated;
            EndlessEvents.OnStreakChanged += HandleStreakChanged;
            EndlessEvents.OnStatusBanner += HandleStatusBanner;
            EndlessEvents.OnBuffChoicesReady += HandleBuffChoicesReady;
            GameEvents.OnLevelStarted += HandleLevelStarted;
        }

        private void OnDisable()
        {
            EndlessEvents.OnXPChanged -= HandleXPChanged;
            EndlessEvents.OnRunMetricsChanged -= HandleRunMetricsChanged;
            EndlessEvents.OnStormProximityChanged -= HandleStormProximityChanged;
            EndlessEvents.OnBossMilestoneUpdated -= HandleBossMilestoneUpdated;
            EndlessEvents.OnStreakChanged -= HandleStreakChanged;
            EndlessEvents.OnStatusBanner -= HandleStatusBanner;
            EndlessEvents.OnBuffChoicesReady -= HandleBuffChoicesReady;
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
        }

        public void ShowRunSummary(int distance, int kills, int bosses, int bestDistance, bool isNewRecord)
        {
            if (summaryRoot == null || summaryText == null)
            {
                return;
            }

            summaryRoot.SetActive(true);
            string recordTag = isNewRecord ? "<color=#F2C94C>NEW RECORD!</color>\n" : string.Empty;
            summaryText.text = $"{recordTag}DISTANCE: {distance}m   |   BEST: {bestDistance}m\nKILLS: {kills}   |   BOSSES: {bosses}";
        }

        private void HandleLevelStarted(int levelNumber)
        {
            if (draftModalRoot != null) draftModalRoot.SetActive(false);
            if (summaryRoot != null) summaryRoot.SetActive(false);
            if (bossPipBarRoot != null) bossPipBarRoot.SetActive(false);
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
            _targetDangerAlpha = Mathf.Clamp01(danger01) * 0.55f;
        }

        private void HandleBossMilestoneUpdated(bool active, int pipsLeft, int maxPips)
        {
            if (bossPipBarRoot != null)
            {
                bossPipBarRoot.SetActive(active);
            }

            if (!active || bossPipImages == null)
            {
                return;
            }

            for (int i = 0; i < bossPipImages.Length; i++)
            {
                if (bossPipImages[i] == null) continue;
                bool showSlot = i < maxPips;
                bossPipImages[i].gameObject.SetActive(showSlot);
                if (showSlot)
                {
                    bossPipImages[i].color = i < pipsLeft
                        ? new Color(0.95f, 0.79f, 0.30f, 1f)
                        : new Color(0.2f, 0.22f, 0.28f, 0.75f);
                }
            }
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

