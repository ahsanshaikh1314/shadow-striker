using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// The fight at the end of a zone: shuts both gates once the player is inside, brings the storm round
    /// as a ring, and opens the way on when the boss falls.
    /// </summary>
    public class BossArenaController : MonoBehaviour
    {
        [SerializeField] private EndlessGate rearGate;
        [SerializeField] private EndlessBossGuard boss;
        [SerializeField] private Transform[] repositionPoints;
        [SerializeField] private Transform center;
        [SerializeField] private float entryZ = 5.5f; // in the room's own coordinates

        private EndlessChunkInstance _room;
        private bool _fightActive;
        private bool _fightCleared;

        private ShadowStormController _storm;
        private EndlessRunManager _runManager;
        private PlayerController _player;

        private void Awake()
        {
            _storm = FindAnyObjectByType<ShadowStormController>();
            _runManager = FindAnyObjectByType<EndlessRunManager>();
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void OnEnable() => GameEvents.OnGuardKilled += HandleGuardKilled;
        private void OnDisable() => GameEvents.OnGuardKilled -= HandleGuardKilled;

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
            if (_room == null || _fightActive || _fightCleared || _player == null
                || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            float z = _player.transform.position.z;
            if (z < _room.StartZ + entryZ || z > _room.EndZ) return;

            _fightActive = true;
            rearGate.Shut(0);
            if (_storm != null) _storm.BeginRing(center.position, _room.StartZ + 1.5f);
            if (boss != null) boss.BeginFight(repositionPoints);
            EndlessEvents.RaiseStatusBanner("STRIKE IT FROM BEHIND");
        }

        private void HandleGuardKilled(bool isBoss)
        {
            if (!_fightActive || !isBoss) return;
            _fightActive = false;
            _fightCleared = true;
            _room.OpenGate();
            if (_storm != null) _storm.EndRing();

            if (_player != null)
            {
                float share = _runManager != null ? _runManager.Config.bossHealFraction : 0.3f;
                _player.Heal(Mathf.RoundToInt(_player.MaxHP * share));
                _player.GetComponent<PlayerAbilities>()?.AddCharge();
            }

            _runManager?.OnMilestoneBossCleared();
        }
    }
}
