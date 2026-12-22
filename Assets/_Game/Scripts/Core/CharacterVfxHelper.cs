using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// Lightweight procedural low-poly VFX helper (slash arcs, shadow puffs, hit sparks)
    /// designed for mobile URP without external particle texture dependencies.
    /// </summary>
    public static class CharacterVfxHelper
    {
        private static Material _cachedAdditiveMat;
        private static Material _cachedLitMat;
        private static Mesh _cachedCubeMesh;

        public static void SpawnSlashArc(Vector3 position, Quaternion rotation, Color color, float scale = 1.25f)
        {
            GameObject fxRoot = new GameObject("VFX_SlashArc");
            fxRoot.transform.position = position + Vector3.up * 0.95f;
            fxRoot.transform.rotation = rotation * Quaternion.Euler(0f, 0f, Random.Range(-22f, 22f));

            SlashArcRunner runner = fxRoot.AddComponent<SlashArcRunner>();
            runner.Initialize(color, scale, GetParticleMaterial(additive: true));
        }

        public static void SpawnSmokePuff(Vector3 position, Color color, int count = 7, float radius = 0.45f)
        {
            Mesh mesh = GetCubeMesh();
            Material mat = GetParticleMaterial(additive: false);

            GameObject fxRoot = new GameObject("VFX_SmokePuff");
            fxRoot.transform.position = position;
            SmokePuffRunner runner = fxRoot.AddComponent<SmokePuffRunner>();
            runner.Initialize(mesh, mat, color, count, radius);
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
            private float _elapsed;
            private const float Duration = 0.22f;
            private float _baseScale;
            private Transform _arcTransform;
            private MaterialPropertyBlock _propBlock;
            private MeshRenderer _renderer;
            private Color _color;

            public void Initialize(Color color, float scale, Material mat)
            {
                _color = color;
                _baseScale = scale;
                _propBlock = new MaterialPropertyBlock();

                GameObject arcObj = new GameObject("Arc", typeof(MeshFilter), typeof(MeshRenderer));
                arcObj.transform.SetParent(transform, false);
                _arcTransform = arcObj.transform;

                MeshFilter mf = arcObj.GetComponent<MeshFilter>();
                mf.sharedMesh = BuildCrescentMesh();

                _renderer = arcObj.GetComponent<MeshRenderer>();
                _renderer.sharedMaterial = mat;
                _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _renderer.receiveShadows = false;

                ApplyVisual(0f);
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Duration);
                ApplyVisual(t);

                if (t >= 1f)
                {
                    Destroy(gameObject);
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

            private static Mesh BuildCrescentMesh()
            {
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
                return mesh;
            }
        }

        private sealed class SmokePuffRunner : MonoBehaviour
        {
            private Transform[] _puffs;
            private Vector3[] _velocities;
            private float[] _startScales;
            private float _elapsed;
            private const float Duration = 0.45f;

            public void Initialize(Mesh mesh, Material mat, Color color, int count, float radius)
            {
                _puffs = new Transform[count];
                _velocities = new Vector3[count];
                _startScales = new float[count];

                MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
                propBlock.SetColor("_BaseColor", color);

                for (int i = 0; i < count; i++)
                {
                    GameObject puff = new GameObject($"Puff_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                    puff.transform.SetParent(transform, false);
                    puff.GetComponent<MeshFilter>().sharedMesh = mesh;

                    MeshRenderer mr = puff.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.SetPropertyBlock(propBlock);

                    float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(0.1f, radius);
                    puff.transform.localPosition = offset + Vector3.up * Random.Range(0.25f, 0.85f);
                    puff.transform.localRotation = Random.rotation;

                    float s = Random.Range(0.16f, 0.32f);
                    _startScales[i] = s;
                    puff.transform.localScale = Vector3.one * s;

                    _puffs[i] = puff.transform;
                    _velocities[i] = offset.normalized * Random.Range(0.8f, 1.8f) + Vector3.up * Random.Range(1.0f, 2.2f);
                }
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Duration);

                for (int i = 0; i < _puffs.Length; i++)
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
                    Destroy(gameObject);
                }
            }
        }
    }
}
