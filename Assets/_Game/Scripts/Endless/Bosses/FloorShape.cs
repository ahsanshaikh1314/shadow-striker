using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A patch of floor a boss is about to strike. The same numbers draw the warning and decide who is hit,
    /// so what is shown is what hurts: the middle of the body outside the shape is safe.
    /// </summary>
    public struct FloorShape
    {
        private enum Form { Lane, Wedge, Band }

        private Form _form;
        private Vector3 _forward;
        private float _reach;     // length of a lane, radius of the rest
        private float _inner;
        private float _width;
        private float _halfAngle;
        private System.Func<float, float> _clear;

        public Vector3 Origin { get; private set; }
        /// <summary>The way a lane or wedge points, and how far it goes.</summary>
        public Vector3 Forward => _forward;
        public float Length => _reach;

        public static FloorShape Lane(Vector3 origin, Vector3 direction, float length, float width) =>
            new FloorShape { _form = Form.Lane, Origin = origin, _forward = Flat(direction), _reach = length, _width = width };

        public static FloorShape Wedge(Vector3 origin, Vector3 direction, float radius, float halfAngle) =>
            new FloorShape { _form = Form.Wedge, Origin = origin, _forward = Flat(direction), _reach = radius, _halfAngle = halfAngle };

        public static FloorShape Disc(Vector3 centre, float radius) => Wedge(centre, Vector3.forward, radius, 180f);

        public static FloorShape Band(Vector3 centre, Vector3 direction, float inner, float outer, float halfAngle, System.Func<float, float> clear = null) =>
            new FloorShape { _form = Form.Band, _clear = clear, Origin = centre, _forward = Flat(direction), _inner = inner, _reach = outer, _halfAngle = halfAngle };

        public void Draw(AttackTelegraph telegraph)
        {
            switch (_form)
            {
                case Form.Lane: telegraph.Lane(Origin, _forward, _reach, _width); break;
                case Form.Wedge: telegraph.Wedge(Origin, _forward, _reach, _halfAngle); break;
                default: telegraph.Band(Origin, _forward, _inner, _reach, _halfAngle, _clear); break;
            }
        }

        public bool Covers(Vector3 point)
        {
            Vector3 offset = point - Origin;
            offset.y = 0f;
            if (_form == Form.Lane)
            {
                float along = Vector3.Dot(offset, _forward);
                return along >= 0f && along <= _reach && (offset - _forward * along).magnitude <= _width * 0.5f;
            }
            float distance = offset.magnitude;
            if (distance > _reach || (_form == Form.Band && distance < _inner)) return false;
            return _halfAngle >= 180f || distance < 0.01f || Vector3.Angle(_forward, offset) <= _halfAngle;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }
    }
}
