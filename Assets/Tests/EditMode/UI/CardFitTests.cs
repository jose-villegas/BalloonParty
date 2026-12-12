using BalloonParty.UI;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.UI
{
    [TestFixture]
    public class CardFitTests
    {
        private const float Tolerance = 1e-4f;

        // A 9:16 screen's canvas, centred on its pivot.
        private static readonly Rect Screen = new(-112.5f, -200f, 225f, 400f);
        private static readonly Vector2 Margin = new(0f, 6f);

        [Test]
        public void FitScale_CardWithRoomToSpare_IsOne()
        {
            var card = new Rect(-93f, -150f, 186f, 300f);

            Assert.AreEqual(1f, CardFit.FitScale(card, Screen, Margin), Tolerance);
        }

        [Test]
        public void FitScale_CardTallerThanTheScreen_ShrinksItToTheMargin()
        {
            var card = new Rect(-93f, -220f, 186f, 440f);

            Assert.AreEqual(194f / 220f, CardFit.FitScale(card, Screen, Margin), Tolerance);
        }

        // A plaque above the card reaches further up than its shadow down: the top decides.
        [Test]
        public void FitScale_CardReachingFurtherUp_IsFittedByItsTop()
        {
            var card = new Rect(-93f, -190f, 186f, 440f);

            Assert.AreEqual(194f / 250f, CardFit.FitScale(card, Screen, Margin), Tolerance);
        }

        [Test]
        public void FitScale_CardWiderThanTheScreen_ShrinksItToTheSides()
        {
            var card = new Rect(-125f, -100f, 250f, 200f);

            Assert.AreEqual(112.5f / 125f, CardFit.FitScale(card, Screen, Margin), Tolerance);
        }

        [Test]
        public void FitScale_NoRoomAtAll_IsZero()
        {
            var card = new Rect(-93f, -100f, 186f, 200f);
            var sliver = new Rect(-112.5f, -4f, 225f, 8f);

            Assert.AreEqual(0f, CardFit.FitScale(card, sliver, Margin), Tolerance);
        }
    }
}
