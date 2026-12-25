using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A glowing barrier across a gateway. Its lanterns show how many guards have still to fall, and it
    /// blocks movement, sight and bullets until it bursts.
    /// </summary>
    public class EndlessGate : MonoBehaviour
    {
        private const float BurstSeconds = 0.35f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform barrier;
        [SerializeField] private Renderer[] lamps = new Renderer[0];
        [SerializeField] private Material litMaterial;
        [SerializeField] private Material spentMaterial;

        private Collider _collider;
        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private Color _glow;
        private float _height;
        private float _burst;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _collider = barrier.GetComponent<Collider>();
            _renderer = barrier.GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _glow = _renderer.sharedMaterial.GetColor(BaseColor);
            _height = barrier.localScale.y;
        }

        /// <summary>Closes it, with one lantern for each guard still to fall.</summary>
        public void Shut(int owed)
        {
            IsOpen = false;
            _burst = 0f;
            _collider.enabled = true;
            _renderer.enabled = true;
            SetHeight(1f, 0f);
            for (int i = 0; i < lamps.Length; i++) lamps[i].gameObject.SetActive(i < owed);
            ShowOwed(owed);
        }

        public void ShowOwed(int owed)
        {
            for (int i = 0; i < lamps.Length; i++) lamps[i].sharedMaterial = i < owed ? litMaterial : spentMaterial;
        }

        /// <summary>Lets everyone through. With a burst it is an event; without, it simply was never shut.</summary>
        public void Open(bool burst)
        {
            if (IsOpen) return;
            IsOpen = true;
            _collider.enabled = false;
            ShowOwed(0);
            if (!burst)
            {
                _renderer.enabled = false;
                return;
            }
            _burst = BurstSeconds;
            Vector3 middle = transform.position + Vector3.up * 0.6f;
            CharacterVfxHelper.SpawnSmokePuff(middle, new Color(1f, 0.45f, 0.35f, 1f), 10, 1.2f);
            CharacterVfxHelper.SpawnSmokePuff(middle, new Color(1f, 0.85f, 0.45f, 1f), 8, 0.7f);
        }

        private void Update()
        {
            if (_burst <= 0f) return;
            _burst -= Time.deltaTime;
            float left = Mathf.Clamp01(_burst / BurstSeconds);
            SetHeight(left, 1f - left);
            if (_burst <= 0f) _renderer.enabled = false;
        }

        // It flares white and drops into the floor.
        private void SetHeight(float share, float flare)
        {
            Vector3 scale = barrier.localScale, at = barrier.localPosition;
            scale.y = Mathf.Max(0.02f, _height * share);
            at.y = scale.y * 0.5f;
            barrier.localScale = scale;
            barrier.localPosition = at;
            _block.SetColor(BaseColor, Color.Lerp(_glow, Color.white, flare));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
