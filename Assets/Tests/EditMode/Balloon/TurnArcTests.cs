using System.Collections.Generic;
using BalloonParty.Balloon.Formation;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    [TestFixture]
    public class TurnArcTests
    {
        private const int Steps = 6;
        private const float Tolerance = 1e-4f;

        private static readonly Vector3 Pivot = new(1f, 2f, 0f);

        [Test]
        public void Points_EndOnTheTarget_AfterStepsPoints()
        {
            var points = new List<Vector3>();
            var to = Pivot + At(60f, 2f);

            TurnArc.Points(Pivot, Pivot + At(0f, 2f), to, Steps, points);

            Assert.AreEqual(Steps, points.Count);
            Assert.AreEqual(to, points[^1]);
        }

        [Test]
        public void Points_KeepTheirDistanceFromThePivot_RatherThanCuttingTheChord()
        {
            var points = new List<Vector3>();

            TurnArc.Points(Pivot, Pivot + At(0f, 2f), Pivot + At(60f, 2f), Steps, points);

            foreach (var point in points)
            {
                Assert.AreEqual(2f, (point - Pivot).magnitude, Tolerance);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Points_OfALinesMembersTurningTogether_StayOnOneLineThroughThePivot(bool clockwise)
        {
            // A line of five: two out on each side, each member turned 60 degrees the same way.
            var turn = clockwise ? -60f : 60f;
            var arcs = new List<List<Vector3>>();
            foreach (var (angle, distance) in new[] { (30f, 1f), (30f, 2f), (210f, 1f), (210f, 2f) })
            {
                var points = new List<Vector3>();
                TurnArc.Points(Pivot, Pivot + At(angle, distance), Pivot + At(angle + turn, distance), Steps, points);
                arcs.Add(points);
            }

            for (var step = 0; step < Steps; step++)
            {
                var along = (arcs[1][step] - Pivot).normalized;
                foreach (var arc in arcs)
                {
                    var offset = arc[step] - Pivot;
                    Assert.AreEqual(0f, (along.x * offset.y) - (along.y * offset.x), Tolerance, "step " + step);
                }
            }
        }

        [Test]
        public void Points_GoTheShortWayRound_AcrossTheAngleWrap()
        {
            var points = new List<Vector3>();

            TurnArc.Points(Pivot, Pivot + At(150f, 1f), Pivot + At(210f, 1f), Steps, points);

            foreach (var point in points)
            {
                Assert.Less((point - Pivot).x, 0f, "on the far side, never round through 0 degrees");
            }
        }

        [Test]
        public void Points_BetweenTwoDistances_ChangeTheDistanceEvenly()
        {
            var points = new List<Vector3>();

            TurnArc.Points(Pivot, Pivot + At(0f, 1f), Pivot + At(60f, 1.6f), Steps, points);

            for (var step = 1; step <= Steps; step++)
            {
                Assert.AreEqual(1f + (0.6f * step / Steps), (points[step - 1] - Pivot).magnitude, Tolerance);
            }
        }

        [Test]
        public void Length_IsTheAngleTimesTheDistance_TwiceAsLongTwiceAsFarOut()
        {
            var near = TurnArc.Length(Pivot, Pivot + At(0f, 1f), Pivot + At(60f, 1f));
            var far = TurnArc.Length(Pivot, Pivot + At(0f, 2f), Pivot + At(60f, 2f));

            Assert.AreEqual(Mathf.PI / 3f, near, Tolerance);
            Assert.AreEqual(2f * near, far, Tolerance);
        }

        private static Vector3 At(float degrees, float distance)
        {
            var radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * distance;
        }
    }
}
