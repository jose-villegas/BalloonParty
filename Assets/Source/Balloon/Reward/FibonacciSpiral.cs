using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Balloon.Reward
{
    internal sealed class FibonacciSpiral
    {
        internal const int StepsPerQuarter = 24;

        private readonly List<Sample> _points = new(320);

        internal IReadOnlyList<Sample> Points => _points;

        internal void Build(float firstRadius, float reach, float seconds)
        {
            _points.Clear();
            var position = Vector2.zero;
            var normal = Vector2.up;
            var radius = Mathf.Max(0.001f, firstRadius);
            var previous = 0f;
            var distance = 0f;
            _points.Add(new Sample(position, normal, 0f));
            // Quarter circles share a tangent. Stop on the first sample past the diagonal,
            // so the path covers every launch position and rotation on this screen.
            while (position.sqrMagnitude < reach * reach)
            {
                var center = position + normal * radius;
                var start = normal;
                var step = Mathf.PI * 0.5f / StepsPerQuarter;
                for (var i = 1; i <= StepsPerQuarter; i++)
                {
                    normal = start * Mathf.Cos(step * i) + Vector2.Perpendicular(start) * Mathf.Sin(step * i);
                    position = center - normal * radius;
                    distance += step * radius;
                    _points.Add(new Sample(position, normal, distance));
                    if (position.sqrMagnitude >= reach * reach)
                    {
                        break;
                    }
                }

                (previous, radius) = (radius, previous + radius);
            }

            // Constant acceleration gives the tight inner turns time to read.
            for (var i = 1; i < _points.Count; i++)
            {
                var p = _points[i];
                _points[i] = new Sample(p.Position, p.Normal, seconds * Mathf.Sqrt(p.Time / distance));
            }
        }

        internal float LastExitTime(in Matrix4x4 localToWorld, Vector2 halfBounds)
        {
            // Work back from the end: a wide turn can bring an offscreen tip back across the board.
            // Clip the same straight segments PositionAt follows, including corner crossings where
            // neither endpoint is inside.
            Vector2 end = localToWorld.MultiplyPoint3x4(_points[^1].Position);
            for (var i = _points.Count - 2; i >= 0; i--)
            {
                Vector2 start = localToWorld.MultiplyPoint3x4(_points[i].Position);
                var enter = 0f;
                var exit = 1f;
                if (ClipAxis(start.x, end.x, halfBounds.x, ref enter, ref exit)
                    && ClipAxis(start.y, end.y, halfBounds.y, ref enter, ref exit))
                {
                    return Mathf.Lerp(_points[i].Time, _points[i + 1].Time, exit);
                }

                end = start;
            }

            return 0f;
        }

        internal Vector2 PositionAt(float time, ref int segment)
        {
            while (segment < _points.Count - 2 && _points[segment + 1].Time < time)
            {
                segment++;
            }

            var a = _points[segment];
            var b = _points[segment + 1];
            return Vector2.Lerp(a.Position, b.Position, Mathf.InverseLerp(a.Time, b.Time, time));
        }

        private static bool ClipAxis(float start, float end, float halfSize, ref float enter, ref float exit)
        {
            var delta = end - start;
            if (delta == 0f)
            {
                return Mathf.Abs(start) <= halfSize;
            }

            var a = (-halfSize - start) / delta;
            var b = (halfSize - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }

        internal readonly struct Sample
        {
            internal readonly Vector2 Position;
            internal readonly Vector2 Normal;
            internal readonly float Time;

            internal Sample(Vector2 position, Vector2 normal, float time)
            {
                Position = position;
                Normal = normal;
                Time = time;
            }
        }
    }
}
