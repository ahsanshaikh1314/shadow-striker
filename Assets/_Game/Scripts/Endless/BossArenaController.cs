using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    public class BossArenaController : MonoBehaviour
    {
        [SerializeField] private GameObject rearBarrier;
        [SerializeField] private GameObject exitBarrier;
        [SerializeField] private EndlessBossGuard boss;
        [SerializeField] private Transform[] repositionPoints;

        private EndlessChunkInstance _chunk;
        private int _milestoneIndex = 1;
        private bool _fightActive;
        private bool _fightCleared;

        private ShadowStormController _storm;
        private EndlessRunManager _runManager;
        private PlayerController _player;
        private EndlessModeConfig _config;

        private void Awake()
        {
            _storm = FindAnyObjectByType<ShadowStormController>();
            _runManager = FindAnyObjectByType<EndlessRunManager>();
            _player = FindAnyObjectByType<PlayerController>();
            if (_runManager != null)
            {
                _config = _runManager.Config;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnGuardKilled += HandleGuardKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnGuardKilled -= HandleGuardKilled;
        }

        public void ResetForArena(EndlessChunkInstance chunk, int milestoneIndex)
        {
            _chunk = chunk;
            _milestoneIndex = Mathf.Max(1, milestoneIndex);
            _fightActive = false;
            _fightCleared = false;

            if (rearBarrier != null) rearBarrier.SetActive(false);
            if (exitBarrier != null) exitBarrier.SetActive(true);
            EndlessEvents.RaiseBossMilestoneUpdated(false, 0, 0);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fightActive || _fightCleared || !other.CompareTag(GameTagsAndLayers.TagPlayer))
            {
                return;
            }

            _fightActive = true;
            if (rearBarrier != null) rearBarrier.SetActive(true);
            if (exitBarrier != null) exitBarrier.SetActive(true);

            if (_storm != null && _chunk != null)
            {
                _storm.SetBossPause(true, _chunk.StartZ + 1.5f);
            }

            if (boss != null)
            {
                boss.ConfigureForMilestone(_milestoneIndex, repositionPoints);
            }

            EndlessEvents.RaiseStatusBanner("MILESTONE BOSS — BREAK ARMOR FROM BEHIND");
        }

        private void HandleGuardKilled(bool isBoss)
        {
            if (!_fightActive || !isBoss)
            {
                return;
            }

            _fightActive = false;
            _fightCleared = true;

            if (exitBarrier != null) exitBarrier.SetActive(false);
            if (_storm != null)
            {
                float postStall = _config != null ? _config.stormPostBossStallSeconds : 5.0f;
                _storm.SetBossPause(false, 0f);
                _storm.ApplyStall(postStall);
            }

            if (_player != null)
            {
                _player.Heal(25);
                _player.GetComponent<PlayerAbilities>()?.AddCharge();
            }

            _runManager?.OnMilestoneBossCleared();
        }
    }
}

