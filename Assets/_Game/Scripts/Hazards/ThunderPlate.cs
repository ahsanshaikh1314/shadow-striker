using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;

namespace ShadowStrike.Hazards
{
    /// <summary>
    /// A square of floor that lightning strikes at a steady beat. It brightens before each strike, so the
    /// way across is a matter of rhythm.
    /// </summary>
    public class ThunderPlate : MonoBehaviour, IResettable
    {
        private const float WarningSeconds = 1.2f;
        private const float FlashSeconds = 0.18f;
        private const int Damage = 25;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Idle = new Color(0.30f, 0.42f, 0.75f, 0.16f);
        private static readonly Color Charged = new Color(0.55f, 0.80f, 1f, 0.75f);

        [SerializeField] private Vector2 size = new Vector2(3f, 3f);
        [SerializeField] [Min(1.5f)] private float period = 3f;
        [SerializeField] private float phase;
        [SerializeField] private Renderer glow;
        [SerializeField] private Transform bolt;

        private PlayerController _player;
        private MaterialPropertyBlock _block;
        private float _clock;
        private float _flash;

        private void Awake()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _block = new MaterialPropertyBlock();
        }

        private void Start() => GameManager.Instance?.RegisterResettable(this);

        public void ResetState()
        {
            _clock = 0f;
            _flash = 0f;
            Show(Mathf.Repeat(phase, period));
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            float before = Mathf.Repeat(_clock + phase, period);
            _clock += Time.deltaTime;
            float now = Mathf.Repeat(_clock + phase, period);
            _flash = Mathf.Max(0f, _flash - Time.deltaTime);
            if (now < before) Strike();
            Show(now);
        }

        private void Strike()
        {
            _flash = FlashSeconds;
            if (_player == null) return;
            Vector3 offset = _player.transform.position - transform.position;
            if (Mathf.Abs(offset.x) <= size.x * 0.5f && Mathf.Abs(offset.z) <= size.y * 0.5f && !RunModifiers.Active.BoltsSparePlayer)
            {
                using (DamageTag.As("LIGHTNING")) _player.TakeDamage(Damage);
            }
        }

        private void Show(float now)
        {
            float flash = _flash / FlashSeconds;
            if (glow != null && _block != null)
            {
                float charge = Mathf.InverseLerp(period - WarningSeconds, period, now);
                _block.SetColor(BaseColor, Color.Lerp(Color.Lerp(Idle, Charged, charge * charge), Color.white, flash));
                glow.SetPropertyBlock(_block);
            }
            if (bolt == null) return;
            if (bolt.gameObject.activeSelf != flash > 0f) bolt.gameObject.SetActive(flash > 0f);
            bolt.localScale = new Vector3(0.3f * flash, bolt.localScale.y, 0.3f * flash);
        }
    }
}
