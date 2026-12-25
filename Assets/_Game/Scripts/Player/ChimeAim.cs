using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Player
{
    /// <summary>The preview of a throw: a parabola, an arrow head where it lands and the hearing radius.</summary>
    public class ChimeAim
    {
        private const int ArcPoints = 24;
        private const int RingPoints = 48;
        public const float ArcHeight = 2.6f;

        private readonly LineRenderer _arc;
        private readonly LineRenderer _head;
        private readonly LineRenderer _ring;

        public ChimeAim(Material material)
        {
            _arc = Line("ChimeArc", material, ArcPoints, 0.16f, false);
            _head = Line("ChimeArrowHead", material, 3, 0.22f, false);
            _ring = Line("ChimeRadius", material, RingPoints, 0.09f, true);
            Hide();
        }

        public static Vector3 Arc(Vector3 from, Vector3 to, float t) =>
            Vector3.Lerp(from, to, t) + Vector3.up * (ArcHeight * 4f * t * (1f - t));

        public void Show(Vector3 from, Vector3 to, float radius)
        {
            for (int i = 0; i < ArcPoints; i++)
            {
                _arc.SetPosition(i, Arc(from, to, i / (ArcPoints - 1f)));
            }

            // Two barbs pointing back along the last stretch of the arc.
            Vector3 back = (Arc(from, to, 0.88f) - to).normalized;
            Vector3 side = Vector3.Cross(back, Vector3.up).normalized;
            _head.SetPosition(0, to + (back + side * 0.7f) * 0.6f);
            _head.SetPosition(1, to);
            _head.SetPosition(2, to + (back - side * 0.7f) * 0.6f);

            ShowRing(to, radius);
            _arc.enabled = true;
            _head.enabled = true;
        }

        public void ShowRing(Vector3 center, float radius)
        {
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPoints;
                _ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
            }
            _ring.enabled = true;
        }

        public void Hide()
        {
            if (_arc != null) _arc.enabled = false;
            if (_head != null) _head.enabled = false;
            if (_ring != null) _ring.enabled = false;
        }

        private static LineRenderer Line(string name, Material material, int points, float width, bool loop)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.loop = loop;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
