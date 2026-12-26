using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// One of the Storm Caller's daises. Its circles and crystals brighten and beat while he stands on it, and as he
    /// lands each of its four conductors throws an arc at him.
    /// </summary>
    public class StormPad : MonoBehaviour
    {
        private const float Idle = 0.85f, Live = 2.9f;
        private const float Reach = 1.34f, Crystal = 0.6f; // where the conductors stand, and how high their crystals are
        private static readonly int GlowId = Shader.PropertyToID("_Glow");

        [Tooltip("The part of the dais that glows.")]
        [SerializeField] private Renderer lights;

        private MaterialPropertyBlock _block;
        private bool _live;
        private float _glow;

        // A room is used again and again: each time the dais starts dark.
        private void OnEnable()
        {
            _live = false;
            Show(Idle);
        }

        public void Wake(Lightning lightning)
        {
            _live = true;
            Show(Live * 1.5f); // a flash as he lands
            if (lightning == null) return;
            for (int i = 0; i < 4; i++)
            {
                Vector3 tip = transform.position + Quaternion.Euler(0f, 45f + 90f * i, 0f) * new Vector3(0f, Crystal, Reach);
                // Arcs are drawn a body's height above the points given.
                lightning.Arc(tip - Vector3.up * Lightning.Height, transform.position, 0.45f);
            }
        }

        public void Rest() => _live = false;

        private void Update()
        {
            float want = _live ? Live + 0.45f * Mathf.Sin(Time.time * 7f) : Idle;
            if (_glow != want) Show(Mathf.MoveTowards(_glow, want, 6f * Time.deltaTime));
        }

        private void Show(float glow)
        {
            _glow = glow;
            if (lights == null) return;
            _block ??= new MaterialPropertyBlock();
            _block.SetFloat(GlowId, glow);
            lights.SetPropertyBlock(_block);
        }
    }
}
