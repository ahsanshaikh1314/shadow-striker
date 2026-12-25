using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>Lights a fighter up for a moment when it is hurt, and lets its lights go out when it falls.</summary>
    public class HitFlash : MonoBehaviour
    {
        private const float FlashSeconds = 0.13f;
        private const float FadeSeconds = 0.7f;
        private const float Fallen = 0.32f; // how much of its colour is left

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private static readonly int Glow = Shader.PropertyToID("_GlowColor");
        private static readonly int Rim = Shader.PropertyToID("_RimColor");

        private SkinnedMeshRenderer _body;
        private MaterialPropertyBlock _block;
        private float _flash;
        private float _fall = -1f;

        private void Awake()
        {
            _body = GetComponentInChildren<SkinnedMeshRenderer>(true);
            _block = new MaterialPropertyBlock();
            enabled = false;
        }

        public void Flash()
        {
            _flash = FlashSeconds;
            enabled = _body != null;
        }

        public void GoDark()
        {
            _fall = 0f;
            enabled = _body != null;
        }

        public void Clear()
        {
            _flash = 0f;
            _fall = -1f;
            if (_body != null) _body.SetPropertyBlock(null);
            enabled = false;
        }

        private void Update()
        {
            _flash = Mathf.Max(0f, _flash - Time.deltaTime);
            if (_fall >= 0f) _fall = Mathf.Min(1f, _fall + Time.deltaTime / FadeSeconds);
            if (_flash <= 0f && _fall < 0f)
            {
                Clear(); // with nothing set on it, it is drawn together with the others again
                return;
            }

            Material own = _body.sharedMaterial;
            float share = _flash / FlashSeconds, down = Mathf.Max(0f, _fall);
            // The lights stutter before they die.
            float lamp = down <= 0f ? 1f : down >= 1f ? 0f : (1f - down) * (Mathf.PerlinNoise(Time.time * 22f, 0.5f) > 0.42f ? 1f : 0.15f);
            _block.SetColor(Emission, new Color(1.5f, 1.35f, 1.2f, 0f) * share);
            _block.SetColor(Tint, Color.white * Mathf.Lerp(1f, Fallen, down));
            if (own != null && own.HasProperty(Glow)) _block.SetColor(Glow, own.GetColor(Glow) * lamp);
            if (own != null && own.HasProperty(Rim)) _block.SetColor(Rim, own.GetColor(Rim) * (1f - down * 0.85f));
            _body.SetPropertyBlock(_block);
            if (_flash <= 0f && _fall >= 1f) enabled = false; // stays dark as it lies
        }
    }
}
