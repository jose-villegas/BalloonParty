using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // What the bounce light makes of a scene with one block in it: where its shadow and its colour land, and what
    // the overlay does to the frame.
    [TestFixture]
    public class BounceLightTests
    {
        private const int Size = 64;
        private const float ViewHeight = 4f;
        private const float Reach = 1f;

        private static readonly int DirectionId = Shader.PropertyToID("_SceneLightDir");
        private static readonly int ColorId = Shader.PropertyToID("_SceneLightColor");
        private static readonly int IntensityId = Shader.PropertyToID("_SceneLightIntensity");
        private static readonly int FieldOnId = Shader.PropertyToID("_SceneLightFieldOn");
        private static readonly int BoundsMinId = Shader.PropertyToID("_SceneLightFieldBoundsMin");
        private static readonly int BoundsSizeId = Shader.PropertyToID("_SceneLightFieldBoundsSize");

        private static readonly Color Sky = new(0.4f, 0.5f, 0.6f);

        // A quarter of the view across, in its middle: from -0.5 to 0.5 world units.
        private static readonly Rect Middle = new(0.375f, 0.375f, 0.25f, 0.25f);

        private Vector4 _direction;
        private Color _color;
        private float _intensity;
        private float _fieldOn;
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
            _direction = Shader.GetGlobalVector(DirectionId);
            _color = Shader.GetGlobalColor(ColorId);
            _intensity = Shader.GetGlobalFloat(IntensityId);
            _fieldOn = Shader.GetGlobalFloat(FieldOnId);
            Shader.SetGlobalColor(ColorId, Color.white);
            Shader.SetGlobalFloat(IntensityId, 1f);
            Shader.SetGlobalFloat(FieldOnId, 0f);
            Shader.SetGlobalVector(BoundsMinId, new Vector4(-2f, -2f));
            Shader.SetGlobalVector(BoundsSizeId, new Vector4(4f, 4f));
            LightFrom(Vector2.up);

            _gather = new Material(Shader.Find("Hidden/BalloonParty/Display/ScreenSpaceLightSmear"));
            _overlay = new Material(Shader.Find("BalloonParty/Display/ScreenSpaceLightOverlay"));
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
            foreach (var made in new Object[] { _gather, _overlay, _scene, _raw, _light, _frame })
            {
                Object.DestroyImmediate(made);
            }
        }

        [Test]
        public void ABlocksShadow_FallsAwayFromTheLight()
        {
            Gather(Color.red);

            Assert.That(Light(0.5f, 0.3f).a, Is.GreaterThan(0.3f), "just below it, the light above");
            Assert.That(Light(0.5f, 0.7f).a, Is.LessThan(0.02f), "above it");
            Assert.That(Light(0.2f, 0.5f).a, Is.LessThan(0.02f), "beside it");

            LightFrom(Vector2.right);
            Gather(Color.red);

            Assert.That(Light(0.3f, 0.5f).a, Is.GreaterThan(0.3f), "left of it, the light now from the right");
            Assert.That(Light(0.5f, 0.3f).a, Is.LessThan(0.02f), "below it");
        }

        [Test]
        public void ABlock_DoesNotShadowItself()
        {
            Gather(Color.red);

            Assert.That(Light(0.5f, 0.5f).a, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void AShadow_EndsAtItsReach()
        {
            Gather(Color.red);

            // The block's lower edge is at -0.5, so the last of a 1-unit shadow is at -1.5: v = 0.125.
            Assert.That(Light(0.5f, 0.04f).a, Is.LessThan(0.02f));
        }

        [Test]
        public void OpenScene_HasNoShadow_AndOnlyTheSkysColour()
        {
            Gather(Sky, alphaZeroBlock: true);

            var open = Light(0.5f, 0.5f);

            Assert.That(open.a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(open.r, Is.EqualTo(Sky.r).Within(0.01f));
            Assert.That(open.b, Is.EqualTo(Sky.b).Within(0.01f));
        }

        [Test]
        public void ABlock_LendsItsColourToWhatIsNearIt()
        {
            Gather(Color.red);

            Assert.That(Light(0.5f, 0.3f).r, Is.GreaterThan(Sky.r + 0.05f), "redder beside it");
            Assert.That(Light(0.5f, 0.3f).b, Is.LessThan(Sky.b - 0.05f), "and less blue");
            Assert.That(Light(0.04f, 0.04f).r, Is.EqualTo(Sky.r).Within(0.02f), "far from it, the sky's colour");
        }

        [Test]
        public void TheOverlay_LeavesOpenSceneAsItWas()
        {
            Gather(Sky, alphaZeroBlock: true);

            Assert.That(Composite(0.4f, 0.5f, 0.5f).g, Is.EqualTo(0.4f).Within(0.01f));
        }

        [Test]
        public void TheOverlay_DarkensAShadow_TowardItsTint()
        {
            Gather(Sky);

            var shadowed = Composite(0.4f, 0.5f, 0.3f);

            Assert.That(shadowed.r, Is.LessThan(0.38f));
            Assert.That(shadowed.b, Is.GreaterThan(shadowed.r + 0.005f), "the tint is blue");
        }

        [Test]
        public void TheOverlay_TintsByTheBounce()
        {
            Gather(new Color(1f, 0.5f, 0.6f));

            var near = Composite(0.4f, 0.5f, 0.68f);

            Assert.That(near.r, Is.GreaterThan(near.g + 0.003f), "above a red block, where no shadow falls");
        }

        private static void LightFrom(Vector2 direction)
        {
            Shader.SetGlobalVector(DirectionId, direction);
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
            _gather.SetFloat("_TapDecay", 0.8f);
            _gather.SetFloat("_TapStart", 1f);
            _gather.SetFloat("_MipSpread", 0.3f);
            _gather.SetFloat("_ShadowMipSpread", 0.3f);
            _gather.SetFloat("_SecondaryWeight", 0.5f);
            _gather.SetFloat("_CloudGateStrength", 0f);
            Graphics.Blit(_scene, _raw, _gather, 0);
            Graphics.Blit(_raw, _light, _gather, 1);
        }

        // The overlay drawn over a frame of one grey, read back at a point.
        private Color Composite(float grey, float u, float v)
        {
            LightPictures.Fill(_frame, new Color(grey, grey, grey));
            _overlay.SetTexture("_LightTex", _light);
            _overlay.SetColor("_AmbientColor", Sky);
            _overlay.SetFloat("_MagnitudeRef", 1f);
            Graphics.Blit(null, _frame, _overlay, 0);
            return LightPictures.Read(_frame, u, v);
        }

        private Color Light(float u, float v)
        {
            return LightPictures.Read(_light, u, v);
        }
    }
}
