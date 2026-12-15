using System.Reflection;
using BalloonParty.Game.Run;
using BalloonParty.Localization;
using BalloonParty.Tests.Localization;
using BalloonParty.UI.GameOver;
using NUnit.Framework;
using Shared.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Tests.UI
{
    /// <summary>
    ///     The game-over screen's two retries, as the prefab ships them: side by side in one box headed "Retry", so
    ///     the one an ad buys reads as a retry too, each with what it costs pinned on it.
    /// </summary>
    [TestFixture]
    public class GameOverRetryBoxTests
    {
        private const string PrefabPath = "Assets/Prefabs/GameOver/UI/GameOver.prefab";

        private GameObject _root;
        private GameOverScreen _screen;
        private Localizer _localizer;
        private Button _retry;
        private Button _bonus;
        private Object _label;
        private GameObject _ad;
        private Transform _hearts;

        [SetUp]
        public void SetUp()
        {
            _root = PrefabUtility.LoadPrefabContents(PrefabPath);
            _screen = _root.GetComponent<GameOverScreen>();
            _localizer = TestLocalizer.Create("gameover.retry = Retry\ngameover.free = Free");
            typeof(GameOverScreen).GetField("_localizer", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(_screen, _localizer);
            _retry = Reference<Button>("_retryButton");
            _bonus = Reference<Button>("_bonusRetryButton");
            _label = Reference<Object>("_retryLabel");
            _ad = Reference<GameObject>("_retryAdBadge");
            _hearts = Reference<Image>("_retryPinFill").transform.parent.parent;
        }

        [TearDown]
        public void TearDown()
        {
            _localizer.Dispose();
            PrefabUtility.UnloadPrefabContents(_root);
        }

        [Test]
        public void BothRetries_ShareARow_UnderTheRetryHeading()
        {
            Assert.That(_bonus.transform.parent, Is.EqualTo(_retry.transform.parent));
            Assert.That(_retry.transform.GetSiblingIndex(), Is.LessThan(_bonus.transform.GetSiblingIndex()));
            var heading = _retry.transform.parent.parent.Find("Title").GetComponent<LocalizedText>();
            Assert.That(new SerializedObject(heading).FindProperty("key").stringValue,
                Is.EqualTo(LocalizationKeys.GameOver.Retry));
        }

        [Test]
        public void WithFreeRetriesLeft_ThePlainOneSaysFree_WithItsHearts_AndNoAd()
        {
            _screen.ShowRetryOffer(new FailureOffer(true, false, -1, true, 3, 2));

            Assert.That(Text(_label), Is.EqualTo("Free"));
            Assert.That(_hearts.gameObject.activeSelf, Is.True);
            Assert.That(_ad.activeSelf, Is.False);
            Assert.That(_bonus.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void PastTheFreeRetries_ThePlainOneSaysRetry_WithTheAdWhereTheHeartsWere()
        {
            _screen.ShowRetryOffer(new FailureOffer(true, true, -1, true, 3, 0));

            Assert.That(Text(_label), Is.EqualTo("Retry"));
            Assert.That(_hearts.gameObject.activeSelf, Is.False);
            Assert.That(_ad.activeSelf, Is.True);
        }

        [Test]
        public void WithNoBonusToDeal_ThePlainRetryStandsAlone()
        {
            _screen.ShowRetryOffer(new FailureOffer(true, false, -1, false, 3, 3));

            Assert.That(_bonus.gameObject.activeSelf, Is.False);
            Assert.That(_retry.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void ThePulse_IsTheBonusRetrys_AndThePlainOnesWithNoBonusToDeal([Values] bool bonus)
        {
            _screen.ShowRetryOffer(new FailureOffer(true, false, -1, bonus, 3, 3));

            Assert.That(_screen.PulseButton, Is.EqualTo(bonus ? _bonus : _retry));
        }

        private static string Text(Object label)
        {
            return new SerializedObject(label).FindProperty("m_text").stringValue;
        }

        private T Reference<T>(string field) where T : Object
        {
            return (T)new SerializedObject(_screen).FindProperty(field).objectReferenceValue;
        }
    }
}
