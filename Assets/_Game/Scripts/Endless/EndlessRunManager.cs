using ShadowStrike.Core;
using ShadowStrike.Level;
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
        [SerializeField] private Loadout loadout;
        [SerializeField] private EndlessHUDController endlessHud;
        [SerializeField] private Light directionalLight;
        [SerializeField] private AudioClip gateClip;
        [SerializeField] private AudioClip prizeClip;
        [SerializeField] private AudioClip cardsClip;
        [SerializeField] private AudioClip epicClip;
        [SerializeField] private AudioClip warningClip;
        [SerializeField] private AudioClip victoryClip;

        private const float LookSeconds = 1.5f; // how long a zone's light takes to come on
        private const float WarningGap = 0.35f;

        private int _difficultyTier = 1;
        private int _maxDistanceMeters;
        private float _metricsTimer;
        private float _quietUntil;
        private Camera _camera;
        private TopDownCameraFollow _follow;
        private AudioSource _audio;
        private readonly RunStats _stats = new RunStats();

        public EndlessModeConfig Config => config;
        /// <summary>The zone the player is in, counted from 1.</summary>
        public int DifficultyTier => _difficultyTier;
        public int DistanceMeters => _maxDistanceMeters;

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (streamer == null) streamer = FindAnyObjectByType<EndlessWorldStreamer>();
            if (storm == null) storm = FindAnyObjectByType<ShadowStormController>();
            if (progression == null) progression = FindAnyObjectByType<EndlessProgressionController>();
            if (loadout == null) loadout = FindAnyObjectByType<Loadout>();
            if (endlessHud == null) endlessHud = FindAnyObjectByType<EndlessHUDController>();
            if (directionalLight == null) directionalLight = FindAnyObjectByType<Light>();
            _camera = Camera.main;
            _follow = FindAnyObjectByType<TopDownCameraFollow>();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterResettable(this);
                if (streamer != null) GameManager.Instance.RegisterResettable(streamer);
                if (storm != null) GameManager.Instance.RegisterResettable(storm);
                if (progression != null) GameManager.Instance.RegisterResettable(progression);
                if (loadout != null) GameManager.Instance.RegisterResettable(loadout);
                foreach (CombatFeedback feedback in GetComponents<CombatFeedback>()) GameManager.Instance.RegisterResettable(feedback);
                foreach (XpOrbs orbs in GetComponents<XpOrbs>()) GameManager.Instance.RegisterResettable(orbs);
            }
        }

        private void OnEnable()
        {
            EndlessEvents.OnDraftOpened += HandleDraftOpened;
            EndlessEvents.OnDraftAnswered += HandleDraftAnswered;
            EndlessEvents.OnRoomEntered += HandleRoomEntered;
            EndlessEvents.OnGateOpened += HandleGateOpened;
            EndlessEvents.OnPrizeTaken += HandlePrizeTaken;
            GameEvents.OnLevelFailed += HandleLevelFailed;
            EndlessEvents.OnBossWarning += HandleBossWarning;
            EndlessEvents.OnBossBeaten += HandleBossBeaten;
            _stats.Listen(true);
        }

        private void OnDisable()
        {
            EndlessEvents.OnDraftOpened -= HandleDraftOpened;
            EndlessEvents.OnDraftAnswered -= HandleDraftAnswered;
            EndlessEvents.OnRoomEntered -= HandleRoomEntered;
            EndlessEvents.OnGateOpened -= HandleGateOpened;
            EndlessEvents.OnPrizeTaken -= HandlePrizeTaken;
            GameEvents.OnLevelFailed -= HandleLevelFailed;
            EndlessEvents.OnBossWarning -= HandleBossWarning;
            EndlessEvents.OnBossBeaten -= HandleBossBeaten;
            _stats.Listen(false);
            RunModifiers.Active.ResetToNeutral();
        }

        private void Start()
        {
            // Restart resets these through GameManager; the first run has to set them up here.
            loadout?.ResetState();
            progression?.ResetState();
            ResetState();
            storm?.ResetState();
            streamer?.ResetState();
        }

        private void Update()
        {
            if (player == null || streamer == null) return;
            FadeToZone(Time.deltaTime / LookSeconds);
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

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

        // The rooms wear their zone's colours from the start; the light and the dark beyond the walls follow
        // the player in.
        private void FadeToZone(float share)
        {
            EndlessChunkInstance room = streamer.CurrentRoom;
            if (room == null || config.zoneLooks.Length == 0) return;
            ZoneLook look = config.zoneLooks[System.Array.IndexOf(EndlessZones.Themes, room.Theme)];
            if (directionalLight != null) directionalLight.color = Color.Lerp(directionalLight.color, look.light, share);
            if (_camera != null) _camera.backgroundColor = Color.Lerp(_camera.backgroundColor, look.background, share);
        }

        public void ResetState()
        {
            _difficultyTier = 1;
            _maxDistanceMeters = 0;
            _metricsTimer = 0f;
            _stats.Clear();

            RunModifiers.Active.IsEndlessMode = true;

            ApplyTierScaling();

            int kills = progression != null ? progression.TotalKills : 0;
            EndlessEvents.RaiseRunMetricsChanged(0, _difficultyTier, kills);
            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, 0);
        }

        // The world is moved back to the origin here because a boss room is quiet once it is won.
        public void OnMilestoneBossCleared() => streamer?.TryPerformOriginShift(force: false);

        private void HandleRoomEntered(int room)
        {
            int zone = config.ZoneOf(room);
            if (zone == _difficultyTier && room > 0) return;
            _difficultyTier = zone;
            ApplyTierScaling();
            string named = streamer != null && streamer.CurrentRoom != null ? streamer.CurrentRoom.Theme.Name : string.Empty;
            EndlessEvents.RaiseStatusBanner(EndlessZones.IsNightmare(zone) ? $"NIGHTMARE {zone - EndlessZones.Themes.Length}: {named}" : $"ZONE {zone}: {named}");
        }

        private void HandleGateOpened(EndlessChunkInstance room)
        {
            Play(gateClip, 0.7f);
            if (_follow != null) _follow.Shake(0.14f, 0.22f);
            Haptics.Vibrate(40);
        }

        private void HandlePrizeTaken() => Play(prizeClip, 0.6f);

        // One sound for a warning however many shapes it draws.
        private void HandleBossWarning()
        {
            if (Time.time < _quietUntil) return;
            _quietUntil = Time.time + WarningGap;
            Play(warningClip, 0.45f);
        }

        private void HandleBossBeaten()
        {
            Play(victoryClip, 0.8f);
            if (_follow != null) _follow.Shake(0.3f, 0.5f);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) _audio.PlayOneShot(clip, volume);
        }

        private void ApplyTierScaling()
        {
            RunModifiers.Active.GuardPatrolSpeedMultiplier = Mathf.Min(1.4f, 1f + 0.08f * (_difficultyTier - 1));
            RunModifiers.Active.GuardFireIntervalMultiplier = Mathf.Max(0.65f, 1f - 0.07f * (_difficultyTier - 1));
        }

        private void HandleDraftOpened(Draft draft)
        {
            player.ClearInput();
            GameManager.Instance?.SetModalSuspended(true);
            Play(draft.Choices.Exists(c => c.Shines) ? epicClip : cardsClip, 0.6f);
        }

        // The world stays still until nothing more is asked.
        private void HandleDraftAnswered(int choice)
        {
            progression.Answer(choice);
            if (!progression.IsDraftOpen) GameManager.Instance?.SetModalSuspended(false);
        }

        private const int MetresPerCoin = 20, CoinsPerBoss = 15;

        /// <summary>What a run pays, once, when it ends.</summary>
        public static int CoinsFor(int metres, int bosses) => metres / MetresPerCoin + bosses * CoinsPerBoss;

        private void HandleLevelFailed(FailReason reason)
        {
            int kills = progression != null ? progression.TotalKills : 0;
            int bosses = progression != null ? progression.BossesDefeated : 0;
            // Beside the records as they stood, before this run is written into them.
            var text = new System.Text.StringBuilder();
            int coins = CoinsFor(_maxDistanceMeters, bosses);
            Wallet.Add(coins);
            if (_stats.LastHarm != null) text.Append("<color=#FF6B78>Felled by ").Append(_stats.LastHarm).Append("</color>\n\n");
            text.Append(EndlessProgress.Against("DISTANCE", _maxDistanceMeters, EndlessProgress.BestDistance, " m")).Append('\n')
                .Append(EndlessProgress.Against("ZONE", _difficultyTier, EndlessProgress.BestZone, "")).Append('\n')
                .Append(EndlessProgress.Against("KILLS", kills, EndlessProgress.BestKills, "")).Append('\n')
                .Append(EndlessProgress.Against("BOSSES", bosses, EndlessProgress.BestBosses, "")).Append('\n')
                .Append($"<color=#E2AE4A>COINS  +{coins}</color>   you have {Wallet.Balance}\n\n");
            if (loadout != null)
            {
                text.Append("<color=#9FB4D8>YOUR BUILD</color>\n").Append(loadout.Weapon.Name);
                foreach (Card card in loadout.Cards) text.Append(", ").Append(card.Info.Name).Append(card.Info.Ranks > 1 ? $" {card.Rank}" : string.Empty);
                text.Append("\n\n");
            }
            text.Append(_stats.Describe());

            bool isRecord = EndlessProgress.RecordRun(_maxDistanceMeters, kills, bosses, _difficultyTier, loadout != null ? loadout.Weapon : null);
            if (isRecord) Play(epicClip, 0.7f);
            endlessHud?.ShowRunSummary(isRecord ? "NEW RECORD!" : "RUN OVER", text.ToString());
        }
    }
}
