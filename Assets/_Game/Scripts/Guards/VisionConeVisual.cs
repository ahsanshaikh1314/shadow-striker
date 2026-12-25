using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// Generates and updates a lightweight ground-projected vision cone mesh clipped by obstacles.
    /// Zero per-frame heap allocations.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class VisionConeVisual : MonoBehaviour
    {
        [SerializeField] private VisionSensor sensor;
        [SerializeField] [Range(8, 36)] private int rayCount = 20;
        [SerializeField] private float groundOffsetY = 0.05f;
        [SerializeField] private float raycastHeightY = 0.75f;
        [SerializeField] private float updateInterval = 0.066f;

        private Mesh _coneMesh;
        private MeshRenderer _meshRenderer;
        private Vector3[] _vertices;
        private int[] _triangles;
        private Vector2[] _uvs;
        private float _updateTimer;
        private bool _hasTriangles;

        private void Awake()
        {
            if (sensor == null)
            {
                sensor = GetComponentInParent<VisionSensor>();
            }

            _meshRenderer = GetComponent<MeshRenderer>();
            _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;

            AllocateMeshBuffers();
        }

        private void OnEnable()
        {
            _updateTimer = 0f;
            RebuildMesh();
        }

        private void LateUpdate()
        {
            if (sensor == null)
            {
                return;
            }

            _updateTimer -= Time.deltaTime;
            if (_updateTimer <= 0f)
            {
                _updateTimer = updateInterval;
                RebuildMesh();
            }
        }

        private void OnDestroy()
        {
            if (_coneMesh != null)
            {
                Destroy(_coneMesh);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_meshRenderer != null && _meshRenderer.enabled != visible)
            {
                _meshRenderer.enabled = visible;
            }
        }

        private void AllocateMeshBuffers()
        {
            _coneMesh = new Mesh { name = "VisionConeMesh" };
            _coneMesh.MarkDynamic();

            int vertexCount = rayCount + 2;
            _vertices = new Vector3[vertexCount];
            _uvs = new Vector2[vertexCount];
            _triangles = new int[rayCount * 3];

            _vertices[0] = new Vector3(0f, groundOffsetY, 0f);
            _uvs[0] = new Vector2(0.5f, 0f);

            for (int i = 0; i < rayCount; i++)
            {
                int triIdx = i * 3;
                _triangles[triIdx] = 0;
                _triangles[triIdx + 1] = i + 1;
                _triangles[triIdx + 2] = i + 2;
            }

            GetComponent<MeshFilter>().sharedMesh = _coneMesh;
        }

        private void RebuildMesh()
        {
            if (_coneMesh == null || sensor == null)
            {
                return;
            }

            float range = sensor.EffectiveVisionRange;
            float halfAngle = sensor.VisionHalfAngle;
            LayerMask obstacleMask = sensor.ObstacleLayerMask;

            Transform originTransform = sensor.transform;
            Vector3 rayOrigin = originTransform.position + Vector3.up * raycastHeightY;

            _vertices[0] = new Vector3(0f, groundOffsetY, 0f);

            for (int i = 0; i <= rayCount; i++)
            {
                float t = (float)i / rayCount;
                float angleDeg = Mathf.Lerp(-halfAngle, halfAngle, t);
                float angleRad = angleDeg * Mathf.Deg2Rad;

                Vector3 localDir = new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad));
                Vector3 worldDir = originTransform.TransformDirection(localDir);

                float dist = range;
                if (Physics.Raycast(rayOrigin, worldDir, out RaycastHit hit, range, obstacleMask, QueryTriggerInteraction.Ignore))
                {
                    dist = hit.distance;
                }

                _vertices[i + 1] = new Vector3(localDir.x * dist, groundOffsetY, localDir.z * dist);
                _uvs[i + 1] = new Vector2(t, dist / Mathf.Max(0.01f, range));
            }

            _coneMesh.vertices = _vertices;
            _coneMesh.uv = _uvs;
            if (!_hasTriangles)
            {
                _coneMesh.triangles = _triangles; // never changes, and the material is unlit: no normals
                _hasTriangles = true;
            }
            _coneMesh.RecalculateBounds();
        }
    }
}
