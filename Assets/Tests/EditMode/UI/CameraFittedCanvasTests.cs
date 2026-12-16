using BalloonParty.UI;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.UI
{
    [TestFixture]
    public class CameraFittedCanvasTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly Vector2 Reference = new(225f, 400f);

        [Test]
        public void CanvasSize_ScreenOfTheReferenceShape_IsTheReference()
        {
            var size = CameraFittedCanvas.CanvasSize(new Vector2(1080f, 1920f), Reference, 0.5f);

            Assert.AreEqual(Reference.x, size.x, Tolerance);
            Assert.AreEqual(Reference.y, size.y, Tolerance);
        }

        [Test]
        public void CanvasSize_MatchingWidth_KeepsTheReferenceWidth()
        {
            var size = CameraFittedCanvas.CanvasSize(new Vector2(1080f, 2400f), Reference, 0f);

            Assert.AreEqual(225f, size.x, Tolerance);
            Assert.AreEqual(500f, size.y, Tolerance);
        }

        [Test]
        public void CanvasSize_MatchingHeight_KeepsTheReferenceHeight()
        {
            var size = CameraFittedCanvas.CanvasSize(new Vector2(1080f, 2400f), Reference, 1f);

            Assert.AreEqual(180f, size.x, Tolerance);
            Assert.AreEqual(400f, size.y, Tolerance);
        }

        [Test]
        public void CanvasSize_HalfwayMatch_ScalesByTheGeometricMeanOfBothFactors()
        {
            var size = CameraFittedCanvas.CanvasSize(new Vector2(1080f, 2400f), Reference, 0.5f);

            var factor = Mathf.Sqrt(1080f / 225f * (2400f / 400f));
            Assert.AreEqual(1080f / factor, size.x, Tolerance);
            Assert.AreEqual(2400f / factor, size.y, Tolerance);
        }

        [TestCase(9f / 21f)]
        [TestCase(9f / 16f)]
        [TestCase(3f / 4f)]
        public void LeastHeight_OnAScreenTallEnough_LeavesTheAuthoredMatch(float aspect)
        {
            var screen = new Vector2(1920f * aspect, 1920f);

            Assert.AreEqual(0.5f, CanvasLeastHeight.MatchFor(screen, Reference, 0.5f, 346f));
        }

        [TestCase(0.97f)]
        [TestCase(1f)]
        [TestCase(16f / 10f)]
        [TestCase(21f / 9f)]
        public void LeastHeight_OnASquarerScreen_KeepsTheCanvasThatTall(float aspect)
        {
            var screen = new Vector2(1920f * aspect, 1920f);

            var match = CanvasLeastHeight.MatchFor(screen, Reference, 0.5f, 346f);

            Assert.AreEqual(346f, CameraFittedCanvas.CanvasSize(screen, Reference, match).y, 0.1f);
        }
    }
}
