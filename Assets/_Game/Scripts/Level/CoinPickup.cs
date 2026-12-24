using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Coins on the floor. They only count if the level is then cleared, and each one pays once ever,
    /// so restarting cannot farm them.
    /// </summary>
    public class CoinPickup : MonoBehaviour, IResettable
    {
        public const int Value = 5;
        private const float PickupRadius = 0.8f;

        [SerializeField] private int index;
        [SerializeField] private GameObject visual;

        private PlayerController _player;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            ResetState();
        }

        private void Update()
        {
            if (!visual.activeSelf || _player == null || _player.IsDead
                || GameManager.Instance == null || !GameManager.Instance.IsInputActive)
            {
                return;
            }

            visual.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= PickupRadius * PickupRadius)
            {
                GameManager.Instance.CollectPickup(index);
                visual.SetActive(false);
                CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(1f, 0.85f, 0.3f, 1f), 4, 0.25f);
            }
        }

        public void ResetState()
        {
            int level = GameManager.Instance != null ? GameManager.Instance.CurrentLevelNumber : 0;
            visual.SetActive((LevelProgress.GetPickups(level) & (1 << index)) == 0);
        }
    }
}
