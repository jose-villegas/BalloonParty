using Baiyuandian.BounceLight;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Display;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Capabilities;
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

        [Test]
        public void Heart_GrowsAFilledRedLightThenContractsAndResets()
        {
            Assume.That(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null);
            var balloons = AssetDatabase.LoadAssetAtPath<BalloonsConfiguration>("Assets/Configuration/BalloonsConfiguration.asset");
            var settings = balloons.HeartPulse;
            var area = new Rect(-3f, -5f, 6f, 10f);
            var host = new GameObject("HeartPulseTest");
            try
            {
                using var field = new LightField(_settings);
                using var beat = new HeartPulse(null, balloons, field, host.AddComponent<SpeckField>());
                var heart = new HeartBalloonModel(new BalloonModelConfig(BalloonType.Heart));
                var hit = new ActorHitMessage(heart, Vector3.zero, Vector3.up, HitOutcome.Pop);
                beat.OnHit(hit);
                field.Tick(area, 1f, 1f);
                Assert.That(Read(field.FieldTexture, 0f, 0f).r, Is.Zero.Within(0.001f));

                beat.Advance(settings.ExpandSeconds);
                field.Tick(area, 1f, 1f);
                var center = Read(field.FieldTexture, 0f, 0f).r;
                var middle = Read(field.FieldTexture, settings.Radius * 0.5f, 0f).r;
                Assert.That(center, Is.GreaterThan(middle));
                Assert.That(middle, Is.GreaterThan(0f));
                var tint = Read((RenderTexture)Shader.GetGlobalTexture("_BL2D_FieldColorTex"), 0f, 0f);
                Assert.That(tint.r, Is.GreaterThan(0.95f));
                Assert.That(Mathf.Max(tint.g, tint.b), Is.LessThan(0.12f));

                beat.Advance(settings.ContractSeconds * 0.8f);
                field.Tick(area, 1f, 1f);
                Assert.That(Read(field.FieldTexture, 0f, 0f).r, Is.InRange(0.01f, center - 0.01f));
                Assert.That(Read(field.FieldTexture, settings.Radius * 0.5f, 0f).r, Is.Zero.Within(0.001f));
                beat.Advance(settings.ContractSeconds);
                field.Tick(area, 1f, 1f);
                Assert.That(Read(field.FieldTexture, 0f, 0f).r, Is.Zero.Within(0.001f));

                beat.OnHit(hit);
                beat.Advance(settings.ExpandSeconds);
                beat.ResetRun(1);
                field.Tick(area, 1f, 1f);
                Assert.That(Read(field.FieldTexture, 0f, 0f).r, Is.Zero.Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Ring_LightsOnlyTheMovingRimAndPullsFromBothSides()
        {
            Assume.That(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null);
            var area = new Rect(-3f, -5f, 6f, 10f);
            using var field = new LightField(_settings);
            using (var ring = new RingLight(field, Vector3.zero, new Color(1f, 0.6f, 0.2f), 0.6f, 1.5f))
            {
                ring.Set(1f, 2f);
                field.Tick(area, 1f, 1f);
                Assert.That(Read(field.FieldTexture, 1f, 0f).r, Is.GreaterThan(1f));

                ring.Set(2f, 2f);
                field.Tick(area, 1f, 1f);
                Assert.That(Read(field.FieldTexture, 1f, 0f).r, Is.Zero.Within(0.001f));
                Assert.That(Read(field.FieldTexture, 2f, 0f).r, Is.GreaterThan(1f));
                Assert.That(Read(field.FieldTexture, 0f, 2f).r, Is.GreaterThan(1f), "circular on a tall field");
                Assert.That(Read(field.FieldTexture, 1.8f, 0f).g, Is.GreaterThan(0.5f));
                Assert.That(Read(field.FieldTexture, 2.2f, 0f).g, Is.LessThan(0.5f));
                var tint = Read((RenderTexture)Shader.GetGlobalTexture("_BL2D_FieldColorTex"), 2f, 0f);
                Assert.That(tint.r, Is.GreaterThan(0.95f));
                Assert.That(tint.b, Is.EqualTo(0.2f).Within(0.02f));
            }

            field.Tick(area, 1f, 1f);
            Assert.That(Read(field.FieldTexture, 2f, 0f).r, Is.Zero.Within(0.001f));
        }

        [Test]
        public void Disco_LightsTheHeadsAndTheirEarlierPositionsButLeavesGaps()
        {
            Assume.That(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null);
            var area = new Rect(-3f, -5f, 6f, 10f);
            using var field = new LightField(_settings);
            using var ring = new RingLight(field, Vector3.zero, Color.white, 0.6f, 1.5f);
            ring.Set(2f, 2f);
            // A quarter turn at radius two puts the four heads on the axes. At radius one
            // they crossed the diagonals, far enough away to rule out the glow of the heads.
            ring.SetBeads(4, 0.125f, 0f, 2f);
            field.Tick(area, 1f, 1f);
            Assert.That(Read(field.FieldTexture, 2f, 0f).r, Is.GreaterThan(1f));
            Assert.That(Read(field.FieldTexture, 0f, 2f).r, Is.GreaterThan(1f));
            Assert.That(Read(field.FieldTexture, 1.414f, 1.414f).r, Is.Zero.Within(0.001f));
            Assert.That(Read(field.FieldTexture, 1f, 0f).r, Is.Zero.Within(0.001f));
            Assert.That(Read(field.FieldTexture, 0.707f, 0.707f).r, Is.InRange(0.05f, 0.5f));

            ring.SetBeads(0, 0f, 0f, 0f);
            field.Tick(area, 1f, 1f);
            Assert.That(Read(field.FieldTexture, 1.414f, 1.414f).r, Is.GreaterThan(1f));
            Assert.That(Read(field.FieldTexture, 0.707f, 0.707f).r, Is.Zero.Within(0.001f));
        }

        [Test]
        public void ShippedAccumulator_PreservesPointAndTaperedBeamLighting()
        {
            Assume.That(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null);
            var reference = Object.Instantiate(_settings);
            try
            {
                reference.AccumulateShader = Shader.Find("Hidden/BounceLight2D/FieldAccumulate");
                Assert.That(reference.AccumulateShader, Is.Not.Null);
                var original = RenderLights(reference);
                var actual = RenderLights(_settings);
                Assert.That(actual.Length, Is.EqualTo(original.Length));
                for (var i = 0; i < original.Length; i++)
                {
                    Assert.That(Vector4.Distance(original[i], actual[i]), Is.LessThan(0.005f));
                }
            }
            finally
            {
                Object.DestroyImmediate(reference);
            }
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

        private static Color[] RenderLights(BounceLightSettings settings)
        {
            using var field = new LightField(settings);
            field.RegisterLight(new FieldLight(Vector3.zero, 1.2f, 1f, new LightTint(Color.blue, 4)));
            field.RegisterLight(FieldLight.Segment(Vector3.left * 2f, Vector3.right * 2f,
                0.2f, 1.3f, new LightTint(Color.red, 8), 1.5f, 0.9f));
            field.RegisterLight(new FieldLight(Vector3.up, 2f, 0.6f));
            field.Tick(new Rect(-3f, -5f, 6f, 10f), 1f, 1f);
            var tint = (RenderTexture)Shader.GetGlobalTexture("_BL2D_FieldColorTex");
            return new[]
            {
                Read(field.FieldTexture, -1.5f, 0.3f), Read(field.FieldTexture, 1.5f, 0.3f),
                Read(field.FieldTexture, 0f, 0f), Read(field.FieldTexture, 0f, 0.6f),
                Read(tint, 0f, 0f), Read(tint, 0f, 0.6f), Read(tint, 1.5f, 0.3f)
            };
        }

        private static Color Read(RenderTexture source, float x, float y)
        {
            var previous = RenderTexture.active;
            var pixel = new Texture2D(1, 1, TextureFormat.RGBAHalf, false, true);
            try
            {
                RenderTexture.active = source;
                var col = Mathf.FloorToInt((0.5f + x / 6f) * source.width);
                var row = Mathf.FloorToInt((0.5f + y / 10f) * source.height);
                pixel.ReadPixels(new Rect(col, row, 1, 1), 0, 0);
                return pixel.GetPixel(0, 0);
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixel);
            }
        }

        private static Object SettingsOf(Component service)
        {
            return new SerializedObject(service).FindProperty("_settings").objectReferenceValue;
        }
    }
}
