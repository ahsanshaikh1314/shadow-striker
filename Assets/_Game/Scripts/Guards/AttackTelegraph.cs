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

        private Mesh _mesh;
        private MeshRenderer _renderer;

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

        public void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        public void Lane(Vector3 origin, Vector3 direction, float length, float width)
        {
            float half = width * 0.5f;
            _mesh.Clear();
            _mesh.vertices = new[]
            {
                new Vector3(-half, 0f, 0f), new Vector3(-half, 0f, length),
                new Vector3(half, 0f, length), new Vector3(half, 0f, 0f)
            };
            _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            Show(origin, direction);
        }

        public void Wedge(Vector3 origin, Vector3 direction, float radius, float halfAngle)
        {
            var vertices = new Vector3[Segments + 2];
            var triangles = new int[Segments * 3];
            for (int i = 0; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / Segments) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            }
            for (int i = 0; i < Segments; i++)
            {
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.triangles = triangles;
            Show(origin, direction);
        }

        public void Disc(Vector3 center, float radius) => Wedge(center, Vector3.forward, radius, 180f);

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
