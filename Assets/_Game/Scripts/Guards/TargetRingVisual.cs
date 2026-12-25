using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// A flat, pulsing ring: red under a guard about to be struck, gold under a champion, teal round the
    /// vent the player is hiding in.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TargetRingVisual : MonoBehaviour
    {
        [SerializeField] private float innerRadius = 0.65f;
        [SerializeField] private float outerRadius = 0.9f;
        [SerializeField] [Range(16, 48)] private int segments = 28;
        [SerializeField] private float groundOffsetY = 0.06f;
        [SerializeField] private float pulseSpeed = 8f;
        [SerializeField] private float pulseScaleAmount = 0.08f;

        private Mesh _ringMesh;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _baseScale = transform.localScale;
            MeshRenderer mr = GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            BuildRingMesh();
        }

        private void OnEnable()
        {
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseScaleAmount;
            transform.localScale = _baseScale * pulse;
        }

        private void OnDestroy()
        {
            if (_ringMesh != null)
            {
                Destroy(_ringMesh);
            }
        }

        private void BuildRingMesh()
        {
            _ringMesh = new Mesh { name = "TargetRingMesh" };
            int vertCount = (segments + 1) * 2;
            Vector3[] verts = new Vector3[vertCount];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                int idx = i * 2;
                verts[idx] = new Vector3(cos * innerRadius, groundOffsetY, sin * innerRadius);
                verts[idx + 1] = new Vector3(cos * outerRadius, groundOffsetY, sin * outerRadius);

                if (i < segments)
                {
                    // Clockwise seen from above; the other way round it faces the floor and is never drawn.
                    int t = i * 6;
                    tris[t] = idx;
                    tris[t + 1] = idx + 2;
                    tris[t + 2] = idx + 1;

                    tris[t + 3] = idx + 1;
                    tris[t + 4] = idx + 2;
                    tris[t + 5] = idx + 3;
                }
            }

            _ringMesh.vertices = verts;
            _ringMesh.triangles = tris;
            _ringMesh.RecalculateNormals();
            _ringMesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _ringMesh;
        }
    }
}
