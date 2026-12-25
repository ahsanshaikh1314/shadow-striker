using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A figure left where a dash began. Guards already on to the player go for it; the others come to look.
    /// With Procession it draws every guard and cuts at whoever comes near.
    /// </summary>
    public class Afterimage : MonoBehaviour
    {
        private const float DrawReach = 8f;
        private const float Look = 0.25f;
        private const float StrikeEvery = 0.8f;
        private const float StrikeReach = 2.5f;
        private const float StrikeShare = 0.6f;
        private const float CounterAfter = 0.6f;
        private const float CounterShare = 2f;

        private readonly Dictionary<GuardBase, float> _drawn = new Dictionary<GuardBase, float>(); // and for how long
        private Loadout _run;
        private float _left;
        private float _look;
        private float _strike;

        public static Afterimage Create(Loadout run, Material material)
        {
            var obj = new GameObject("Afterimage");
            obj.transform.SetParent(run.transform, false);
            obj.SetActive(false);
            Part(obj.transform, PrimitiveType.Capsule, material, new Vector3(0f, 0.75f, 0f), new Vector3(0.6f, 0.7f, 0.45f));
            Part(obj.transform, PrimitiveType.Sphere, material, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.42f);
            Afterimage image = obj.AddComponent<Afterimage>();
            image._run = run;
            return image;
        }

        private static void Part(Transform parent, PrimitiveType type, Material material, Vector3 position, Vector3 size)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            MeshRenderer look = part.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Appear(Vector3 at, float seconds)
        {
            Clear();
            transform.position = at;
            _left = seconds;
            _look = 0f;
            _strike = StrikeEvery * 0.5f;
            gameObject.SetActive(true);
        }

        public void Clear()
        {
            foreach (KeyValuePair<GuardBase, float> entry in _drawn) if (entry.Key != null) entry.Key.SetDecoy(null);
            _drawn.Clear();
            gameObject.SetActive(false);
        }

        public void ShiftOrigin(Vector3 delta) => transform.position += delta;

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;
            float dt = Time.deltaTime;
            _left -= dt;
            if (_left <= 0f)
            {
                CharacterVfxHelper.SpawnSmokePuff(transform.position + Vector3.up, new Color(0.7f, 0.85f, 1f, 1f), 6, 0.4f);
                Clear();
                return;
            }

            RunModifiers mods = RunModifiers.Active;
            _look -= dt;
            if (_look <= 0f)
            {
                _look = Look;
                foreach (GuardBase guard in _run.Near(transform.position, DrawReach))
                {
                    if (_drawn.ContainsKey(guard)) continue;
                    if (mods.DecoysStrike || !guard.IsUnaware)
                    {
                        guard.SetDecoy(transform);
                        _drawn[guard] = 0f;
                    }
                    else
                    {
                        guard.Distract(transform.position, _left);
                    }
                }
            }

            if (mods.MirrorCounter) Counter(dt);

            if (!mods.DecoysStrike) return;
            _strike -= dt;
            if (_strike > 0f) return;
            List<GuardBase> near = _run.Near(transform.position, StrikeReach);
            if (near.Count == 0) return;
            _strike = StrikeEvery;
            CharacterVfxHelper.SpawnSlashArc(transform.position, Quaternion.LookRotation(near[0].transform.position - transform.position), new Color(0.7f, 0.85f, 1f, 1f), StrikeReach);
            using var tag = DamageTag.As("AFTERIMAGE");
            near[0].Jolt(mods.StrikeDamage(StrikeShare, false), transform.position, Loadout.JoltSeconds);
        }

        // Each guard fooled by it is struck once, for twice a strike.
        private void Counter(float dt)
        {
            var due = new List<GuardBase>();
            foreach (GuardBase guard in new List<GuardBase>(_drawn.Keys))
            {
                float before = _drawn[guard];
                _drawn[guard] = before + dt;
                if (before < CounterAfter && before + dt >= CounterAfter && guard.CurrentState == GuardState.Attack) due.Add(guard);
            }
            foreach (GuardBase guard in due)
            {
                _run.Lightning.Arc(transform.position, guard.transform.position);
                using var tag = DamageTag.As("AFTERIMAGE");
                guard.Jolt(RunModifiers.Active.StrikeDamage(CounterShare, false), transform.position, Loadout.JoltSeconds);
            }
        }
    }
}
