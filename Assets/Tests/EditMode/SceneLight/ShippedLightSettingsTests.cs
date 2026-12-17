using Baiyuandian.BounceLight;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // The shipped light settings asset and what points at it. A shader the asset has lost is found by name in the
    // Editor and stripped from a device build, so the loss shows only on the device; the settings the camera has lost
    // turn the capture off with a warning.
    [TestFixture]
    public class ShippedLightSettingsTests
    {
        private const string SettingsPath = "Assets/Configuration/BounceLightSettings.asset";
        private const string CameraPath = "Assets/Prefabs/Game/Main Camera.prefab";

        private BounceLightSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<BounceLightSettings>(SettingsPath);
            Assert.That(_settings, Is.Not.Null, $"{SettingsPath} should load");
        }

        [Test]
        public void EveryShader_IsAssigned()
        {
            Assert.That(_settings.AccumulateShader, Is.Not.Null, "the field's accumulate");
            Assert.That(_settings.GradientShader, Is.Not.Null, "the field's gradient");
            Assert.That(_settings.GatherShader, Is.Not.Null, "the bounce light's gather");
            Assert.That(_settings.OverlayShader, Is.Not.Null, "the bounce light's overlay");
        }

        // The package switches this keyword on for phones. A shader without it still draws, at the desktop's cost.
        [Test]
        public void TheGamesGather_HasTheLowCostMode()
        {
            Assert.That(_settings.GatherShader.keywordSpace.FindKeyword("BL2D_LOW_QUALITY").isValid, Is.True);
        }

        // The game's camera never scrolls, and a moving one's margin would draw a copy half as large again.
        [Test]
        public void TheCamera_IsOneThatNeverMoves()
        {
            Assert.That(_settings.MovingCamera, Is.False);
        }

        // The generic shaders run without the game's rules (the meadow, the cloud gate, the cap on a balloon's lift)
        // and look right in a still, so only the names show that these are the game's.
        [Test]
        public void TheBounceLight_RunsOnTheGamesShaders_NotTheGenericOnes()
        {
            Assert.That(_settings.GatherShader.name, Is.EqualTo("Hidden/BalloonParty/Display/ScreenSpaceLightSmear"));
            Assert.That(_settings.OverlayShader.name, Is.EqualTo("BalloonParty/Display/ScreenSpaceLightOverlay"));
        }

        [Test]
        public void TheMainCameraServices_ShareTheShippedSettings()
        {
            var camera = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPath);
            Assert.That(camera, Is.Not.Null, $"{CameraPath} should load");

            var capture = camera.GetComponentInChildren<SceneCapture>(true);
            var bounce = camera.GetComponentInChildren<BounceLight2D>(true);

            Assert.That(capture, Is.Not.Null);
            Assert.That(bounce, Is.Not.Null);
            Assert.That(SettingsOf(capture), Is.SameAs(_settings), "the capture");
            Assert.That(SettingsOf(bounce), Is.SameAs(_settings), "the bounce light");
        }

        private static Object SettingsOf(Component service)
        {
            return new SerializedObject(service).FindProperty("_settings").objectReferenceValue;
        }
    }
}
