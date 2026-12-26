using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Player;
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
        private const float StrikeShare = 1.1f;
        private const float CounterAfter = 0.6f;
        private const float CounterShare = 3f;

        private readonly Dictionary<GuardBase, float> _drawn = new Dictionary<GuardBase, float>(); // and for how long
        private readonly List<(MeshFilter part, Mesh baked)> _parts = new List<(MeshFilter, Mesh)>(); // used again each time
        private Material _material;
        private Loadout _run;
        private float _left;
        private float _look;
        private float _strike;

        public static Afterimage Create(Loadout run, Material material)
        {
            var obj = new GameObject("Afterimage");
            obj.transform.SetParent(run.transform, false);
            obj.SetActive(false);
            Afterimage image = obj.AddComponent<Afterimage>();
            image._run = run;
            image._material = material;
            return image;
        }

        public void Appear(Vector3 at, float seconds)
        {
            Clear();
            transform.SetPositionAndRotation(at, Quaternion.identity);
            Copy(_run.Player);
            _left = seconds;
            _look = 0f;
            _strike = StrikeEvery * 0.5f;
            gameObject.SetActive(true);
        }

        // The player as they stand this moment: the body caught in its pose, and whatever is in their hands.
        private void Copy(PlayerController player)
        {
            int used = 0;
            Transform body = player != null ? player.Visual : null;
            if (body != null)
            {
                foreach (Renderer source in body.GetComponentsInChildren<Renderer>(false))
                {
                    Mesh mesh = null;
                    var skinned = source as SkinnedMeshRenderer;
                    MeshFilter still = skinned == null ? source.GetComponent<MeshFilter>() : null;
                    if (skinned == null && (still == null || !(source is MeshRenderer))) continue;

                    if (used == _parts.Count) _parts.Add((Part(), new Mesh { name = "Afterimage" }));
                    (MeshFilter part, Mesh baked) = _parts[used++];
                    if (skinned != null)
                    {
                        skinned.BakeMesh(baked, true);
                        mesh = baked;
                    }
                    else mesh = still.sharedMesh;

                    // Placed as it lies from the player, so that the copy stands where it is put.
                    Transform from = source.transform;
                    part.transform.position = transform.position + (from.position - player.transform.position);
                    part.transform.rotation = from.rotation;
                    part.transform.localScale = from.lossyScale;
                    part.sharedMesh = mesh;
                    var look = part.GetComponent<MeshRenderer>();
                    var all = new Material[mesh != null ? mesh.subMeshCount : 1];
                    for (int i = 0; i < all.Length; i++) all[i] = _material;
                    look.sharedMaterials = all;
                    part.gameObject.SetActive(true);
                }
            }
            for (int i = used; i < _parts.Count; i++) _parts[i].part.gameObject.SetActive(false);
        }

        private MeshFilter Part()
        {
            var part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(transform, false);
            var look = part.GetComponent<MeshRenderer>();
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            return part.GetComponent<MeshFilter>();
        }

        private void OnDestroy()
        {
            foreach ((MeshFilter _, Mesh baked) in _parts) Destroy(baked);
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

        // Each guard fooled by it is struck once, for three times a strike.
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
