using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BalloonParty.Tests.Display
{
    [TestFixture]
    public class AppIconTests
    {
        [Test]
        public void EveryPlatform_FallsBackToTheAppIcon()
        {
            var icon = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).Single();

            AssertImage(icon, "BalloonParty", 1024);
        }

        [Test]
        public void Android_EveryAdaptiveSizeHasBothLayers()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Assert.Ignore("Android Build Support is not installed.");
            }

            var slots = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android)
                .SelectMany(kind => PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind))
                .Where(slot => slot.maxLayerCount == 2)
                .ToArray();

            Assert.That(slots, Is.Not.Empty);
            foreach (var slot in slots)
            {
                AssertImage(slot.GetTexture(0), "Background", slot.width);
                AssertImage(slot.GetTexture(1), "Foreground", slot.width);
            }
        }

        private static void AssertImage(Texture2D image, string name, int size)
        {
            Assert.That(AssetDatabase.GetAssetPath(image), Is.EqualTo($"Assets/Art/AppIcon/{name}.png"));
            Assert.That(image.width, Is.GreaterThanOrEqualTo(size));
            Assert.That(image.height, Is.EqualTo(image.width));
        }
    }
}
