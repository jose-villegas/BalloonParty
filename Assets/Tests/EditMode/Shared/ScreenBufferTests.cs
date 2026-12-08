using BalloonParty.Configuration;
using BalloonParty.Shared.Quality;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Shared
{
    /// <summary>
    ///     The size of a screen-wide buffer at a downscale: High (and no quality at all) keeps the screen's size over
    ///     the downscale as it always was, a lower tier shrinks it, and it never reaches zero.
    /// </summary>
    [TestFixture]
    public class ScreenBufferTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void FullShare_IsTheScreenOverTheDownscale_AsItAlwaysWas(int downscale)
        {
            var size = ScreenBuffer.Size(downscale, QualityOf(1f));

            Assert.That(size, Is.EqualTo(new Vector2Int(Mathf.Max(1, Screen.width / downscale),
                Mathf.Max(1, Screen.height / downscale))));
        }

        [Test]
        public void NoQuality_IsTheFullShare()
        {
            Assert.That(ScreenBuffer.Size(2, null), Is.EqualTo(ScreenBuffer.Size(2, QualityOf(1f))));
        }

        [Test]
        public void HalfShare_HalvesTheBuffer_WithinARoundingStep()
        {
            var full = ScreenBuffer.Size(1, QualityOf(1f));
            var half = ScreenBuffer.Size(1, QualityOf(0.5f));

            Assert.That(half.x, Is.EqualTo(full.x / 2).Within(1));
            Assert.That(half.y, Is.EqualTo(full.y / 2).Within(1));
        }

        [Test]
        public void ADownscaleBelowOne_IsTakenAsOne()
        {
            Assert.That(ScreenBuffer.Size(0, QualityOf(1f)), Is.EqualTo(ScreenBuffer.Size(1, QualityOf(1f))));
            Assert.That(ScreenBuffer.Size(-3, QualityOf(1f)), Is.EqualTo(ScreenBuffer.Size(1, QualityOf(1f))));
        }

        [Test]
        public void ATinyShare_NeverMakesAnEmptyBuffer()
        {
            var size = ScreenBuffer.Size(8, QualityOf(0.0001f));

            Assert.That(size.x, Is.GreaterThanOrEqualTo(1));
            Assert.That(size.y, Is.GreaterThanOrEqualTo(1));
        }

        private static IGraphicsQuality QualityOf(float screenBufferScale)
        {
            var tier = Substitute.For<IGraphicsQualityTier>();
            tier.ScreenBufferScale.Returns(screenBufferScale);
            var quality = Substitute.For<IGraphicsQuality>();
            quality.Tier.Returns(tier);
            return quality;
        }
    }
}
