using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class EndlessRunManager : MonoBehaviour, IResettable
    {
        [SerializeField] private EndlessModeConfig config;
        [SerializeField] private PlayerController player;
        [SerializeField] private EndlessWorldStreamer streamer;
        [SerializeField] private ShadowStormController storm;
        [SerializeField] private EndlessProgressionController progression;
        [SerializeField] private EndlessSpecialEffects specialEffects;
        [SerializeField] private EndlessHUDController endlessHud;
        [SerializeField] private Light directionalLight;

        private int _difficultyTier = 1;
        private int _maxDistanceMeters;
        private float _metricsTimer;

        public EndlessModeConfig Config => config;
        public int DifficultyTier => _difficultyTier;
        public int DistanceMeters => _maxDistanceMeters;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (streamer == null) streamer = FindAnyObjectByType<EndlessWorldStreamer>();
            if (storm == null) storm = FindAnyObjectByType<ShadowStormController>();
            if (progression == null) progression = FindAnyObjectByType<EndlessProgressionController>();
            if (specialEffects == null) specialEffects = FindAnyObjectByType<EndlessSpecialEffects>();
            if (endlessHud == null) endlessHud = FindAnyObjectByType<EndlessHUDController>();
            if (directionalLight == null) directionalLight = FindAnyObjectByType<Light>();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterResettable(this);
                if (streamer != null) GameManager.Instance.RegisterResettable(streamer);
                if (storm != null) GameManager.Instance.RegisterResettable(storm);
                if (progression != null) GameManager.Instance.RegisterResettable(progression);
                if (specialEffects != null) GameManager.Instance.RegisterResettable(specialEffects);
            }
        }

        private void OnEnable()
        {
            EndlessEvents.OnBuffChoicesReady += HandleBuffChoicesReady;
            EndlessEvents.OnBuffSelected += HandleBuffSelected;
            GameEvents.OnLevelFailed += HandleLevelFailed;
        }

        private void OnDisable()
        {
            EndlessEvents.OnBuffChoicesReady -= HandleBuffChoicesReady;
            EndlessEvents.OnBuffSelected -= HandleBuffSelected;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
            RunModifiers.Active.ResetToNeutral();
        }

        private void Start()
        {
            // Restart resets these through GameManager; the first run has to set them up here.
            progression?.ResetState();
            ResetState();
            storm?.ResetState();
            specialEffects?.ResetState();
            streamer?.ResetState();
        }

        private void Update()
        {
            if (player == null || streamer == null)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive)
            {
                return;
            }

            int currentDist = Mathf.Max(0, Mathf.FloorToInt(player.transform.position.z + streamer.TotalOriginShiftZ - 2f));
            if (currentDist > _maxDistanceMeters)
            {
                _maxDistanceMeters = currentDist;
            }

            _metricsTimer -= Time.deltaTime;
            if (_metricsTimer <= 0f)
            {
                _metricsTimer = 0.1f;
                int kills = progression != null ? progression.TotalKills : 0;
                EndlessEvents.RaiseRunMetricsChanged(_maxDistanceMeters, _difficultyTier, kills);
            }
        }

        public void ResetState()
        {
            _difficultyTier = 1;
            _maxDistanceMeters = 0;
            _metricsTimer = 0f;

            RunModifiers.Active.IsEndlessMode = true;
            RunModifiers.Active.NonLethalSentinelAlert = true;
            RunModifiers.Active.LaserDamageInsteadOfInstantFail = true;

            ApplyTierScaling();

            int kills = progression != null ? progression.TotalKills : 0;
            EndlessEvents.RaiseRunMetricsChanged(0, _difficultyTier, kills);
            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, 0);
        }

        public void OnMilestoneBossCleared()
        {
            _difficultyTier++;
            ApplyTierScaling();
            streamer?.SetTier(_difficultyTier);
            storm?.SetTier(_difficultyTier);
            streamer?.TryPerformOriginShift(force: false);

            EndlessEvents.RaiseStatusBanner($"ZONE {_difficultyTier} REACHED");
        }

        private void ApplyTierScaling()
        {
            RunModifiers.Active.GuardPatrolSpeedMultiplier = Mathf.Min(1.4f, 1f + 0.08f * (_difficultyTier - 1));
            RunModifiers.Active.GuardFireIntervalMultiplier = Mathf.Max(0.65f, 1f - 0.07f * (_difficultyTier - 1));

            if (directionalLight != null)
            {
                if (_difficultyTier == 1)
                {
                    directionalLight.color = new Color(1f, 0.97f, 0.92f, 1f);
                }
                else if (_difficultyTier == 2)
                {
                    directionalLight.color = new Color(0.82f, 0.96f, 0.95f, 1f);
                }
                else if (_difficultyTier == 3)
                {
                    directionalLight.color = new Color(1f, 0.88f, 0.72f, 1f);
                }
                else
                {
                    directionalLight.color = new Color(1f, 0.74f, 0.74f, 1f);
                }
            }
        }

        private void HandleBuffChoicesReady(System.Collections.Generic.IReadOnlyList<EndlessBuffDefinition> choices)
        {
            player?.ClearInput();
            GameManager.Instance?.SetModalSuspended(true);
        }

        private void HandleBuffSelected(EndlessBuffDefinition buff)
        {
            progression?.ApplySelectedBuff(buff);
            if (progression == null || !progression.HasPendingDraft)
            {
                GameManager.Instance?.SetModalSuspended(false);
            }
        }

        private void HandleLevelFailed(FailReason reason)
        {
            int kills = progression != null ? progression.TotalKills : 0;
            int bosses = progression != null ? progression.BossesDefeated : 0;
            bool isRecord = EndlessProgress.RecordRun(_maxDistanceMeters, kills, bosses);
            endlessHud?.ShowRunSummary(_maxDistanceMeters, kills, bosses, EndlessProgress.BestDistance, isRecord);
        }
    }
}

