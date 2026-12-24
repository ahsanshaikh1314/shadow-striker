using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>A key lying on the floor. Walking over it opens the door of the same colour.</summary>
    public class KeyPickup : MonoBehaviour, IResettable
    {
        private const float PickupRadius = 0.9f;

        [SerializeField] private string colour = "red";
        [SerializeField] private GameObject visual;

        private PlayerController _player;

        private void Awake()
        {
            KeyRing.Remove(colour); // a key held in an earlier level does not carry over
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (!visual.activeSelf || _player == null || _player.IsDead
                || (GameManager.Instance != null && !GameManager.Instance.IsInputActive))
            {
                return;
            }

            visual.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= PickupRadius * PickupRadius)
            {
                KeyRing.Add(colour);
                visual.SetActive(false);
                CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(1f, 0.85f, 0.3f, 1f), 6, 0.35f);
            }
        }

        public void ResetState()
        {
            KeyRing.Remove(colour);
            visual.SetActive(true);
        }
    }
}
