using UnityEngine;

namespace BalloonParty.Balloon.Reward
{
    // The circle common to both foil shells, in a plane perpendicular to their centre line.
    internal struct WrapIntersection
    {
        internal readonly Vector2 Center;
        internal readonly float Radius;
        private readonly Vector2 _across;
        private readonly Vector2 _projection;
        private float _min;
        private float _max;

        internal bool Visible => _min < _max;

        private WrapIntersection(Vector2 center, float radius, Vector2 axis)
        {
            Center = center;
            Radius = radius;
            _across = new Vector2(-axis.y, axis.x);
            // Coplanar sprites see the circle edge-on. A small oblique projection keeps
            // both halves readable without changing either balloon's surface height.
            _projection = axis * 0.14f;
            _min = -1f;
            _max = 1f;
        }

        internal static bool TryCreate(Vector2 a, float radiusA, Vector2 b, float radiusB, out WrapIntersection ring)
        {
            ring = default;
            var delta = b - a;
            var sum = radiusA + radiusB;
            var difference = radiusA - radiusB;
            if (delta.sqrMagnitude <= difference * difference || delta.sqrMagnitude >= sum * sum)
            {
                return false;
            }

            var distance = delta.magnitude;
            var axis = delta / distance;
            var along = (difference * sum + delta.sqrMagnitude) / (2f * distance);
            var center = a + axis * along;
            var radius = Mathf.Sqrt(Mathf.Max(0f, radiusA * radiusA - along * along));
            ring = new WrapIntersection(center, radius, axis);
            return radius > 0f;
        }

        internal Vector3 Point(float angle)
        {
            var xy = Center + _across * (Radius * Mathf.Cos(angle));
            return new Vector3(xy.x, xy.y, Radius * Mathf.Sin(angle));
        }

        internal Vector2 Project(Vector3 point)
        {
            return (Vector2)point + _projection * point.z;
        }

        internal Vector2 Tangent(float angle)
        {
            return (_projection * Mathf.Cos(angle) - _across * Mathf.Sin(angle)).normalized;
        }

        // Squared distance to another centre is linear in cos(angle) on this circle.
        // Clip the buried arcs once per pair instead of testing every sample against the board.
        internal void Clip(Vector2 other, float radius)
        {
            var delta = Center - other;
            var clearance = delta.sqrMagnitude + Radius * Radius - radius * radius;
            var slope = 2f * Radius * Vector2.Dot(delta, _across);
            if (clearance >= Mathf.Abs(slope))
            {
                return;
            }

            if (clearance <= -Mathf.Abs(slope))
            {
                _max = _min;
            }
            else if (slope > 0f)
            {
                _min = Mathf.Max(_min, -clearance / slope);
            }
            else
            {
                _max = Mathf.Min(_max, -clearance / slope);
            }
        }

        internal float Coverage(float angle)
        {
            var side = Mathf.Cos(angle);
            var margin = Mathf.Min(side - _min, _max - side);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.Sin(angle), margin * 9f) * 5f);
        }
    }
}
