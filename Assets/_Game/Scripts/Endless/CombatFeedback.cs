using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>Damage numbers over guards that are hit, and health bars over those that live through it.</summary>
    public class CombatFeedback : MonoBehaviour, IResettable
    {
        private const float NumberSeconds = 0.75f;
        private const float WordsSize = 0.46f;
        private const float BarWidth = 1.1f;
        private const float BarHeight = 0.13f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material barMaterial;

        private sealed class Number { public TextMeshPro Text; public Vector3 From; public float Age, Size, Seconds; }

        private sealed class Bar
        {
            public GuardBase Guard;
            public Transform Root, Fill, Trail;
            public TextMeshPro Trait;
            public float Shown = 1f;
        }

        private readonly List<Number> _numbers = new List<Number>();
        private readonly List<Bar> _bars = new List<Bar>();
        private MaterialPropertyBlock _block;
        private Camera _camera;
        private float _championTimer;

        private void Awake() => _block = new MaterialPropertyBlock();

        private void OnEnable() => GameEvents.OnGuardDamaged += HandleGuardDamaged;
        private void OnDisable() => GameEvents.OnGuardDamaged -= HandleGuardDamaged;

        public void ResetState()
        {
            foreach (Number number in _numbers) number.Text.gameObject.SetActive(false);
            foreach (Bar bar in _bars) Release(bar);
        }

        /// <summary>Keeps numbers in place when endless mode moves the world.</summary>
        public void ShiftOrigin(Vector3 delta)
        {
            foreach (Number number in _numbers) number.From += delta;
        }

        private void HandleGuardDamaged(GuardBase guard, int damage, bool ambush)
        {
            if (!RunModifiers.Active.IsEndlessMode) return;

            Vector3 above = guard.transform.position + new Vector3(Random.Range(-0.25f, 0.25f), 2.1f, 0f);
            if (guard.HurtByPoison) Float(above, damage.ToString(), new Color(0.65f, 1f, 0.3f, 1f), 0.75f, NumberSeconds);
            else if (ambush) Float(above, $"{damage}\n<size=45%>AMBUSH</size>", new Color(1f, 0.82f, 0.25f, 1f), 1.25f, NumberSeconds);
            else Float(above, damage.ToString(), Color.white, 1f, NumberSeconds);

            if (guard.HitsLeft > 0) ShowBar(guard, Mathf.Clamp01((guard.HitsLeft + damage) / (float)guard.FullHealth));
        }

        /// <summary>Words that rise from a spot, such as what a room was worth.</summary>
        public void Say(Vector3 at, string text, Color colour, float seconds) => Float(at + new Vector3(0f, 2.2f, 1.5f), text, colour, WordsSize, seconds);

        private void Float(Vector3 from, string text, Color colour, float size, float seconds)
        {
            Number number = _numbers.Find(n => !n.Text.gameObject.activeSelf);
            if (number == null) _numbers.Add(number = new Number { Text = CreateText() });
            number.Text.text = text;
            number.Text.color = colour;
            number.Size = size;
            number.From = from;
            number.Age = 0f;
            number.Seconds = seconds;
            number.Text.gameObject.SetActive(true);
        }

        private void ShowBar(GuardBase guard, float health)
        {
            if (guard.IsBoss || _bars.Exists(b => b.Guard == guard)) return; // bosses have theirs on the HUD
            Bar bar = _bars.Find(b => b.Guard == null);
            if (bar == null) _bars.Add(bar = CreateBar());
            bar.Guard = guard;
            bar.Shown = health;
            bar.Root.localScale = Vector3.one * (guard.IsElite ? 1.5f : 1f);
            bar.Root.gameObject.SetActive(true);
            bool named = guard.Trait != EliteTrait.None;
            bar.Trait.gameObject.SetActive(named);
            if (named) bar.Trait.text = guard.Trait.ToString().ToUpperInvariant();
        }

        // A champion shows its health from the start.
        private void MarkChampions()
        {
            _championTimer -= Time.deltaTime;
            if (_championTimer > 0f) return;
            _championTimer = 0.25f;
            foreach (GuardBase guard in GuardBase.All)
            {
                if (guard.IsElite && guard.CurrentState != GuardState.Dead) ShowBar(guard, guard.HitsLeft / (float)guard.FullHealth);
            }
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            Quaternion facing = _camera.transform.rotation;
            MarkChampions();

            foreach (Number number in _numbers)
            {
                if (!number.Text.gameObject.activeSelf) continue;
                number.Age += Time.deltaTime;
                float t = number.Age / number.Seconds;
                if (t >= 1f)
                {
                    number.Text.gameObject.SetActive(false);
                    continue;
                }
                // Pops up large, settles, then drifts off.
                float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.35f, t / 0.15f) : Mathf.Lerp(1.35f, 1f, (t - 0.15f) / 0.15f);
                Transform text = number.Text.transform;
                text.SetPositionAndRotation(number.From + Vector3.up * (0.9f * (1f - (1f - t) * (1f - t))), facing);
                text.localScale = Vector3.one * (pop * number.Size);
                number.Text.alpha = Mathf.Clamp01((1f - t) * 3f);
            }

            foreach (Bar bar in _bars)
            {
                if (bar.Guard == null) continue;
                GuardBase guard = bar.Guard;
                if (guard.CurrentState == GuardState.Dead || !guard.isActiveAndEnabled || (guard.HitsLeft >= guard.FullHealth && !guard.IsElite))
                {
                    Release(bar);
                    continue;
                }
                float health = Mathf.Clamp01(guard.HitsLeft / (float)guard.FullHealth);
                bar.Shown = Mathf.MoveTowards(bar.Shown, health, 1.2f * Time.deltaTime);
                bar.Root.SetPositionAndRotation(guard.transform.position + Vector3.up * (guard.IsElite ? 3f : 2.45f), facing);
                SetFill(bar.Trail, bar.Shown, -0.01f);
                SetFill(bar.Fill, health, -0.02f);
            }
        }

        private static void SetFill(Transform fill, float fraction, float depth)
        {
            fill.localScale = new Vector3(Mathf.Max(0.001f, BarWidth * fraction), BarHeight, 1f);
            fill.localPosition = new Vector3(-BarWidth * 0.5f * (1f - fraction), 0f, depth);
        }

        private static void Release(Bar bar)
        {
            bar.Guard = null;
            bar.Root.gameObject.SetActive(false);
        }

        private TextMeshPro CreateText()
        {
            var obj = new GameObject("DamageNumber", typeof(TextMeshPro));
            obj.transform.SetParent(transform, false);
            TextMeshPro text = obj.GetComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontSize = 5.2f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(4f, 1.6f);
            text.outlineWidth = 0.22f;
            text.outlineColor = new Color32(12, 14, 24, 255);
            text.sortingOrder = 20;
            return text;
        }

        private Bar CreateBar()
        {
            var root = new GameObject("HealthBar").transform;
            root.SetParent(transform, false);
            Transform back = Quad("Back", root, new Color(0.05f, 0.06f, 0.1f, 1f));
            back.localScale = new Vector3(BarWidth + 0.08f, BarHeight + 0.07f, 1f);
            TextMeshPro trait = CreateText();
            trait.transform.SetParent(root, false);
            trait.transform.localPosition = new Vector3(0f, 0.22f, -0.03f);
            trait.fontSize = 2f;
            trait.color = new Color(1f, 0.82f, 0.3f, 1f);
            return new Bar
            {
                Root = root,
                Trait = trait,
                Trail = Quad("Trail", root, new Color(1f, 0.85f, 0.55f, 1f)),
                Fill = Quad("Fill", root, new Color(0.93f, 0.23f, 0.27f, 1f))
            };
        }

        private Transform Quad(string partName, Transform parent, Color colour)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = partName;
            quad.transform.SetParent(parent, false);
            MeshRenderer part = quad.GetComponent<MeshRenderer>();
            part.sharedMaterial = barMaterial;
            part.shadowCastingMode = ShadowCastingMode.Off;
            _block.SetColor(BaseColor, colour);
            part.SetPropertyBlock(_block);
            return quad.transform;
        }
    }
}
