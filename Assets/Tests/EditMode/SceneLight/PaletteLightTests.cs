using System.Linq;
using BalloonParty.Configuration.Palette;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.SceneLight;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // The colour and tag a light takes from the game's palette.
    [TestFixture]
    public class PaletteLightTests
    {
        [Test]
        public void AColoursLight_HasItsColour_AndItsPlaceInThePaletteAsTheTag()
        {
            var tint = Palette(3).LightTintOf("colour 1");

            Assert.That(tint.Color, Is.EqualTo(ColorOf(1)));
            Assert.That(tint.Tag, Is.EqualTo(1));
        }

        [TestCase("rainbow")]
        [TestCase(null)]
        public void AColourThePaletteDoesNotHave_LeavesTheLightToTheMainLight(string colorId)
        {
            var tint = Palette(3).LightTintOf(colorId);

            Assert.That(tint.HasColor, Is.False);
            Assert.That(tint.Tag, Is.EqualTo(-1));
        }

        [Test]
        public void AColourPastTheLastTag_KeepsItsColour_WithNoTag()
        {
            var tint = Palette(LightTint.TagCount + 1).LightTintOf($"colour {LightTint.TagCount}");

            Assert.That(tint.Color, Is.EqualTo(ColorOf(LightTint.TagCount)));
            Assert.That(tint.Tag, Is.EqualTo(-1));
        }

        private static IGamePalette Palette(int count)
        {
            var palette = Substitute.For<IGamePalette>();
            palette.Colors.Returns(Enumerable.Range(0, count).Select(Entry).ToList());
            return palette;
        }

        private static PaletteEntry Entry(int index)
        {
            var color = JsonUtility.ToJson(ColorOf(index));
            return JsonUtility.FromJson<PaletteEntry>($"{{\"_name\":\"colour {index}\",\"_color\":{color}}}");
        }

        private static Color ColorOf(int index)
        {
            return new Color(index / 32f, 0.5f, 0.25f, 1f);
        }
    }
}
