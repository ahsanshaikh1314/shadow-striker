using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Shows the player as a clear shimmer for as long as nothing can touch or see it: hidden in steam, slipping
    /// through a dash, or vanished.
    /// </summary>
    public class GhostLook : MonoBehaviour, IResettable
    {
        [SerializeField] private Material ghostMaterial;

        private Renderer[] _parts;
        private Material[][] _own;
        private Material[][] _ghosts;
        private PlayerController _player;
        private float _left;
        private bool _worn;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            Transform body = _player.Visual;
            _parts = body != null ? body.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            _own = new Material[_parts.Length][];
            _ghosts = new Material[_parts.Length][];
            for (int i = 0; i < _parts.Length; i++)
            {
                _own[i] = _parts[i].sharedMaterials;
                _ghosts[i] = new Material[_own[i].Length];
                for (int k = 0; k < _ghosts[i].Length; k++) _ghosts[i][k] = ghostMaterial;
            }
        }

        private void Start() => GameManager.Instance?.RegisterResettable(this);

        public void Show(float seconds)
        {
            _left = Mathf.Max(_left, seconds);
            Refresh();
        }

        private void Update()
        {
            if (_left > 0f) _left -= Time.deltaTime;
            Refresh();
        }

        private void Refresh()
        {
            bool unseen = _left > 0f || _player.IsHidden;
            if (unseen == _worn) return;
            _worn = unseen;
            Wear(unseen ? _ghosts : _own);
        }

        private void Wear(Material[][] look)
        {
            for (int i = 0; i < _parts.Length; i++) _parts[i].sharedMaterials = look[i];
        }

        public void ResetState()
        {
            _left = 0f;
            _worn = false;
            Wear(_own);
        }
    }
}
