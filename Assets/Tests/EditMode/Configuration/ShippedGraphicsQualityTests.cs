using BalloonParty.Configuration;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UnityEditor;

namespace BalloonParty.Tests.Configuration
{
    /// <summary>
    ///     The shipped graphics qualities: High is the game as it is made, each step down costs no more than the one
    ///     above, and the devices the game is tuned on get High.
    /// </summary>
    [TestFixture]
    public class ShippedGraphicsQualityTests
    {
        private const string AssetPath = "Assets/Configuration/GraphicsQualitySettings.asset";

        private GraphicsQualitySettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<GraphicsQualitySettings>(AssetPath);
            Assert.That(_settings, Is.Not.Null, AssetPath);
        }

        [Test]
        public void High_IsTheGameAsItIsMade()
        {
            var high = _settings.TierFor(GraphicsQuality.High);

            Assert.That(high.RenderScale, Is.EqualTo(1f));
            Assert.That(high.MaxFrameRate, Is.EqualTo(0));
            Assert.That(high.ScreenBufferScale, Is.EqualTo(1f));
            Assert.That(high.RefreshScale, Is.EqualTo(1f));
            Assert.That(high.SpeckShare, Is.EqualTo(1f));
        }

        [TestCase((int)GraphicsQuality.Medium, (int)GraphicsQuality.High)]
        [TestCase((int)GraphicsQuality.Low, (int)GraphicsQuality.Medium)]
        public void AStepDown_CostsNoMore(int lower, int higher)
        {
            var low = _settings.TierFor((GraphicsQuality)lower);
            var high = _settings.TierFor((GraphicsQuality)higher);

            Assert.That(low.RenderScale, Is.LessThanOrEqualTo(high.RenderScale));
            Assert.That(low.ScreenBufferScale, Is.LessThanOrEqualTo(high.ScreenBufferScale));
            Assert.That(low.RefreshScale, Is.GreaterThanOrEqualTo(high.RefreshScale));
            Assert.That(low.SpeckShare, Is.LessThanOrEqualTo(high.SpeckShare));
            if (high.MaxFrameRate > 0)
            {
                Assert.That(low.MaxFrameRate, Is.InRange(1, high.MaxFrameRate));
            }
        }

        [Test]
        public void TheScreenBuffers_AreNoLargerThanTheCamerasDraw()
        {
            foreach (var quality in new[] { GraphicsQuality.Low, GraphicsQuality.Medium, GraphicsQuality.High })
            {
                var tier = _settings.TierFor(quality);
                Assert.That(tier.ScreenBufferScale, Is.LessThanOrEqualTo(tier.RenderScale), quality.ToString());
            }
        }

        [TestCase("Mali-G715", 11500, Description = "Pixel 9")]
        [TestCase("Adreno (TM) 750", 11500, Description = "Legion tablet")]
        public void TheDevicesTheGameIsTunedOn_GetHigh(string gpu, int memoryMb)
        {
            var device = new DeviceProfile(true, gpu, memoryMb, false);

            Assert.That(GraphicsQualityDetection.Pick(device, _settings), Is.EqualTo(GraphicsQuality.High));
        }
    }
}
