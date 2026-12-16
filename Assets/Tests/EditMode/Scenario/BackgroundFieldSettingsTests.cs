using BalloonParty.Configuration.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Scenario
{
    [TestFixture]
    public class BackgroundFieldSettingsTests
    {
        private const string SettingsPath = "Assets/Configuration/BackgroundFieldSettings.asset";
        private const string CloudsPath = "Assets/Materials/Scenario/CloudsBG.mat";

        // A cloud's shadow is read that far from where it falls: past the field's end it would stretch.
        [Test]
        public void TheField_ReachesPastTheView_AsFarAsACloudsShadowIsRead()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BackgroundFieldSettings>(SettingsPath);
            var clouds = AssetDatabase.LoadAssetAtPath<Material>(CloudsPath);
            Assert.That(settings, Is.Not.Null, SettingsPath);
            Assert.That(clouds, Is.Not.Null, CloudsPath);

            Assert.That(settings.EdgeMargin, Is.GreaterThanOrEqualTo(clouds.GetFloat("_ShadowDistance")));
        }
    }
}
