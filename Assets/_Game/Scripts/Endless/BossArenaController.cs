using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// The fight at the end of a zone: shuts both gates once the player is inside, brings the storm round
    /// as a ring, names the boss, keeps its health bar, and opens the way on when it falls. A fight may have
    /// more than one boss; it is won when all of them have fallen.
    /// </summary>
    public class BossArenaController : MonoBehaviour
    {
        private const float SlowScale = 0.3f;
        private const float SlowSeconds = 1.1f;

        [SerializeField] private EndlessGate rearGate;
        [SerializeField] private BossGuard[] bosses = new BossGuard[0];
        [SerializeField] private Transform center;
        [SerializeField] private float entryZ = 5.5f; // in the room's own coordinates
        [SerializeField] private string title;
        [SerializeField] private string hint;

        private EndlessChunkInstance _room;
        private bool _fightActive;
        private bool _fightCleared;
        private float _fightSeconds;

        private ShadowStormController _storm;
        private EndlessRunManager _runManager;
        private PlayerController _player;

        public EndlessChunkInstance Room => _room;
        public string Title => title;
        public bool Nightmare => _room != null && EndlessZones.IsNightmare(_room.Zone);

        private void Awake()
        {
            _storm = FindAnyObjectByType<ShadowStormController>();
            _runManager = FindAnyObjectByType<EndlessRunManager>();
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
            GameEvents.OnGuardDamaged += HandleGuardDamaged;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
            GameEvents.OnGuardDamaged -= HandleGuardDamaged;
        }

        public void ResetForArena(EndlessChunkInstance room)
        {
            _room = room;
            _fightActive = false;
            _fightCleared = false;
            rearGate.Shut(0);
            rearGate.Open(burst: false);
            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, 0);
        }

        private void Update()
        {
            if (_fightActive && (GameManager.Instance == null || GameManager.Instance.IsInputActive)) _fightSeconds += Time.deltaTime;
            if (_room == null || _fightActive || _fightCleared || _player == null
                || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            float z = _player.transform.position.z;
            if (z < _room.StartZ + entryZ || z > _room.EndZ) return;

            _fightActive = true;
            _fightSeconds = 0f;
            rearGate.Shut(0);
            if (_storm != null) _storm.BeginRing(center.position, _room.StartZ + 1.5f);
            foreach (BossGuard boss in bosses) boss.BeginFight(this);
            EndlessEvents.RaiseBossIntro(title, hint);
            ShowHealth();
        }

        private void HandleGuardDamaged(GuardBase guard, int damage, bool ambush)
        {
            if (_fightActive && System.Array.IndexOf(bosses, guard) >= 0) ShowHealth();
        }

        private void ShowHealth()
        {
            int left = 0, full = 0;
            foreach (BossGuard boss in bosses)
            {
                left += boss.HitsLeft;
                full += boss.FullHealth;
            }
            EndlessEvents.RaiseBossMilestoneUpdated(left > 0, left, full);
        }

        private void HandleGuardKilled(bool isBoss)
        {
            if (!_fightActive || !isBoss) return;
            foreach (BossGuard boss in bosses) if (boss.CurrentState != GuardState.Dead) return;

            _fightActive = false;
            _fightCleared = true;
            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, 0);
            _room.OpenGate();
            if (_storm != null) _storm.EndRing();
            FindAnyObjectByType<GameFeel>()?.SlowMotion(SlowScale, SlowSeconds);

            if (_player != null)
            {
                float share = _runManager != null ? _runManager.Config.bossHealFraction : 0.3f;
                _player.Heal(Mathf.RoundToInt(_player.MaxHP * share));
                _player.GetComponent<PlayerAbilities>()?.AddCharge();
            }

            EndlessEvents.RaiseBossBeaten();
            if (EndlessProgress.RecordBoss(title, _fightSeconds)) EndlessEvents.RaiseStatusBanner($"{title}: {_fightSeconds:0.0} s, YOUR FASTEST");
            _runManager?.OnMilestoneBossCleared();
        }
    }
}
