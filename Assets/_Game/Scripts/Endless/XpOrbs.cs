using System;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Experience as something to see: orbs burst from a fallen guard, hang for a moment and fly to the
    /// player, each arriving on a higher note than the last. The experience counts as each one lands.
    /// </summary>
    public class XpOrbs : MonoBehaviour, IResettable
    {
        private const float HangSeconds = 0.28f;
        private const float ComboSeconds = 0.9f;
        private const int MaxNote = 14;

        [SerializeField] private Material orbMaterial;
        [SerializeField] private AudioClip orbClip;
        [SerializeField] private PlayerController player;

        private sealed class Orb { public Transform Body; public Vector3 Velocity; public float Age; public int Worth; }

        private readonly List<Orb> _live = new List<Orb>();
        private readonly Stack<Orb> _pool = new Stack<Orb>();
        private AudioSource _audio;
        private float _comboTimer;
        private int _note;

        /// <summary>Experience that has reached the player.</summary>
        public event Action<int> Collected;

        /// <summary>Experience still in the air.</summary>
        public int InFlight
        {
            get
            {
                int sum = 0;
                foreach (Orb orb in _live) sum += orb.Worth;
                return sum;
            }
        }

        private void Awake()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
        }

        public void Burst(Vector3 from, int worth, int count)
        {
            count = Mathf.Clamp(count, 1, Mathf.Max(1, worth));
            for (int i = 0; i < count; i++)
            {
                Orb orb = _pool.Count > 0 ? _pool.Pop() : Create();
                float angle = (i + UnityEngine.Random.value) * Mathf.PI * 2f / count;
                orb.Body.position = from + Vector3.up * 0.9f;
                orb.Velocity = new Vector3(Mathf.Cos(angle) * 2.6f, 3.2f, Mathf.Sin(angle) * 2.6f);
                orb.Age = -0.03f * i;
                orb.Worth = worth / count + (i < worth % count ? 1 : 0);
                orb.Body.gameObject.SetActive(true);
                _live.Add(orb);
            }
        }

        public void ResetState()
        {
            foreach (Orb orb in _live) Retire(orb);
            _live.Clear();
            _note = 0;
        }

        /// <summary>Keeps orbs on course when endless mode moves the world.</summary>
        public void ShiftOrigin(Vector3 delta)
        {
            foreach (Orb orb in _live) orb.Body.position += delta;
        }

        private void Update()
        {
            if (player == null || (GameManager.Instance != null && !GameManager.Instance.IsInputActive)) return;
            float dt = Time.deltaTime;
            _comboTimer -= dt;
            if (_comboTimer <= 0f) _note = 0;

            Vector3 goal = player.transform.position + Vector3.up * 0.9f;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Orb orb = _live[i];
                orb.Age += dt;
                if (orb.Age < HangSeconds)
                {
                    orb.Velocity *= Mathf.Exp(-6f * dt);
                    orb.Body.position += orb.Velocity * dt;
                    continue;
                }

                float speed = 6f + 38f * (orb.Age - HangSeconds);
                orb.Body.position = Vector3.MoveTowards(orb.Body.position, goal, speed * dt);
                if ((orb.Body.position - goal).sqrMagnitude > 0.05f) continue;

                _live.RemoveAt(i);
                Retire(orb);
                Chime();
                Collected?.Invoke(orb.Worth);
            }
        }

        private void Chime()
        {
            _comboTimer = ComboSeconds;
            if (orbClip == null) return;
            _audio.pitch = Mathf.Pow(2f, Mathf.Min(_note++, MaxNote) / 12f);
            _audio.PlayOneShot(orbClip, 0.35f);
        }

        private Orb Create()
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.name = "XpOrb";
            body.transform.SetParent(transform, false);
            body.transform.localScale = Vector3.one * 0.2f;
            MeshRenderer look = body.GetComponent<MeshRenderer>();
            look.sharedMaterial = orbMaterial;
            look.shadowCastingMode = ShadowCastingMode.Off;
            return new Orb { Body = body.transform };
        }

        private void Retire(Orb orb)
        {
            orb.Body.gameObject.SetActive(false);
            _pool.Push(orb);
        }
    }
}
