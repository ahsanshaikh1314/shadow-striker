using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// What is seen when a marked patch of floor is struck: the patch flashes bright, a ring runs out from a
    /// circle, and sparks and dust jump out of it. It takes its colour from the warning that marked the patch, so
    /// each boss strikes in its own. Kept and used again.
    /// </summary>
    public class FloorImpact : MonoBehaviour
    {
        private const float Seconds = 0.45f;
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private static readonly int Rim = Shader.PropertyToID("_Rim");

        private static readonly Queue<FloorImpact> Free = new Queue<FloorImpact>();
        private static bool _hooked;

        private AttackTelegraph _flash;
        private AttackTelegraph _ring;
        private MeshRenderer _flashLook;
        private MeshRenderer _ringLook;
        private MaterialPropertyBlock _block;
        private FloorShape _shape;
        private Color _colour;
        private float _age;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            Free.Clear();
            _hooked = false;
        }

        public static void Play(in FloorShape shape, Material marker)
        {
            if (marker == null) return;
            if (!_hooked)
            {
                _hooked = true;
                SceneManager.sceneUnloaded += _ => Free.Clear();
            }
            FloorImpact impact = null;
            while (Free.Count > 0 && impact == null) impact = Free.Dequeue();
            if (impact == null) impact = Create(marker);
            impact.Begin(shape, marker);
        }

        private static FloorImpact Create(Material marker)
        {
            var impact = new GameObject("VFX_FloorImpact").AddComponent<FloorImpact>();
            impact._flash = AttackTelegraph.Create("VFX_Flash", marker);
            impact._ring = AttackTelegraph.Create("VFX_Shockwave", marker);
            impact._flashLook = impact._flash.GetComponent<MeshRenderer>();
            impact._ringLook = impact._ring.GetComponent<MeshRenderer>();
            impact._flash.transform.SetParent(impact.transform, true);
            impact._ring.transform.SetParent(impact.transform, true);
            impact._block = new MaterialPropertyBlock();
            return impact;
        }

        private void Begin(in FloorShape shape, Material marker)
        {
            _shape = shape;
            _colour = marker.GetColor(Tint);
            _age = 0f;
            _flashLook.sharedMaterial = marker;
            _ringLook.sharedMaterial = marker;
            gameObject.SetActive(true);
            shape.Draw(_flash);
            _flash.transform.position += Vector3.up * 0.02f; // over any warning still lying there
            _ring.Hide();
            Show(0f);
            Throw(shape);
        }

        // Sparks fly up all over the patch, with dust among them.
        private void Throw(in FloorShape shape)
        {
            var colour = new Color(_colour.r, _colour.g, _colour.b, 1f);
            int spots = Mathf.Clamp(Mathf.RoundToInt(shape.Area * 0.9f), 5, 11);
            for (int i = 0; i < spots; i++)
            {
                Vector3 at = shape.Somewhere((i + Random.value) / spots);
                CharacterVfxHelper.SpawnSparks(at + Vector3.up * 0.2f, Vector3.up, colour, 4, 1.15f);
                if (i % 2 == 0) CharacterVfxHelper.SpawnSmokePuff(at, new Color(colour.r * 0.7f, colour.g * 0.7f, colour.b * 0.7f, 1f), 3, 0.35f);
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age < Seconds)
            {
                Show(_age / Seconds);
                return;
            }
            _flash.Hide();
            _ring.Hide();
            gameObject.SetActive(false);
            Free.Enqueue(this);
        }

        private void Show(float t)
        {
            float fade = (1f - t) * (1f - t);
            _block.SetColor(Tint, new Color(_colour.r * 2.4f, _colour.g * 2.4f, _colour.b * 2.4f, 1.8f * fade)); // bright enough to bloom
            _block.SetFloat(Rim, fade);
            _flashLook.SetPropertyBlock(_block);
            if (!_shape.IsDisc) return;

            float out_ = _shape.Length * Mathf.Lerp(0.35f, 1.55f, 1f - (1f - t) * (1f - t));
            _ring.Band(_shape.Origin, Vector3.forward, Mathf.Max(0f, out_ - 0.28f), out_, 180f);
            _ringLook.SetPropertyBlock(_block);
        }
    }
}
