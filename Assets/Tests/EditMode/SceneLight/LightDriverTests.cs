using BalloonParty.Configuration;
using BalloonParty.Configuration.Effects;
using BalloonParty.Display;
using BalloonParty.Shared.Quality;
using BalloonParty.Shared.SceneLight;
using BalloonParty.Shared.TimeOfDay;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Tests.SceneLight
{
    // What the game hands the light, which has no game types of its own to read it from: the drivers carry the
    // graphics quality, the time of day and the screen to the capture, the bounce light and the field.
    [TestFixture]
    public class LightDriverTests
    {
        private static readonly int CloudGateId = Shader.PropertyToID("_CloudGateStrength");
        private static readonly int BoundsSizeId = Shader.PropertyToID("_SceneLightFieldBoundsSize");

        private float _cloudGate;
        private Vector4 _bounds;
        private GameObject _camera;
        private Light2DSettings _settings;
        private IGraphicsQuality _quality;
        private IGraphicsQualityTier _tier;

        [SetUp]
        public void SetUp()
        {
            _cloudGate = Shader.GetGlobalFloat(CloudGateId);
            _bounds = Shader.GetGlobalVector(BoundsSizeId);
            _tier = Substitute.For<IGraphicsQualityTier>();
            _quality = Substitute.For<IGraphicsQuality>();
            _quality.Tier.Returns(_tier);
            _settings = ScriptableObject.CreateInstance<Light2DSettings>();
            _settings.TexelsPerUnit = 8;
            _settings.ColorDownscale = 2;
            _settings.MaxLights = 32;
            _settings.AccumulationCeiling = 3f;
            _settings.DirectionResponse = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalFloat(CloudGateId, _cloudGate);
            Shader.SetGlobalVector(BoundsSizeId, _bounds);
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            BalloonParty.Cheats.CheatState.PerfOff = BalloonParty.Cheats.PerfOff.None;
#endif
            Object.DestroyImmediate(_camera);
            Object.DestroyImmediate(_settings);
        }

        // Two floats that are easy to hand to each other's property: the capture's size and how often it refreshes.
        [Test]
        public void TheCaptureDriver_GivesEachServiceItsOwnShareOfTheGamesState_AndFollowsIt()
        {
            _tier.ScreenBufferScale.Returns(0.5f);
            _tier.RefreshScale.Returns(3f);
            var light = Substitute.For<ISceneLightRuntime>();
            light.ShadowStrengthScale.Returns(1.7f);
            var gameSettings = Substitute.For<ISceneLightSettings>();
            gameSettings.CloudShadowGate.Returns(0.6f);
            var (capture, bounce) = CameraServices();

            var driver = new SceneCaptureDriver(capture, bounce, _quality, light, gameSettings);

            Assert.That(capture.ResolutionScale, Is.EqualTo(0.5f));
            Assert.That(capture.RefreshScale, Is.EqualTo(3f));
            Assert.That(bounce.ShadowStrengthScale, Is.EqualTo(1.7f));
            Assert.That(Shader.GetGlobalFloat(CloudGateId), Is.EqualTo(0.6f));

            _tier.ScreenBufferScale.Returns(1f);
            _tier.RefreshScale.Returns(1f);
            light.ShadowStrengthScale.Returns(1f);
            gameSettings.CloudShadowGate.Returns(0f);
            ((ILateTickable)driver).LateTick();

            Assert.That(capture.ResolutionScale, Is.EqualTo(1f), "a lower quality chosen mid-run reaches the capture");
            Assert.That(capture.RefreshScale, Is.EqualTo(1f));
            Assert.That(bounce.ShadowStrengthScale, Is.EqualTo(1f), "night's deeper shadows fade with the day");
            Assert.That(Shader.GetGlobalFloat(CloudGateId), Is.EqualTo(0f));
        }

#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
        [Test]
        public void TheCaptureDriver_StopsTheCapture_WhileTheProfilingSwitchIsOn_AndOnlyThen()
        {
            _tier.ScreenBufferScale.Returns(1f);
            _tier.RefreshScale.Returns(1f);
            var (capture, bounce) = CameraServices();
            var driver = new SceneCaptureDriver(
                capture, bounce, _quality, Substitute.For<ISceneLightRuntime>(), Substitute.For<ISceneLightSettings>());
            Assert.That(capture.Paused, Is.False);

            BalloonParty.Cheats.CheatState.PerfOff = BalloonParty.Cheats.PerfOff.Capture;
            ((ILateTickable)driver).LateTick();
            Assert.That(capture.Paused, Is.True);

            BalloonParty.Cheats.CheatState.PerfOff = BalloonParty.Cheats.PerfOff.Lens;
            ((ILateTickable)driver).LateTick();
            Assert.That(capture.Paused, Is.False, "another switch leaves the capture running");
        }
#endif

        // The cinematic zooms the camera; the field must stay the size of the view at rest, or it is built again on
        // every frame of the zoom.
        [Test]
        public void TheFieldDriver_CoversTheViewAtRest_AndTakesTheRefreshOfTheCurrentQuality()
        {
            Assume.That(LightPictures.CanDraw, "needs a graphics device");
            _tier.RefreshScale.Returns(3f);
            var display = Substitute.For<IGameDisplayConfiguration>();
            display.GetOrthogonalSize().Returns(5f);
            var field = new SceneLightFieldService(_settings);

            try
            {
                var driver = new SceneLightFieldDriver(field, display, _quality);
                Assert.That(field.RefreshScale, Is.EqualTo(3f), "before the first tick");

                _tier.RefreshScale.Returns(1f);
                ((ITickable)driver).Tick();

                Assert.That(field.RefreshScale, Is.EqualTo(1f));
                var covered = Shader.GetGlobalVector(BoundsSizeId);
                Assert.That(covered.y, Is.EqualTo(10f).Within(1e-3f), "twice the rest size, the view's height");
                Assert.That(covered.x, Is.EqualTo(10f * Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height))
                    .Within(1e-3f));
            }
            finally
            {
                field.Dispose();
            }
        }

        private (SceneCaptureService capture, ScreenSpaceLightService bounce) CameraServices()
        {
            _camera = new GameObject("LightDriverTests", typeof(Camera), typeof(SceneCaptureService),
                typeof(ScreenSpaceLightService));
            return (_camera.GetComponent<SceneCaptureService>(), _camera.GetComponent<ScreenSpaceLightService>());
        }
    }
}
