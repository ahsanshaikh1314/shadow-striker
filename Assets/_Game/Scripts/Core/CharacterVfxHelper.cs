using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Blade arcs, puffs of smoke and sparks. All smoke in a scene is one particle system and all sparks another,
    /// so a crowded fight costs two draw calls; arcs are kept and used again.
    /// </summary>
    public static class CharacterVfxHelper
    {
        private const int MostSmoke = 160, MostSparks = 220;

        private static readonly Queue<SlashArc> Arcs = new Queue<SlashArc>();
        private static Mesh _arcMesh;
        private static ParticleSystem _smoke, _sparks;
        private static bool _hooked;

        /// <summary>Which streak the player's blade leaves: in the order of Weapon.All.</summary>
        public static int PlayerBlade { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Arcs.Clear();
            _smoke = _sparks = null;
            _hooked = false;
            PlayerBlade = 0;
        }

        private static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            SceneManager.sceneUnloaded += _ => Arcs.Clear();
        }

        public static void Prewarm(int slashCount = 3, int smokeCount = 6)
        {
            Hook();
            while (Arcs.Count < slashCount)
            {
                SlashArc arc = SlashArc.Create(ArcMesh());
                arc.gameObject.SetActive(false);
                Arcs.Enqueue(arc);
            }
            Smoke();
            Sparks();
        }

        public static void SpawnSlashArc(Vector3 position, Quaternion rotation, Color color, float scale = 1.25f, int blade = 0)
        {
            EffectArt art = EffectArt.Get();
            if (art == null || art.slashes.Length == 0) return;
            Hook();
            SlashArc arc = null;
            while (Arcs.Count > 0 && arc == null) arc = Arcs.Dequeue();
            if (arc == null) arc = SlashArc.Create(ArcMesh());
            arc.transform.SetPositionAndRotation(position + Vector3.up * 0.95f, rotation * Quaternion.Euler(0f, 0f, Random.Range(-22f, 22f)));
            arc.gameObject.SetActive(true);
            arc.Play(art.slashes[Mathf.Clamp(blade, 0, art.slashes.Length - 1)], color, scale);
        }

        /// <summary>Soft smoke in a colour. A bright colour throws a few sparks of it too.</summary>
        public static void SpawnSmokePuff(Vector3 position, Color color, int count = 7, float radius = 0.45f)
        {
            ParticleSystem smoke = Smoke();
            if (smoke == null) return;
            var puff = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                puff.position = position + way * Random.Range(0.1f, radius) + Vector3.up * Random.Range(0.25f, 0.85f);
                puff.velocity = way * Random.Range(0.5f, 1.3f) + Vector3.up * Random.Range(0.5f, 1.3f);
                puff.startSize = Random.Range(0.55f, 0.95f) * (0.8f + radius * 0.4f);
                puff.startLifetime = Random.Range(0.45f, 0.8f);
                puff.rotation = Random.Range(0f, 360f);
                puff.startColor = new Color(color.r, color.g, color.b, 0.6f * color.a);
                smoke.Emit(puff, 1);
            }
            if (Mathf.Max(color.r, color.g, color.b) > 0.8f) SpawnSparks(position + Vector3.up * 0.6f, Vector3.up, color, count, 0.8f);
        }

        /// <summary>Sparks off metal, thrown mostly one way.</summary>
        public static void SpawnSparks(Vector3 position, Vector3 way, Color color, int count = 10, float force = 1f)
        {
            ParticleSystem sparks = Sparks();
            if (sparks == null) return;
            var spark = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                spark.position = position + Random.insideUnitSphere * 0.12f;
                spark.velocity = (way.normalized * 0.7f + Random.insideUnitSphere + Vector3.up * 0.4f) * (Random.Range(2.2f, 5.2f) * force);
                spark.startSize = Random.Range(0.05f, 0.1f);
                spark.startLifetime = Random.Range(0.2f, 0.5f);
                spark.startColor = Color.Lerp(color, Color.white, Random.Range(0.1f, 0.5f));
                sparks.Emit(spark, 1);
            }
        }

        private static ParticleSystem Smoke()
        {
            if (_smoke != null) return _smoke;
            EffectArt art = EffectArt.Get();
            if (art == null) return null;
            _smoke = Make("VFX_Smoke", art.smoke, MostSmoke, 0f);
            ParticleSystem.SizeOverLifetimeModule size = _smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.4f));
            ParticleSystem.LimitVelocityOverLifetimeModule drag = _smoke.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 3f;
            drag.limit = 10f;
            return _smoke;
        }

        private static ParticleSystem Sparks()
        {
            if (_sparks != null) return _sparks;
            EffectArt art = EffectArt.Get();
            if (art == null) return null;
            _sparks = Make("VFX_Sparks", art.spark, MostSparks, 1.4f);
            ParticleSystemRenderer look = _sparks.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.07f;
            look.lengthScale = 1.5f;
            return _sparks;
        }

        // Nothing comes out by itself: every particle is asked for.
        private static ParticleSystem Make(string name, Material material, int most, float gravity)
        {
            var system = new GameObject(name, typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.playOnAwake = false;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.35f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer look = system.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            return system;
        }

        // A flat arc of 150 degrees. Along it runs the length of the blade's streak, across it from grip to tip.
        private static Mesh ArcMesh()
        {
            if (_arcMesh != null) return _arcMesh;
            const int Steps = 18;
            var corners = new Vector3[(Steps + 1) * 2];
            var uv = new Vector2[corners.Length];
            var colours = new Color[corners.Length];
            var triangles = new int[Steps * 6];
            for (int i = 0; i <= Steps; i++)
            {
                float u = (float)i / Steps, angle = Mathf.Lerp(-75f, 75f, u) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                for (int k = 0; k < 2; k++)
                {
                    corners[i * 2 + k] = way * (k == 0 ? 0.42f : 1.12f);
                    uv[i * 2 + k] = new Vector2(u, k);
                    colours[i * 2 + k] = Color.white;
                }
                if (i == Steps) break;
                int t = i * 6, c = i * 2;
                triangles[t] = c;
                triangles[t + 1] = triangles[t + 3] = c + 1;
                triangles[t + 2] = triangles[t + 5] = c + 2;
                triangles[t + 4] = c + 3;
            }
            _arcMesh = new Mesh { name = "SlashArc", vertices = corners, uv = uv, colors = colours, triangles = triangles };
            _arcMesh.RecalculateBounds();
            return _arcMesh;
        }

        private sealed class SlashArc : MonoBehaviour
        {
            private const float Seconds = 0.24f;
            private const float Bright = 1.8f; // enough to spill into bloom

            private static readonly int Tint = Shader.PropertyToID("_BaseColor");

            private MeshRenderer _look;
            private MaterialPropertyBlock _block;
            private Color _colour;
            private float _scale;
            private float _age;

            public static SlashArc Create(Mesh mesh)
            {
                var root = new GameObject("VFX_SlashArc");
                SlashArc arc = root.AddComponent<SlashArc>();
                var obj = new GameObject("Arc", typeof(MeshFilter), typeof(MeshRenderer));
                obj.transform.SetParent(root.transform, false);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                arc._look = obj.GetComponent<MeshRenderer>();
                arc._look.shadowCastingMode = ShadowCastingMode.Off;
                arc._look.receiveShadows = false;
                arc._block = new MaterialPropertyBlock();
                return arc;
            }

            public void Play(Material material, Color colour, float scale)
            {
                _look.sharedMaterial = material;
                _colour = colour;
                _scale = scale;
                _age = 0f;
                Show(0f);
            }

            private void Update()
            {
                _age += Time.deltaTime;
                Show(Mathf.Clamp01(_age / Seconds));
                if (_age < Seconds) return;
                gameObject.SetActive(false);
                Arcs.Enqueue(this);
            }

            // Fast at first, as a blade is, then it hangs and fades.
            private void Show(float t)
            {
                float swing = 1f - (1f - t) * (1f - t) * (1f - t), size = _scale * Mathf.Lerp(0.85f, 1.2f, swing);
                _look.transform.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-85f, 25f, swing), 0f);
                _look.transform.localScale = new Vector3(size, 1f, size);
                _block.SetColor(Tint, new Color(_colour.r * Bright, _colour.g * Bright, _colour.b * Bright, _colour.a * (1f - t * t)));
                _look.SetPropertyBlock(_block);
            }
        }
    }
}
