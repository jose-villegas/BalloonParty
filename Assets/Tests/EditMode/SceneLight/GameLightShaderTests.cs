using Baiyuandian.BounceLight;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // The two rules the game adds to the bounce light, through the shaders the shipped settings asset hands the
    // service: where a shadow lands, and what the overlay measures its bounce against and how bright it may lift a
    // frame. The generic shaders alone (BounceLightTests) can't show that these hooks are wired to the game's.
    [TestFixture]
    public class GameLightShaderTests
    {
        private const string SettingsPath = "Assets/Configuration/BounceLightSettings.asset";
        private const int Size = 64;
        private const float ViewHeight = 4f;
        private const float Reach = 1f;

        private static readonly int DirectionId = Shader.PropertyToID("_BL2D_MainDirection");
        private static readonly int ColorId = Shader.PropertyToID("_BL2D_MainColor");
        private static readonly int IntensityId = Shader.PropertyToID("_BL2D_MainIntensity");
        private static readonly int FieldOnId = Shader.PropertyToID("_BL2D_FieldOn");
        private static readonly int BoundsMinId = Shader.PropertyToID("_BL2D_FieldMin");
        private static readonly int BoundsSizeId = Shader.PropertyToID("_BL2D_FieldSize");
        private static readonly int CloudGateId = Shader.PropertyToID("_CloudGateStrength");
        private static readonly int CloudActiveId = Shader.PropertyToID("_BackgroundFieldActive");
        private static readonly int CloudTexId = Shader.PropertyToID("_BackgroundDensityTex");
        private static readonly int GroundCoverageId = Shader.PropertyToID("_GroundCoverage");
        private static readonly int GroundRevealId = Shader.PropertyToID("_GroundReveal");
        private static readonly int GroundReferenceId = Shader.PropertyToID("_GroundBounceReference");

        private static readonly Color Sky = new(0.4f, 0.5f, 0.6f);

        // A quarter of the view across, in its middle: from -0.5 to 0.5 world units.
        private static readonly Rect Middle = new(0.375f, 0.375f, 0.25f, 0.25f);

        private Vector4 _direction;
        private Color _color;
        private float _intensity;
        private float _fieldOn;
        private float _cloudGate;
        private float _cloudActive;
        private Texture _cloudTex;
        private float _groundCoverage;
        private Vector4 _groundReveal;
        private Color _groundReference;
        private Texture2D _clouds;
        private Material _gather;
        private Material _overlay;
        private RenderTexture _scene;
        private RenderTexture _raw;
        private RenderTexture _light;
        private RenderTexture _frame;

        [SetUp]
        public void SetUp()
        {
            Assume.That(LightPictures.CanDraw, "needs a graphics device");
            var settings = AssetDatabase.LoadAssetAtPath<BounceLightSettings>(SettingsPath);
            Assert.That(settings, Is.Not.Null, $"{SettingsPath} should load");

            _direction = Shader.GetGlobalVector(DirectionId);
            _color = Shader.GetGlobalColor(ColorId);
            _intensity = Shader.GetGlobalFloat(IntensityId);
            _fieldOn = Shader.GetGlobalFloat(FieldOnId);
            _cloudGate = Shader.GetGlobalFloat(CloudGateId);
            _cloudActive = Shader.GetGlobalFloat(CloudActiveId);
            _cloudTex = Shader.GetGlobalTexture(CloudTexId);
            _groundCoverage = Shader.GetGlobalFloat(GroundCoverageId);
            _groundReveal = Shader.GetGlobalVector(GroundRevealId);
            _groundReference = Shader.GetGlobalColor(GroundReferenceId);

            // Noon, the field off, no clouds and no ground: a test sets the one thing it is about.
            Shader.SetGlobalVector(DirectionId, Vector2.up);
            Shader.SetGlobalColor(ColorId, Color.white);
            Shader.SetGlobalFloat(IntensityId, 1f);
            Shader.SetGlobalFloat(FieldOnId, 0f);
            Shader.SetGlobalVector(BoundsMinId, new Vector4(-2f, -2f));
            Shader.SetGlobalVector(BoundsSizeId, new Vector4(4f, 4f));
            Shader.SetGlobalFloat(CloudGateId, 0f);
            Shader.SetGlobalFloat(CloudActiveId, 0f);
            Shader.SetGlobalFloat(GroundCoverageId, 0f);
            Shader.SetGlobalVector(GroundRevealId, Vector4.zero);

            _gather = new Material(settings.GatherShader);
            _overlay = new Material(settings.OverlayShader);
            _raw = Target();
            _light = Target();
            _frame = Target();
        }

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalVector(DirectionId, _direction);
            Shader.SetGlobalColor(ColorId, _color);
            Shader.SetGlobalFloat(IntensityId, _intensity);
            Shader.SetGlobalFloat(FieldOnId, _fieldOn);
            Shader.SetGlobalFloat(CloudGateId, _cloudGate);
            Shader.SetGlobalFloat(CloudActiveId, _cloudActive);
            Shader.SetGlobalTexture(CloudTexId, _cloudTex);
            Shader.SetGlobalFloat(GroundCoverageId, _groundCoverage);
            Shader.SetGlobalVector(GroundRevealId, _groundReveal);
            Shader.SetGlobalColor(GroundReferenceId, _groundReference);
            foreach (var made in new Object[] { _gather, _overlay, _scene, _raw, _light, _frame, _clouds })
            {
                Object.DestroyImmediate(made);
            }
        }

        // The cloud gate is how the sky keeps a shadow off bare sky; the ground, which has no clouds, must keep it.
        [TestCase(0f, 0f, 1f, false, TestName = "NoCloudAndNoGround_LosesTheShadow")]
        [TestCase(1f, 0f, 1f, true, TestName = "UnderACloud_KeepsTheShadow")]
        [TestCase(0f, 1f, 1f, true, TestName = "OnTheGround_KeepsTheShadow_WithNoCloud")]
        [TestCase(0f, 0f, 0f, true, TestName = "WithTheGateOff_KeepsTheShadow")]
        public void ABlocksShadow_LandsWhereTheGameLetsItLand(
            float cloudDensity, float groundCoverage, float gateStrength, bool lands)
        {
            _clouds = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            _clouds.SetPixel(0, 0, new Color(cloudDensity, cloudDensity, cloudDensity, 1f));
            _clouds.Apply();
            Shader.SetGlobalTexture(CloudTexId, _clouds);
            Shader.SetGlobalFloat(CloudActiveId, 1f);
            Shader.SetGlobalFloat(GroundCoverageId, groundCoverage);
            Shader.SetGlobalFloat(CloudGateId, gateStrength);

            Gather(Color.red);

            var shadow = LightPictures.Read(_light, 0.5f, 0.3f).a;
            if (lands)
            {
                Assert.That(shadow, Is.GreaterThan(0.3f));
            }
            else
            {
                Assert.That(shadow, Is.LessThan(0.02f));
            }
        }

        // The bounce is the scene's colour against what is behind it. On a ground level that is the grass, so open
        // grass is neutral and the sky's own colour is not.
        [Test]
        public void OnTheGround_TheBounceIsMeasuredAgainstTheGrass_AndInTheSkyAgainstTheSky()
        {
            var grass = new Color(0.4f, 0.5f, 0.6f);
            Shader.SetGlobalColor(GroundReferenceId, grass);
            Gather(grass, alphaZeroBlock: true);

            Shader.SetGlobalFloat(GroundCoverageId, 1f);
            Assert.That(Composite(0.4f, new Color(0.9f, 0.9f, 0.9f), 0.5f, 0.5f).g, Is.EqualTo(0.4f).Within(0.01f),
                "open grass is neutral, though the sky's colour is far from it");

            Shader.SetGlobalFloat(GroundCoverageId, 0f);
            Assert.That(Composite(0.4f, new Color(0.9f, 0.9f, 0.9f), 0.5f, 0.5f).g, Is.LessThan(0.37f),
                "the same picture in the sky is darker than the sky it is measured against");
        }

        // A balloon is the brightest thing under the overlay and must not bloom: at noon the overlay may lift it by 1.02
        // at most, however strong the bounce. The frame is half grey and the colour measured against black, so the
        // uncapped bounce would pass 1 and the cap is all that holds it to 0.51.
        [Test]
        public void TheOverlay_NeverLiftsAFramePastTheBloom_AtNoon()
        {
            _overlay.SetFloat("_BounceStrength", 2f);
            Gather(Sky, alphaZeroBlock: true);

            var lifted = Composite(0.5f, Color.black, 0.5f, 0.5f);

            Assert.That(lifted.r, Is.EqualTo(0.51f).Within(0.01f));
            Assert.That(lifted.g, Is.EqualTo(0.51f).Within(0.01f));
            Assert.That(lifted.b, Is.EqualTo(0.51f).Within(0.01f));
        }

        private static RenderTexture Target()
        {
            return new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
        }

        private void Gather(Color block, bool alphaZeroBlock = false)
        {
            Object.DestroyImmediate(_scene);
            _scene = LightPictures.SceneCopy(Size, Size, Sky, block, alphaZeroBlock ? Rect.zero : Middle);
            _gather.SetFloat("_TapStepScale", Reach / 8f / ViewHeight);
            _gather.SetFloat("_TapAspect", 1f);
            _gather.SetFloat("_SideAspect", 1f);
            _gather.SetVector("_LightMin", new Vector4(-2f, -2f));
            _gather.SetVector("_LightSize", new Vector4(4f, 4f));
            _gather.SetFloat("_TapDecay", 0.8f);
            _gather.SetFloat("_TapStart", 1f);
            _gather.SetFloat("_MipSpread", 0.3f);
            _gather.SetFloat("_ShadowMipSpread", 0.3f);
            _gather.SetFloat("_SecondaryWeight", 0.5f);
            Graphics.Blit(_scene, _raw, _gather, 0);
            Graphics.Blit(_raw, _light, _gather, 1);
        }

        // The overlay drawn over a frame of one grey, read back at a point.
        private Color Composite(float grey, Color ambient, float u, float v)
        {
            LightPictures.Fill(_frame, new Color(grey, grey, grey));
            _overlay.SetTexture("_LightTex", _light);

            // A blit's quad stands from 0 to 1 in the world.
            _overlay.SetVector("_LightMin", Vector4.zero);
            _overlay.SetVector("_LightSize", Vector4.one);
            _overlay.SetColor("_AmbientColor", ambient);
            _overlay.SetFloat("_MagnitudeRef", 1f);
            Graphics.Blit(null, _frame, _overlay, 0);
            return LightPictures.Read(_frame, u, v);
        }
    }
}
