using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Fills a doorway until the player arrives holding the matching key. While shut it blocks
    /// movement, sight, bullets and guard paths like any wall.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LockedDoor : MonoBehaviour, IResettable
    {
        private const float OpenDistance = 1.2f;

        [SerializeField] private string colour = "red";

        private Collider _collider;
        private Renderer _renderer;
        private PlayerController _player;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _renderer = GetComponent<Renderer>();
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (!_collider.enabled || _player == null || !KeyRing.Has(colour))
            {
                return;
            }

            Vector3 position = _player.transform.position;
            Vector3 nearest = _collider.ClosestPoint(position + Vector3.up * 0.5f);
            nearest.y = position.y;
            if ((nearest - position).sqrMagnitude <= OpenDistance * OpenDistance)
            {
                SetShut(false);
                CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(1f, 0.85f, 0.3f, 1f), 8, 0.6f);
            }
        }

        public void ResetState() => SetShut(true);

        private void SetShut(bool shut)
        {
            _collider.enabled = shut;
            _renderer.enabled = shut;
            Physics.SyncTransforms();
            NavGrid grid = NavGrid.At(transform.position);
            if (grid != null)
            {
                grid.Rebuild();
            }
        }
    }
}
