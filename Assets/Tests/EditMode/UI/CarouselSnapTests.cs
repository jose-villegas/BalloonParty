using BalloonParty.UI;
using NUnit.Framework;

namespace BalloonParty.Tests.UI
{
    /// <summary>
    ///     The carousel's sums: rows 20 tall, 5 apart, under 10 of padding top and bottom, in a viewport 60 tall, so the
    ///     content is 10 + 3 x 20 + 2 x 5 + 10 = 90 tall and its rows' centres sit 20, 45 and 70 down from its top.
    /// </summary>
    [TestFixture]
    public class CarouselSnapTests
    {
        private const float Viewport = 60f;
        private const float Content = 90f;
        private static readonly float[] Centres = { -20f, -45f, -70f };

        [Test]
        public void OffsetFor_ScrollsARowsCentreToTheViewportsMiddle()
        {
            Assert.That(CarouselSnap.OffsetFor(Centres[1], Viewport, Content), Is.EqualTo(15f));
        }

        [Test]
        public void OffsetFor_KeepsWithinTheScrollsEnds()
        {
            Assert.That(CarouselSnap.OffsetFor(Centres[0], Viewport, Content), Is.EqualTo(0f),
                "the first row can't come lower than the top");
            Assert.That(CarouselSnap.OffsetFor(Centres[2], Viewport, Content), Is.EqualTo(30f),
                "the last row can't scroll the content past its bottom");
        }

        [Test]
        public void OffsetFor_AContentShorterThanTheViewport_StaysAtTheTop()
        {
            Assert.That(CarouselSnap.OffsetFor(-20f, Viewport, 40f), Is.EqualTo(0f));
        }

        [Test]
        public void Nearest_IsTheRowClosestToTheMiddle()
        {
            Assert.That(CarouselSnap.Nearest(Centres, 0f, Viewport), Is.EqualTo(0), "middle 30 down: row 0 at 20");
            Assert.That(CarouselSnap.Nearest(Centres, 14f, Viewport), Is.EqualTo(1), "middle 44 down: row 1 at 45");
            Assert.That(CarouselSnap.Nearest(Centres, 30f, Viewport), Is.EqualTo(2), "middle 60 down: row 2 at 70");
        }

        [Test]
        public void Nearest_OfNoRows_IsNone()
        {
            Assert.That(CarouselSnap.Nearest(new float[0], 0f, Viewport), Is.EqualTo(-1));
        }
    }
}
