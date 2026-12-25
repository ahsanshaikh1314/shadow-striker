using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// What the storm looks and sounds like: a bank of rolling cloud behind its front (or all round a
    /// boss fight), rain, wind, thunder, and a camera that falls back to show it coming.
    /// The cloud stays low, because the camera looks over it at the player.
    /// </summary>
    public class StormVisuals : MonoBehaviour
    {
        private const float Width = 48f;
        private const float Depth = 16f;
        private const float MetresPerTile = 12f;
        private const int Segments = 48;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        // Higher layers sit further back, so the front slopes away.
        private static readonly float[] Heights = { 0.12f, 0.8f, 1.5f, 2.2f };
        private static readonly float[] Setbacks = { 0f, 0.7f, 1.5f, 2.4f };
        private static readonly float[] Speeds = { 0.05f, 0.11f, -0.07f, 0.16f };

        [SerializeField] private Material cloudMaterial;
        [SerializeField] private Material edgeMaterial;
        [SerializeField] private Material rainMaterial;
        [SerializeField] private AudioClip windLoop;
        [SerializeField] private AudioClip thunderClip;

        private readonly MeshRenderer[] _wall = new MeshRenderer[Heights.Length];
        private readonly MeshRenderer[] _ring = new MeshRenderer[Heights.Length];
        private readonly Mesh[] _ringMeshes = new Mesh[Heights.Length];
        private readonly Vector3[] _ringVertices = new Vector3[(Segments + 1) * 2];
        private MeshRenderer _wallEdge;
        private MeshRenderer _ringEdge;
        private Mesh _ringEdgeMesh;
        private float _drawnRadius = -1f;

        private ParticleSystem _rain;
        private AudioSource _wind;
        private AudioSource _thunder;
        private TopDownCameraFollow _camera;
        private MaterialPropertyBlock _block;
        private float _lightning;
        private float _warnTimer;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            for (int i = 0; i < Heights.Length; i++)
            {
                _wall[i] = Part($"Cloud_{i}", WallMesh(), cloudMaterial);
                _wall[i].transform.localPosition = new Vector3(0f, Heights[i], -Setbacks[i]);
                _ringMeshes[i] = RingMesh();
                _ring[i] = Part($"RingCloud_{i}", _ringMeshes[i], cloudMaterial);
            }
            _wallEdge = Part("Edge", EdgeMesh(), edgeMaterial);
            _wallEdge.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            _ringEdgeMesh = RingMesh();
            _ringEdge = Part("RingEdge", _ringEdgeMesh, edgeMaterial);

            _wind = Source(windLoop, true);
            _thunder = Source(null, false);
            _rain = CreateRain();
            _camera = FindAnyObjectByType<TopDownCameraFollow>();
        }

        private void OnDisable()
        {
            if (_camera != null) _camera.LookBack = 0f;
        }

        /// <summary>A flash of lightning with its thunder; 1 is overhead.</summary>
        public void Thunder(float strength)
        {
            _lightning = Mathf.Max(_lightning, strength);
            if (_thunder != null && thunderClip != null)
            {
                _thunder.pitch = Random.Range(0.85f, 1.15f);
                _thunder.PlayOneShot(thunderClip, 0.35f + 0.5f * strength);
            }
            if (_camera != null) _camera.Shake(0.12f * strength, 0.25f);
        }

        /// <summary>The front blinks as a warning.</summary>
        public void Flash(float seconds) => _warnTimer = seconds;

        /// <summary>Called every frame with where the storm is and how close it feels, 0 to 1.</summary>
        public void Show(float frontZ, Vector3 player, float edge, float danger, bool ring, Vector3 center, float radius)
        {
            transform.position = new Vector3(player.x, 0f, frontZ);
            float time = Time.time;
            _lightning = Mathf.MoveTowards(_lightning, 0f, 5f * Time.deltaTime);
            _warnTimer = Mathf.Max(0f, _warnTimer - Time.deltaTime);

            // Lightning lights the cloud from inside.
            Color cloud = Color.Lerp(Color.white, new Color(2.4f, 2.6f, 3.2f, 1f), _lightning);
            for (int i = 0; i < Heights.Length; i++)
            {
                Color layer = cloud * (0.75f + 0.35f * i); // lighter toward the top
                layer.a = 1f;
                _block.SetColor(BaseColor, layer);
                _block.SetVector(BaseMapSt, new Vector4(Width / MetresPerTile, 1f, (player.x / MetresPerTile + time * Speeds[i]) % 1f, 0f));
                _wall[i].SetPropertyBlock(_block);
                _ring[i].enabled = ring;
                if (!ring) continue;
                _block.SetVector(BaseMapSt, new Vector4(5f, 1f, (time * Speeds[i]) % 1f, 0f));
                _ring[i].SetPropertyBlock(_block);
            }

            bool blink = _warnTimer > 0f && Mathf.Repeat(time * 8f, 1f) < 0.5f;
            float pulse = 0.75f + 0.25f * Mathf.Sin(time * 5.5f);
            _block.Clear();
            _block.SetColor(BaseColor, blink ? Color.white : new Color(0.95f * pulse, 0.16f * pulse, 0.3f * pulse, 1f));
            _wallEdge.SetPropertyBlock(_block);
            _ringEdge.enabled = ring;
            if (ring)
            {
                _ringEdge.SetPropertyBlock(_block);
                if (Mathf.Abs(radius - _drawnRadius) > 0.02f) ShapeRing(radius);
                foreach (MeshRenderer part in _ring) part.transform.position = new Vector3(center.x, 0f, center.z);
                _ringEdge.transform.position = new Vector3(center.x, 0f, center.z);
            }

            _rain.transform.position = player + new Vector3(0f, 7f, -1f);
            ParticleSystem.EmissionModule emission = _rain.emission;
            emission.rateOverTime = Mathf.Lerp(0f, 110f, danger);
            if (_wind != null) _wind.volume = Mathf.Lerp(0.06f, 0.6f, danger);
            if (_camera != null) _camera.LookBack = ring ? 0f : Mathf.InverseLerp(9f, 5f, edge);
        }

        private void ShapeRing(float radius)
        {
            _drawnRadius = radius;
            for (int i = 0; i < _ringMeshes.Length; i++) SetRing(_ringMeshes[i], radius + Setbacks[i], radius + Setbacks[i] + Depth, Heights[i]);
            SetRing(_ringEdgeMesh, radius - 0.15f, radius + 0.15f, 0.14f);
        }

        private void SetRing(Mesh mesh, float inner, float outer, float height)
        {
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                var direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                _ringVertices[i * 2] = direction * inner + Vector3.up * height;
                _ringVertices[i * 2 + 1] = direction * outer + Vector3.up * height;
            }
            mesh.vertices = _ringVertices;
            mesh.RecalculateBounds();
        }

        private MeshRenderer Part(string partName, Mesh mesh, Material material)
        {
            var obj = new GameObject(partName, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(transform, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer part = obj.GetComponent<MeshRenderer>();
            part.sharedMaterial = material;
            part.shadowCastingMode = ShadowCastingMode.Off;
            part.receiveShadows = false;
            return part;
        }

        // Lies flat, its front edge (v = 1) on the storm's line.
        private static Mesh WallMesh() => Flat(-Width * 0.5f, Width * 0.5f, -Depth, 0f);
        private static Mesh EdgeMesh() => Flat(-Width * 0.5f, Width * 0.5f, -0.15f, 0.15f);

        private static Mesh Flat(float x0, float x1, float z0, float z1)
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh RingMesh()
        {
            var uv = new Vector2[(Segments + 1) * 2];
            var triangles = new int[Segments * 6];
            for (int i = 0; i <= Segments; i++)
            {
                uv[i * 2] = new Vector2((float)i / Segments, 1f);
                uv[i * 2 + 1] = new Vector2((float)i / Segments, 0f);
                if (i == Segments) break;
                int t = i * 6, v = i * 2;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }
            var mesh = new Mesh { vertices = new Vector3[(Segments + 1) * 2], uv = uv, triangles = triangles };
            mesh.MarkDynamic();
            return mesh;
        }

        private AudioSource Source(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            if (loop && clip != null) source.Play();
            return source;
        }

        private ParticleSystem CreateRain()
        {
            var obj = new GameObject("Rain", typeof(ParticleSystem));
            obj.transform.SetParent(transform, false);
            obj.transform.rotation = Quaternion.Euler(80f, 0f, 0f); // falls, driven a little northward
            ParticleSystem rain = obj.GetComponent<ParticleSystem>();

            ParticleSystem.MainModule main = rain.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.5f;
            main.startSpeed = 16f;
            main.startSize = 0.035f;
            main.startColor = new Color(0.65f, 0.75f, 0.95f, 0.45f);
            main.maxParticles = 80;

            ParticleSystem.ShapeModule shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 13f, 0.1f);

            ParticleSystemRenderer look = obj.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.lengthScale = 1f;
            look.velocityScale = 0.05f;
            look.sharedMaterial = rainMaterial;
            look.shadowCastingMode = ShadowCastingMode.Off;
            return rain;
        }
    }
}
