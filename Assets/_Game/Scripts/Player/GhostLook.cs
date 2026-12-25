using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>Shows the player as a translucent shadow for as long as nothing can touch or see it.</summary>
    public class GhostLook : MonoBehaviour, IResettable
    {
        [SerializeField] private Material ghostMaterial;

        private Renderer[] _parts;
        private Material[][] _own;
        private Material[][] _ghosts;
        private float _left;

        private void Awake()
        {
            Transform body = GetComponent<PlayerController>().Visual;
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
            if (_left <= 0f && seconds > 0f) Wear(_ghosts);
            _left = Mathf.Max(_left, seconds);
        }

        private void Update()
        {
            if (_left <= 0f) return;
            _left -= Time.deltaTime;
            if (_left <= 0f) Wear(_own);
        }

        private void Wear(Material[][] look)
        {
            for (int i = 0; i < _parts.Length; i++) _parts[i].sharedMaterials = look[i];
        }

        public void ResetState()
        {
            _left = 0f;
            Wear(_own);
        }
    }
}
