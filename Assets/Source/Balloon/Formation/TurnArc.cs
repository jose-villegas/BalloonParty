using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     The glide of a move that turns round a pivot (a spinner's member): an arc from where it starts to where it
    ///     lands, the short way round. Each point is the same share of the angle and of the change in distance on,
    ///     since a hex grid's slots two out need not stand exactly on the circle through those one out. Members of
    ///     one turn that run their arcs in the same time keep the line they make straight through the pivot.
    /// </summary>
    internal static class TurnArc
    {
        /// <summary>
        ///     Adds <paramref name="steps" /> points along the arc into <paramref name="into" />: the ones between
        ///     <paramref name="from" /> and <paramref name="to" />, then <paramref name="to" /> itself.
        /// </summary>
        internal static void Points(Vector3 pivot, Vector3 from, Vector3 to, int steps, List<Vector3> into)
        {
            var start = from - pivot;
            var end = to - pivot;
            var startAngle = Mathf.Atan2(start.y, start.x);
            var sweep = Sweep(start, end);
            for (var step = 1; step < steps; step++)
            {
                var share = step / (float)steps;
                var angle = startAngle + (sweep * share);
                var radius = Mathf.Lerp(start.magnitude, end.magnitude, share);
                into.Add(pivot + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, end.z));
            }

            into.Add(to);
        }

        /// <summary>How far the arc runs: its angle times the mean of its two distances from the pivot.</summary>
        internal static float Length(Vector3 pivot, Vector3 from, Vector3 to)
        {
            var start = from - pivot;
            var end = to - pivot;
            return Mathf.Abs(Sweep(start, end)) * (start.magnitude + end.magnitude) * 0.5f;
        }

        // The signed angle in radians from one offset to another, the short way round.
        private static float Sweep(Vector3 start, Vector3 end)
        {
            var from = Mathf.Atan2(start.y, start.x) * Mathf.Rad2Deg;
            var to = Mathf.Atan2(end.y, end.x) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(from, to) * Mathf.Deg2Rad;
        }
    }
}
