using BalloonParty.Shared.SceneLight;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // The main light, which the shaders read from three globals.
    [TestFixture]
    public class AmbientLightTests
    {
        private static readonly int DirectionId = Shader.PropertyToID("_SceneLightDir");
        private static readonly int ColorId = Shader.PropertyToID("_SceneLightColor");
        private static readonly int IntensityId = Shader.PropertyToID("_SceneLightIntensity");

        private Vector4 _direction;
        private Color _color;
        private float _intensity;

        [SetUp]
        public void SetUp()
        {
            _direction = Shader.GetGlobalVector(DirectionId);
            _color = Shader.GetGlobalColor(ColorId);
            _intensity = Shader.GetGlobalFloat(IntensityId);
        }

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalVector(DirectionId, _direction);
            Shader.SetGlobalColor(ColorId, _color);
            Shader.SetGlobalFloat(IntensityId, _intensity);
        }

        // The bounce light divides by it: at 0 in a project that never sets a main light, every shadow near a light
        // would go to its darkest.
        [Test]
        public void UntilItIsSet_ItIsAsBrightAsTheShadersTakeIt()
        {
            Shader.SetGlobalColor(ColorId, Color.clear);
            Shader.SetGlobalFloat(IntensityId, 0f);

            Assert.That(AmbientLight.Intensity, Is.EqualTo(1f));
        }

        // The shaders read the colour's alpha as "the light has been set": a colour authored with none, as a
        // gradient's key may be, must not leave them lighting with the unset default.
        [Test]
        public void ALightColourWithNoAlpha_StillCountsAsSet()
        {
            AmbientLight.Set(new Vector2(0.6f, 0.8f), new Color(0.2f, 0.4f, 0.8f, 0f), 0.7f);

            var color = Shader.GetGlobalColor(ColorId);
            Assert.That(color.a, Is.EqualTo(1f));
            Assert.That(color.r, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(color.b, Is.EqualTo(0.8f).Within(1e-4f));
            Assert.That(AmbientLight.Intensity, Is.EqualTo(0.7f).Within(1e-4f));
            Assert.That(Shader.GetGlobalVector(DirectionId).x, Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(Shader.GetGlobalVector(DirectionId).y, Is.EqualTo(0.8f).Within(1e-4f));
        }
    }
}
