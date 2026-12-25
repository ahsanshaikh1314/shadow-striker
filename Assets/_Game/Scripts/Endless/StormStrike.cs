using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A lightning bolt that marks its circle on the floor first, then lands. Pooled.
    /// </summary>
    public class StormStrike : MonoBehaviour
    {
        private const float FlashSeconds = 0.16f;
        private const float BoltHeight = 7f;

        private static readonly Stack<StormStrike> Pool = new Stack<StormStrike>();
        private static readonly List<StormStrike> Live = new List<StormStrike>();

        private AttackTelegraph _circle;
        private AttackTelegraph _countdown;
        private Transform _bolt;
        private float _delay;
        private float _time;
        private float _radius;
        private int _damage;
        private PlayerController _player;
        private System.Action<Vector3> _landed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pool.Clear();
            Live.Clear();
        }

        public static void Call(Vector3 at, float delay, float radius, int damage, PlayerController player,
            Material mark, Material bolt, System.Action<Vector3> landed)
        {
            StormStrike strike = null;
            while (Pool.Count > 0 && strike == null) strike = Pool.Pop();
            if (strike == null) strike = Create(mark, bolt);

            at.y = 0f;
            strike.transform.position = at;
            strike._delay = delay;
            strike._radius = radius;
            strike._damage = damage;
            strike._player = player;
            strike._landed = landed;
            strike._time = 0f;
            strike._bolt.gameObject.SetActive(false);
            strike._circle.Disc(at, radius);
            strike.gameObject.SetActive(true);
            Live.Add(strike);
        }

        public static void ClearAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (Live[i] != null) Live[i].Retire();
            }
            Live.Clear();
        }

        public static void ShiftOrigin(Vector3 delta)
        {
            foreach (StormStrike strike in Live)
            {
                if (strike == null) continue;
                strike.transform.position += delta;
                strike._circle.transform.position += delta;
                strike._countdown.transform.position += delta;
            }
        }

        private static StormStrike Create(Material mark, Material bolt)
        {
            var strike = new GameObject("StormStrike").AddComponent<StormStrike>();
            strike._circle = AttackTelegraph.Create("StormStrike_Circle", mark);
            strike._countdown = AttackTelegraph.Create("StormStrike_Countdown", mark);

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(beam.GetComponent<Collider>());
            beam.name = "Bolt";
            beam.transform.SetParent(strike.transform, false);
            beam.transform.localPosition = new Vector3(0f, BoltHeight * 0.5f, 0f);
            MeshRenderer renderer = beam.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = bolt;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            strike._bolt = beam.transform;
            return strike;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            float before = _time;
            _time += Time.deltaTime;
            if (_time < _delay)
            {
                // The inner circle fills up to the edge as the bolt gets ready.
                _countdown.Disc(transform.position, Mathf.Max(0.05f, _radius * (_time / _delay)));
                return;
            }

            if (before < _delay) Land();
            float fade = 1f - Mathf.Clamp01((_time - _delay) / FlashSeconds);
            _bolt.localScale = new Vector3(0.28f * fade, BoltHeight, 0.28f * fade);
            if (fade <= 0f)
            {
                Live.Remove(this);
                Retire();
            }
        }

        private void Land()
        {
            _circle.Hide();
            _countdown.Hide();
            _bolt.gameObject.SetActive(true);
            CharacterVfxHelper.SpawnSmokePuff(transform.position, new Color(0.7f, 0.85f, 1f, 1f), 8, _radius * 0.8f);

            if (_player != null && !RunModifiers.Active.BoltsSparePlayer)
            {
                Vector3 offset = _player.transform.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude <= _radius)
                {
                    using (DamageTag.As("LIGHTNING")) _player.TakeDamage(_damage);
                }
            }
            _landed?.Invoke(transform.position);
        }

        private void Retire()
        {
            _circle.Hide();
            _countdown.Hide();
            _bolt.gameObject.SetActive(false);
            gameObject.SetActive(false);
            Pool.Push(this);
        }
    }
}
