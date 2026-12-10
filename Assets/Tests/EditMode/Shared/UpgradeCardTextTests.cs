using System;
using BalloonParty.Configuration;
using BalloonParty.Editor;
using BalloonParty.Localization;
using BalloonParty.Shared;
using BalloonParty.Tests.Localization;
using NUnit.Framework;

namespace BalloonParty.Tests.Shared
{
    [TestFixture]
    public class UpgradeCardTextTests
    {
        [Test]
        public void Title_PrefixesTheCardsIconByItsKind_TintedWithTheText()
        {
            var card = new UpgradeCardSettings(UpgradeKind.ItemOdds, "Lucky Find", "More items", 0.1f, 4);
            using var localizer = TestLocalizer.Create("card.ItemOdds.title = Lucky Find");

            Assert.AreEqual("<sprite=\"CardIcons\" name=\"ItemOdds\" tint=1> Lucky Find",
                UpgradeCardText.Title(card, localizer));
        }

        [Test]
        public void TheWords_AreThePlayersLanguages_ByTheCardsKind()
        {
            var card = new UpgradeCardSettings(UpgradeKind.ItemOdds, "Lucky Find", "More items", 0.1f, 4);
            using var localizer = TestLocalizer.Create(
                "card.ItemOdds.title = Lucky Find\ncard.ItemOdds.description = More items on the board",
                "card.ItemOdds.title = Buen hallazgo\ncard.ItemOdds.description = Más objetos en el tablero");

            localizer.Use(Language.Spanish);

            StringAssert.EndsWith("> Buen hallazgo", UpgradeCardText.Title(card, localizer));
            Assert.AreEqual("Más objetos en el tablero", UpgradeCardText.Description(card, localizer));
        }

        [Test]
        public void IconAtlas_HasAnIconForEveryKind()
        {
            foreach (var kind in Enum.GetNames(typeof(UpgradeKind)))
            {
                CollectionAssert.Contains(CardIconSpriteAssetBuilder.IconNames, kind, $"No card icon named {kind}");
            }
        }
    }
}
