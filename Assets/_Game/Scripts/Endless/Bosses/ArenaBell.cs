using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>A bell the player strikes by walking up to it. It rings on for a while, then falls quiet.</summary>
    public class ArenaBell : MonoBehaviour
    {
        private const float Reach = 1.7f;

        [SerializeField] private Renderer body;
        [SerializeField] private Material quietMaterial;
        [SerializeField] private Material ringingMaterial;
        [SerializeField] private AudioClip clip;

        private PlayerController _player;
        private float _left;

        /// <summary>Set while the fight is on; a bell struck outside it does nothing.</summary>
        public bool Listening { get; set; }
        public bool IsRinging => _left > 0f;
        /// <summary>How long it rings once struck.</summary>
        public float Lasts { get; set; } = 24f;

        public void Quieten()
        {
            _left = 0f;
            body.sharedMaterial = quietMaterial;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;
            if (_left > 0f)
            {
                _left -= Time.deltaTime;
                if (_left <= 0f) Quieten();
                return;
            }
            if (!Listening) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null || _player.IsDead) return;
            Vector3 offset = _player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > Reach * Reach) return;

            _left = Lasts;
            body.sharedMaterial = ringingMaterial;
            _player.PlayKillStrike(transform.position);
            CharacterVfxHelper.SpawnSmokePuff(transform.position + Vector3.up, new Color(1f, 0.85f, 0.35f, 1f), 10, 0.8f);
            if (clip != null) AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : transform.position, 0.6f);
        }
    }
}
