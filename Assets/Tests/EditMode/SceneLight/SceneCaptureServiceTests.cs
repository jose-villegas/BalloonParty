using System.Reflection;
using BalloonParty.Shared.SceneLight;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // When the scene capture is drawn and how large: the three things the game now sets from outside (the
    // resolution share, the refresh share and the pause). Awake and LateUpdate are called by hand, since edit mode
    // runs neither; no frame is drawn, as the capture camera is only enabled for the render phase.
    [TestFixture]
    public class SceneCaptureServiceTests
    {
        private const int Downscale = 4;

        // 100 seconds between captures, so the few milliseconds a frame adds mean nothing against a share of it.
        private const int FrameInterval = 6000;

        private GameObject _camera;
        private Light2DSettings _settings;
        private SceneCaptureService _capture;

        [SetUp]
        public void SetUp()
        {
            Assume.That(Screen.width >= 16 && Screen.height >= 16, "needs a screen to size from");
            _settings = ScriptableObject.CreateInstance<Light2DSettings>();
            _settings.CaptureDownscale = Downscale;
            _settings.CaptureFrameInterval = FrameInterval;
            _camera = new GameObject("SceneCaptureServiceTests", typeof(Camera));
            _capture = _camera.AddComponent<SceneCaptureService>();
            Field("_settings", _settings);
            Field("_capturedLayers", (LayerMask)1);
            Call("Awake");
            _capture.Acquire();
        }

        [TearDown]
        public void TearDown()
        {
            var texture = _capture != null ? _capture.CaptureTexture : null;
            Object.DestroyImmediate(_camera);
            if (texture != null)
            {
                texture.Release();
                Object.DestroyImmediate(texture);
            }

            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void TheResolutionScale_SizesTheCapture_AndAnotherOneSizesItAgain()
        {
            _capture.ResolutionScale = 0.5f;
            Render();
            Assert.That(_capture.CaptureTexture.width, Is.EqualTo((int)(Screen.width * 0.5f) / Downscale));
            Assert.That(_capture.CaptureTexture.height, Is.EqualTo((int)(Screen.height * 0.5f) / Downscale));

            _capture.ResolutionScale = 1f;
            Render();
            Assert.That(_capture.CaptureTexture.width, Is.EqualTo(Screen.width / Downscale));
        }

        [Test]
        public void APausedCapture_DrawsNothing_AndDrawsAgainWhenItIsLetGo()
        {
            _capture.Paused = true;
            Render();
            Assert.That(_capture.CaptureTexture, Is.Null);
            Assert.That(_capture.ContentVersion, Is.EqualTo(0));

            _capture.Paused = false;
            Render();
            Assert.That(_capture.CaptureTexture, Is.Not.Null);
        }

        [Test]
        public void TheRefreshScale_StretchesTheWait_NotJustTheNextOne()
        {
            _capture.SetRenderPhase(0.6f);

            _capture.RefreshScale = 2f;
            Call("LateUpdate");
            Assert.That(_capture.CaptureTexture, Is.Null, "60% of a wait of 1 is under the 2 it now takes");

            _capture.RefreshScale = 0.5f;
            Call("LateUpdate");
            Assert.That(_capture.CaptureTexture, Is.Not.Null, "and over the half it takes at the fastest");
        }

        [Test]
        public void ALongPause_IsNotFollowedByARunOfCaptures()
        {
            _capture.SetRenderPhase(50f);

            var captures = 0;
            for (var i = 0; i < 10; i++)
            {
                Call("LateUpdate");
                captures = _capture.ContentVersion;
            }

            Assert.That(captures, Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void WithNothingReadingIt_TheCaptureIsNotDrawn()
        {
            _capture.Release();

            Render();

            Assert.That(_capture.CaptureTexture, Is.Null);
        }

        // Puts the capture at the end of its wait and runs a frame.
        private void Render()
        {
            _capture.SetRenderPhase(1f);
            Call("LateUpdate");
        }

        private void Field(string name, object value)
        {
            typeof(SceneCaptureService)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_capture, value);
        }

        private void Call(string method)
        {
            typeof(SceneCaptureService)
                .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_capture, null);
        }
    }
}
