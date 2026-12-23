using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Lightweight pooled low-poly VFX helper (slash arcs, shadow puffs)
    /// designed for mobile URP without runtime Instantiate/Destroy churn.
    /// </summary>
    public static class CharacterVfxHelper
    {
        private static readonly Queue<SlashArcRunner> SlashPool = new Queue<SlashArcRunner>();
        private static readonly Queue<SmokePuffRunner> SmokePool = new Queue<SmokePuffRunner>();

        private static Material _cachedAdditiveMat;
        private static Material _cachedLitMat;
        private static Mesh _cachedCubeMesh;
        private static Mesh _cachedCrescentMesh;
        private static bool _sceneHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            SlashPool.Clear();
            SmokePool.Clear();
            _sceneHookRegistered = false;
        }

        private static void EnsureSceneHook()
        {
            if (_sceneHookRegistered)
            {
                return;
            }
            _sceneHookRegistered = true;
            SceneManager.sceneUnloaded += _ =>
            {
                SlashPool.Clear();
                SmokePool.Clear();
            };
        }

        public static void Prewarm(int slashCount = 3, int smokeCount = 6)
        {
            EnsureSceneHook();

            while (SlashPool.Count < slashCount)
            {
                SlashArcRunner runner = CreateSlashRunner();
                runner.gameObject.SetActive(false);
                SlashPool.Enqueue(runner);
            }

            while (SmokePool.Count < smokeCount)
            {
                SmokePuffRunner runner = CreateSmokeRunner();
                runner.gameObject.SetActive(false);
                SmokePool.Enqueue(runner);
            }
        }

        public static void SpawnSlashArc(Vector3 position, Quaternion rotation, Color color, float scale = 1.25f)
        {
            EnsureSceneHook();
            SlashArcRunner runner = null;
            while (SlashPool.Count > 0 && runner == null)
            {
                runner = SlashPool.Dequeue();
            }

            if (runner == null)
            {
                runner = CreateSlashRunner();
            }

            runner.transform.position = position + Vector3.up * 0.95f;
            runner.transform.rotation = rotation * Quaternion.Euler(0f, 0f, Random.Range(-22f, 22f));
            runner.gameObject.SetActive(true);
            runner.Play(color, scale);
        }

        public static void SpawnSmokePuff(Vector3 position, Color color, int count = 7, float radius = 0.45f)
        {
            EnsureSceneHook();
            SmokePuffRunner runner = null;
            while (SmokePool.Count > 0 && runner == null)
            {
                runner = SmokePool.Dequeue();
            }

            if (runner == null)
            {
                runner = CreateSmokeRunner();
            }

            runner.transform.position = position;
            runner.gameObject.SetActive(true);
            runner.Play(color, count, radius);
        }

        private static SlashArcRunner CreateSlashRunner()
        {
            GameObject fxRoot = new GameObject("VFX_SlashArc");
            SlashArcRunner runner = fxRoot.AddComponent<SlashArcRunner>();
            runner.Setup(GetCrescentMesh(), GetParticleMaterial(additive: true));
            return runner;
        }

        private static SmokePuffRunner CreateSmokeRunner()
        {
            GameObject fxRoot = new GameObject("VFX_SmokePuff");
            SmokePuffRunner runner = fxRoot.AddComponent<SmokePuffRunner>();
            runner.Setup(GetCubeMesh(), GetParticleMaterial(additive: false));
            return runner;
        }

        private static Mesh GetCubeMesh()
        {
            if (_cachedCubeMesh != null)
            {
                return _cachedCubeMesh;
            }

            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cachedCubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            return _cachedCubeMesh;
        }

        private static Mesh GetCrescentMesh()
        {
            if (_cachedCrescentMesh != null)
            {
                return _cachedCrescentMesh;
            }

            const int segments = 14;
            Mesh mesh = new Mesh { name = "SlashArcMesh" };
            Vector3[] verts = new Vector3[(segments + 1) * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float angle = Mathf.Lerp(-70f, 70f, u) * Mathf.Deg2Rad;
                float taper = Mathf.Sin(u * Mathf.PI);
                float innerR = 0.68f + (1f - taper) * 0.22f;
                float outerR = 1.05f;

                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);

                int idx = i * 2;
                verts[idx] = new Vector3(sin * innerR, 0f, cos * innerR);
                verts[idx + 1] = new Vector3(sin * outerR, 0f, cos * outerR);

                if (i < segments)
                {
                    int ti = i * 6;
                    tris[ti] = idx;
                    tris[ti + 1] = idx + 1;
                    tris[ti + 2] = idx + 2;
                    tris[ti + 3] = idx + 1;
                    tris[ti + 4] = idx + 3;
                    tris[ti + 5] = idx + 2;
                }
            }

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _cachedCrescentMesh = mesh;
            return _cachedCrescentMesh;
        }

        private static Material GetParticleMaterial(bool additive)
        {
            if (additive && _cachedAdditiveMat != null)
            {
                return _cachedAdditiveMat;
            }
            if (!additive && _cachedLitMat != null)
            {
                return _cachedLitMat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (additive)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f); // Additive
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                _cachedAdditiveMat = mat;
            }
            else
            {
                _cachedLitMat = mat;
            }

            return mat;
        }

        private sealed class SlashArcRunner : MonoBehaviour
        {
            private const float Duration = 0.22f;
            private float _elapsed;
            private float _baseScale;
            private Transform _arcTransform;
            private MaterialPropertyBlock _propBlock;
            private MeshRenderer _renderer;
            private Color _color;

            public void Setup(Mesh crescentMesh, Material mat)
            {
                _propBlock = new MaterialPropertyBlock();

                GameObject arcObj = new GameObject("Arc", typeof(MeshFilter), typeof(MeshRenderer));
                arcObj.transform.SetParent(transform, false);
                _arcTransform = arcObj.transform;

                arcObj.GetComponent<MeshFilter>().sharedMesh = crescentMesh;

                _renderer = arcObj.GetComponent<MeshRenderer>();
                _renderer.sharedMaterial = mat;
                _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
            }

            public void Play(Color color, float scale)
            {
                _color = color;
                _baseScale = scale;
                _elapsed = 0f;
                ApplyVisual(0f);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Duration);
                ApplyVisual(t);

                if (t >= 1f)
                {
                    gameObject.SetActive(false);
                    SlashPool.Enqueue(this);
                }
            }

            private void ApplyVisual(float t)
            {
                if (_arcTransform == null || _renderer == null)
                {
                    return;
                }

                float sweep = Mathf.Lerp(-55f, 65f, t);
                _arcTransform.localRotation = Quaternion.Euler(0f, sweep, 0f);
                float s = _baseScale * Mathf.Lerp(0.7f, 1.35f, t);
                _arcTransform.localScale = new Vector3(s, 1f, s);

                Color c = _color;
                c.a = Mathf.Lerp(0.95f, 0f, t * t);
                _propBlock.SetColor("_BaseColor", c);
                _renderer.SetPropertyBlock(_propBlock);
            }
        }

        private sealed class SmokePuffRunner : MonoBehaviour
        {
            private const int MaxPuffs = 10;
            private const float Duration = 0.45f;

            private Transform[] _puffs;
            private MeshRenderer[] _renderers;
            private Vector3[] _velocities;
            private float[] _startScales;
            private int _activeCount;
            private float _elapsed;
            private MaterialPropertyBlock _propBlock;

            public void Setup(Mesh mesh, Material mat)
            {
                _puffs = new Transform[MaxPuffs];
                _renderers = new MeshRenderer[MaxPuffs];
                _velocities = new Vector3[MaxPuffs];
                _startScales = new float[MaxPuffs];
                _propBlock = new MaterialPropertyBlock();

                for (int i = 0; i < MaxPuffs; i++)
                {
                    GameObject puff = new GameObject($"Puff_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                    puff.transform.SetParent(transform, false);
                    puff.GetComponent<MeshFilter>().sharedMesh = mesh;

                    MeshRenderer mr = puff.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;

                    _puffs[i] = puff.transform;
                    _renderers[i] = mr;
                }
            }

            public void Play(Color color, int count, float radius)
            {
                _activeCount = Mathf.Clamp(count, 1, MaxPuffs);
                _elapsed = 0f;
                _propBlock.SetColor("_BaseColor", color);

                for (int i = 0; i < MaxPuffs; i++)
                {
                    bool active = i < _activeCount;
                    _puffs[i].gameObject.SetActive(active);
                    if (!active)
                    {
                        continue;
                    }

                    _renderers[i].SetPropertyBlock(_propBlock);
                    float angle = (i / (float)_activeCount) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(0.1f, radius);
                    _puffs[i].localPosition = offset + Vector3.up * Random.Range(0.25f, 0.85f);
                    _puffs[i].localRotation = Random.rotation;

                    float s = Random.Range(0.16f, 0.32f);
                    _startScales[i] = s;
                    _puffs[i].localScale = Vector3.one * s;
                    _velocities[i] = offset.normalized * Random.Range(0.8f, 1.8f) + Vector3.up * Random.Range(1.0f, 2.2f);
                }
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Duration);

                for (int i = 0; i < _activeCount; i++)
                {
                    Transform p = _puffs[i];
                    if (p == null)
                    {
                        continue;
                    }

                    p.localPosition += _velocities[i] * Time.deltaTime;
                    p.Rotate(120f * Time.deltaTime, 90f * Time.deltaTime, 0f);
                    float scale = _startScales[i] * (1f - t * t);
                    p.localScale = Vector3.one * Mathf.Max(0.001f, scale);
                }

                if (t >= 1f)
                {
                    gameObject.SetActive(false);
                    SmokePool.Enqueue(this);
                }
            }
        }
    }
}
