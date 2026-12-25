using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// The flat warning shape drawn on the floor before an attack lands: a lane, a circle or a wedge.
    /// </summary>
    public class AttackTelegraph : MonoBehaviour
    {
        private const float Height = 0.08f;
        private const int Segments = 24;

        private static readonly int[] LaneTriangles = { 0, 1, 2, 0, 2, 3 };
        private static readonly int[] FanTriangles = BuildFanTriangles();

        private readonly Vector3[] _lane = new Vector3[4];
        private readonly Vector3[] _fan = new Vector3[Segments + 2];
        private readonly Vector3[] _band = new Vector3[(Segments + 1) * 2];
        private Mesh _mesh;
        private MeshRenderer _renderer;

        private static int[] BuildFanTriangles()
        {
            var triangles = new int[Segments * 3];
            for (int i = 0; i < Segments; i++)
            {
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            return triangles;
        }

        private static readonly int[] BandTriangles = BuildBandTriangles();

        private static int[] BuildBandTriangles()
        {
            var triangles = new int[Segments * 6];
            for (int i = 0; i < Segments; i++)
            {
                int at = i * 2, t = i * 6;
                triangles[t] = at;
                triangles[t + 1] = at + 1;
                triangles[t + 2] = at + 3;
                triangles[t + 3] = at;
                triangles[t + 4] = at + 3;
                triangles[t + 5] = at + 2;
            }
            return triangles;
        }

        public static AttackTelegraph Create(string name, Material material)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(AttackTelegraph));
            AttackTelegraph telegraph = obj.GetComponent<AttackTelegraph>();
            telegraph._mesh = new Mesh { name = name };
            obj.GetComponent<MeshFilter>().sharedMesh = telegraph._mesh;
            telegraph._renderer = obj.GetComponent<MeshRenderer>();
            telegraph._renderer.sharedMaterial = material;
            telegraph._renderer.shadowCastingMode = ShadowCastingMode.Off;
            telegraph._renderer.enabled = false;
            return telegraph;
        }

        public bool IsShown => _renderer != null && _renderer.enabled;

        public void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        public void Lane(Vector3 origin, Vector3 direction, float length, float width)
        {
            float half = width * 0.5f;
            _lane[0] = new Vector3(-half, 0f, 0f);
            _lane[1] = new Vector3(-half, 0f, length);
            _lane[2] = new Vector3(half, 0f, length);
            _lane[3] = new Vector3(half, 0f, 0f);
            _mesh.Clear();
            _mesh.vertices = _lane;
            _mesh.triangles = LaneTriangles;
            Show(origin, direction);
        }

        public void Wedge(Vector3 origin, Vector3 direction, float radius, float halfAngle)
        {
            for (int i = 0; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / Segments) * Mathf.Deg2Rad;
                _fan[i + 1] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            }
            _mesh.Clear();
            _mesh.vertices = _fan;
            _mesh.triangles = FanTriangles;
            Show(origin, direction);
        }

        public void Disc(Vector3 center, float radius) => Wedge(center, Vector3.forward, radius, 180f);

        /// <summary>Part of a ring: between two distances, so many degrees to either side of a direction.</summary>
        public void Band(Vector3 center, Vector3 direction, float inner, float outer, float halfAngle)
        {
            for (int i = 0; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / Segments) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                _band[i * 2] = way * inner;
                _band[i * 2 + 1] = way * outer;
            }
            _mesh.Clear();
            _mesh.vertices = _band;
            _mesh.triangles = BandTriangles;
            Show(center, direction);
        }

        private void Show(Vector3 origin, Vector3 direction)
        {
            direction.y = 0f;
            _mesh.RecalculateBounds();
            transform.SetPositionAndRotation(new Vector3(origin.x, Height, origin.z),
                direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction) : Quaternion.identity);
            _renderer.enabled = true;
        }
    }
}
