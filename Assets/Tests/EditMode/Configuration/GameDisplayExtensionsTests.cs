using BalloonParty.Configuration;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Configuration
{
    [TestFixture]
    public class GameDisplayExtensionsTests
    {
        private const string DisplayPath = "Assets/Configuration/DisplayConfiguration.asset";
        private const string ScenarioPath = "Assets/Prefabs/Game/Scenario.prefab";

        // From a foldable's cover screen to an ultrawide monitor.
        [TestCase(9f / 25f)]
        [TestCase(9f / 16f)]
        [TestCase(1f)]
        [TestCase(16f / 10f)]
        [TestCase(21f / 9f)]
        public void BackdropScale_CoversTheViewOnAnyScreen(float aspect)
        {
            var display = Substitute.For<IGameDisplayConfiguration>();
            display.ReferenceWorldWidth.Returns(5.4f);
            display.ReferenceWorldHeight.Returns(9.6f);

            var backdrop = display.BackdropScale(1f);

            var height = Mathf.Max(5.4f / aspect, 9.6f);
            Assert.That(backdrop.y, Is.GreaterThan(height));
            Assert.That(backdrop.x, Is.GreaterThan(height * aspect));
        }

        // The cloud backdrop is authored in the prefab, so nothing sizes it but its scale there.
        [Test]
        public void TheShippedCloudBackdrop_IsAsLargeAsTheOtherBackdrops()
        {
            var display = AssetDatabase.LoadAssetAtPath<GameDisplayConfiguration>(DisplayPath);
            var scenario = AssetDatabase.LoadAssetAtPath<GameObject>(ScenarioPath);
            Assert.That(display, Is.Not.Null, DisplayPath);
            Assert.That(scenario, Is.Not.Null, ScenarioPath);

            SpriteRenderer clouds = null;
            foreach (var sprite in scenario.GetComponentsInChildren<SpriteRenderer>(true))
            {
                clouds = sprite.name == "BackgroundCloud" ? sprite : clouds;
            }

            Assert.That(clouds, Is.Not.Null, "BackgroundCloud");
            var size = Vector2.Scale(clouds.size, clouds.transform.lossyScale);
            var backdrop = display.BackdropScale(1f);
            Assert.That(size.x, Is.GreaterThanOrEqualTo(backdrop.x));
            Assert.That(size.y, Is.GreaterThanOrEqualTo(backdrop.y));
        }
    }
}
