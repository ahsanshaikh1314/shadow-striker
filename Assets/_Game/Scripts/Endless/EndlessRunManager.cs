using ShadowStrike.Core;
using ShadowStrike.Level;
using ShadowStrike.Player;
using ShadowStrike.UI;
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
        private static readonly Color NightmareLight = new Color(1f, 0.42f, 0.4f), NightmareDark = new Color(0.16f, 0.01f, 0.03f);
        private const float SettleSeconds = 1.5f; // for a room's pay or prize to land before it is saved

        private RunSave _saved;       // what taking the run up again would bring back
        private RunSave _resuming;    // still to be given to the player
        private float _settle;
        private bool _roomSpent;      // its prize is taken or its boss beaten, so a resume starts at the next
        private bool _started;
        private int _resumedZone;     // the zone a run was taken up in, already counted when first reached
        private bool _resetting;      // the run's parts are being set up afresh, one after another
        private bool _hard;           // strikes only from behind; fixed for the whole run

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
            GameEvents.OnLeaving += Leave;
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
            GameEvents.OnLeaving -= Leave;
            _stats.Listen(false);
            RunModifiers.Active.ResetToNeutral();
        }

        private void Start()
        {
            RunSave save = RunSave.Resume ? RunSave.Load() : null;
            RunSave.Resume = false;
            _hard = save != null ? save.hard : Preferences.HardMode;

            // Restart resets these through GameManager; the first run has to set them up here.
            loadout?.ResetState();
            progression?.ResetState();
            ResetState();
            storm?.ResetState();
            streamer?.ResetState();
            if (save != null) TakeUp(save);
            _started = true;

            if (HUDController.Current != null) HUDController.Current.NamePauseMenu("SAVE AND QUIT");
        }

        // ------------------------------------------------------------------------------------ putting a run by

        private void TakeUp(RunSave save)
        {
            loadout.Restore(save);
            progression.Restore(save);
            storm.Restore(save);
            _maxDistanceMeters = save.distance;
            if (!streamer.Resume(save))
            {
                RunSave.Clear();
                return;
            }
            _resumedZone = save.zone;
            _resuming = _saved = save; // health, supers and the spot wait for the player's own setting up, which undoes them
        }

        private bool CanSave => _started && !_resetting && _resuming == null && player != null && !player.IsDead && progression.HasChosenWeapon
            && GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Failed;

        // Everything as it stands, to be taken up at the door of this room, or of the next once this one is spent.
        private void Checkpoint()
        {
            if (!CanSave) return;
            var save = new RunSave();
            if (!streamer.Describe(streamer.CurrentRoomIndex + (_roomSpent ? 1 : 0), save)) return;
            save.hard = _hard;
            save.distance = _maxDistanceMeters;
            save.zone = config.ZoneOf(streamer.CurrentRoomIndex);
            save.health = player.CurrentHP;
            save.maxHealth = player.MaxHP;
            PlayerAbilities abilities = player.GetComponent<PlayerAbilities>();
            save.charges = abilities != null ? abilities.Charges : 0;
            save.meter = abilities != null ? abilities.Meter : 0;
            loadout.Store(save);
            progression.Store(save);
            storm.Store(save);
            save.Write();
            _saved = save;
        }

        // The player is going. The room starts over when they come back, so its guards' pay is not kept, but
        // neither is any health they have lost in it.
        private void Leave()
        {
            if (_saved == null || !CanSave) return;
            _saved.health = Mathf.Min(_saved.health, player.CurrentHP);
            _saved.Write();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Leave();
        }

        private void OnApplicationQuit() => Leave();

        private void Update()
        {
            if (player == null || streamer == null) return;
            _resetting = false;
            if (_resuming != null)
            {
                streamer.StandAtDoor(_resuming);
                player.RestoreHealth(_resuming.health, _resuming.maxHealth);
                player.GetComponent<PlayerAbilities>()?.Restore(_resuming.charges, _resuming.meter);
                _resuming = null;
            }
            // Unscaled, so that the save is made even while cards are on the table.
            if (_settle > 0f && (_settle -= Time.unscaledDeltaTime) <= 0f) Checkpoint();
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
            // Each rank of Nightmare bleeds a little more red into the light and the dark.
            float red = Mathf.Min(0.85f, 0.4f * EndlessZones.NightmareRank(room.Zone));
            if (directionalLight != null) directionalLight.color = Color.Lerp(directionalLight.color, Color.Lerp(look.light, NightmareLight, red), share);
            if (_camera != null) _camera.backgroundColor = Color.Lerp(_camera.backgroundColor, Color.Lerp(look.background, NightmareDark, red), share);
        }

        public void ResetState()
        {
            _resetting = true; // until every part has had its turn, what they hold belongs to two runs
            // Starting over gives up the run that was put by.
            if (_started)
            {
                RunSave.Clear();
                _saved = _resuming = null;
            }
            _settle = 0f;
            _roomSpent = false;
            _resumedZone = 0;
            _difficultyTier = 1;
            _maxDistanceMeters = 0;
            _metricsTimer = 0f;
            _stats.Clear();

            RunModifiers.Active.IsEndlessMode = true;
            RunModifiers.Active.AnySide = !_hard;

            ApplyTierScaling();

            int kills = progression != null ? progression.TotalKills : 0;
            EndlessEvents.RaiseRunMetricsChanged(0, _difficultyTier, kills);
            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, 0);
        }

        // The world is moved back to the origin here because a boss room is quiet once it is won.
        public void OnMilestoneBossCleared() => streamer?.TryPerformOriginShift(force: false);

        private void HandleRoomEntered(int room)
        {
            _roomSpent = false;
            _settle = SettleSeconds;
            Checkpoint(); // at once, and again when the room's pay has landed
            int zone = config.ZoneOf(room);
            if (zone == _difficultyTier && room > 0) return;
            _difficultyTier = zone;
            ApplyTierScaling();
            string named = streamer != null && streamer.CurrentRoom != null ? streamer.CurrentRoom.Theme.Name : string.Empty;
            int rank = EndlessZones.NightmareRank(zone);
            if (rank == 0)
            {
                EndlessEvents.RaiseStatusBanner($"ZONE {zone}: {named}");
                return;
            }
            // A screen of its own announces each rank, and the records count the visit.
            if (zone != _resumedZone) EndlessProgress.RecordNightmare(rank);
            Play(epicClip, 0.8f);
            player.ClearInput();
            EndlessEvents.RaiseNightmare(rank);
        }

        private void HandleGateOpened(EndlessChunkInstance room)
        {
            Play(gateClip, 0.7f);
            if (_follow != null) _follow.Shake(0.14f, 0.22f);
            Haptics.Vibrate(40);
        }

        private void HandlePrizeTaken()
        {
            _roomSpent = true;
            _settle = SettleSeconds;
            Play(prizeClip, 0.6f);
        }

        // One sound for a warning however many shapes it draws.
        private void HandleBossWarning()
        {
            if (Time.time < _quietUntil) return;
            _quietUntil = Time.time + WarningGap;
            Play(warningClip, 0.45f);
        }

        private void HandleBossBeaten()
        {
            EndlessProgress.RecordNightmareBoss(EndlessZones.NightmareRank(_difficultyTier));
            _roomSpent = true;
            _settle = SettleSeconds;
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

            // Nightmare: fuller volleys, faster shots, quicker aim, and dashes that come in chains.
            int rank = EndlessZones.NightmareRank(_difficultyTier);
            RunModifiers.Active.ExtraShots = Mathf.Min(2, rank);
            RunModifiers.Active.ExtraBombs = Mathf.Clamp(rank - 1, 0, 2);
            RunModifiers.Active.ExtraLunges = rank >= 4 ? 2 : rank >= 2 ? 1 : 0;
            RunModifiers.Active.ProjectileSpeedMultiplier = 1f + Mathf.Min(0.45f, 0.12f * rank);
            RunModifiers.Active.WindUpMultiplier = Mathf.Max(0.65f, 1f - 0.1f * rank);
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
            if (progression.IsDraftOpen) return;
            GameManager.Instance?.SetModalSuspended(false);
            Checkpoint();
        }

        private const int MetresPerCoin = 20, CoinsPerBoss = 15;

        /// <summary>What a run pays, once, when it ends.</summary>
        public static int CoinsFor(int metres, int bosses) => metres / MetresPerCoin + bosses * CoinsPerBoss;

        private void HandleLevelFailed(FailReason reason)
        {
            RunSave.Clear();
            _saved = null;
            int kills = progression != null ? progression.TotalKills : 0;
            int bosses = progression != null ? progression.BossesDefeated : 0;
            int coins = CoinsFor(_maxDistanceMeters, bosses);
            Wallet.Add(coins);
            // Beside the records as they stood, before this run is written into them.
            var result = new RunResult
            {
                Distance = _maxDistanceMeters, BestDistance = EndlessProgress.BestDistance, Zone = _difficultyTier, Kills = kills, Bosses = bosses, Coins = coins,
                BestZone = _difficultyTier > EndlessProgress.BestZone, BestKills = kills > EndlessProgress.BestKills, BestBosses = bosses > EndlessProgress.BestBosses,
                Felled = _stats.LastHarm, Hard = _hard
            };
            if (_hard) EndlessProgress.RecordHard(_maxDistanceMeters);

            bool isRecord = EndlessProgress.RecordRun(_maxDistanceMeters, kills, bosses, _difficultyTier, loadout != null ? loadout.Weapon : null);
            if (isRecord) Play(epicClip, 0.7f);
            endlessHud?.ShowRunSummary(result);
        }
    }
}
