using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Configuration;
using BalloonParty.Game;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     The launch screen's settings menu: the Settings balloon opens it, its sliders set the volumes and its
    ///     buttons the graphics quality, and closing it keeps them. The balloon's banner passes its tap on to the
    ///     balloon, so a press here is the banner's too
    ///     (the scene's wiring is in <see cref="LaunchBalloonsTests" />).
    /// </summary>
    [TestFixture]
    public class LaunchSettingsControllerTests
    {
        private FakeChoice _choice;
        private FakeSettingsMenu _menu;
        private FakeAscent _ascent;
        private FakeVolumeStore _store;
        private AudioVolumes _volumes;
        private FakeQualitySelection _quality;
        private FakeLanguageSelection _language;
        private FakeVibration _vibration;
        private LaunchSettingsController _controller;

        [SetUp]
        public void SetUp()
        {
            _choice = new FakeChoice();
            _menu = new FakeSettingsMenu();
            _ascent = new FakeAscent();
            _store = new FakeVolumeStore();
            _store.Levels[AudioVolume.Effects] = 0.4f;
            _store.Levels[AudioVolume.Music] = 0.7f;
            _volumes = new AudioVolumes(_store);
            _quality = new FakeQualitySelection();
            _language = new FakeLanguageSelection();
            _vibration = new FakeVibration();
            _controller = new LaunchSettingsController(_choice, _menu, _ascent, _volumes, _vibration, _quality,
                _language);
            _controller.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _volumes.Dispose();
        }

        [Test]
        public void TheMenu_StartsClosed()
        {
            Assert.That(_menu.Open, Is.False);
        }

        [Test]
        public void TheSettingsBalloon_OpensTheMenu_WithThePlayersVolumes()
        {
            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.True);
            Assert.That(_menu.ShownEffects, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(_menu.ShownMusic, Is.EqualTo(0.7f).Within(0.0001f));
        }

        [Test]
        public void TheMenu_OpensWithThePlayersVibration_ShownWhereTheDeviceCanVibrate()
        {
            _vibration.Set(0.3f);

            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.ShownVibration, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(_menu.VibrationShown, Is.True);
        }

        [Test]
        public void OnADeviceThatCantVibrate_TheVibrationSliderIsHidden()
        {
            _vibration.Supported = false;

            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.VibrationShown, Is.False);
        }

        [Test]
        public void TheVibrationSlider_SetsTheStrength_AndPlaysAPulseAtIt()
        {
            _choice.Settings.OnNext(Unit.Default);

            _menu.Vibration.OnNext(0.6f);

            Assert.That(_vibration.Level.Value, Is.EqualTo(0.6f).Within(0.0001f));
            Assert.That(_vibration.Previews, Is.EqualTo(1));
        }

        [Test]
        public void AVolumeSlider_TicksAtEachTenthItPasses()
        {
            _choice.Settings.OnNext(Unit.Default);

            _menu.Effects.OnNext(0.42f);
            Assert.That(_vibration.Notches, Is.EqualTo(0), "still at the tenth it opened on");

            _menu.Effects.OnNext(0.52f);
            _menu.Music.OnNext(0.6f);

            Assert.That(_vibration.Notches, Is.EqualTo(2));
        }

        [Test]
        public void ClosingTheMenu_KeepsTheVibration()
        {
            _choice.Settings.OnNext(Unit.Default);
            _menu.Vibration.OnNext(0.2f);

            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_vibration.Saves, Is.EqualTo(1));
        }

        [Test]
        public void OnTheWayIntoTheGame_TheSettingsBalloonOpensNothing()
        {
            _ascent.Play();

            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.False);
        }

        [Test]
        public void ASlider_SetsItsVolumeAtOnce()
        {
            _choice.Settings.OnNext(Unit.Default);

            _menu.Effects.OnNext(0.1f);
            _menu.Music.OnNext(0.9f);

            Assert.That(_volumes.Of(AudioVolume.Effects).Value, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(_volumes.Of(AudioVolume.Music).Value, Is.EqualTo(0.9f).Within(0.0001f));
            Assert.That(_store.Flushes, Is.EqualTo(0), "kept on the device once the menu closes");
        }

        [Test]
        public void Closing_KeepsTheVolumes_AndClosesTheMenu()
        {
            _choice.Settings.OnNext(Unit.Default);
            _menu.Music.OnNext(0f);

            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.False);
            Assert.That(_store.Flushes, Is.EqualTo(1));
            Assert.That(_store.Levels[AudioVolume.Music], Is.EqualTo(0f));
        }

        [Test]
        public void Reopened_TheMenuShowsTheVolumesAsLastSet()
        {
            _choice.Settings.OnNext(Unit.Default);
            _menu.Effects.OnNext(0.25f);
            _menu.Closed.OnNext(Unit.Default);

            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.ShownEffects, Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void Opening_MarksTheGraphicsChoice_AndNamesAutosPick()
        {
            _quality.Choice = GraphicsQualityChoice.High;

            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.ShownQuality, Is.EqualTo(GraphicsQualityChoice.High));
            Assert.That(_menu.ShownDetected, Is.EqualTo(_quality.Detected));
        }

        [Test]
        public void AGraphicsButton_SetsTheQualityAtOnce_AndIsMarked()
        {
            _choice.Settings.OnNext(Unit.Default);

            _menu.Quality.OnNext(GraphicsQualityChoice.Low);

            Assert.That(_quality.Choice, Is.EqualTo(GraphicsQualityChoice.Low));
            Assert.That(_menu.ShownQuality, Is.EqualTo(GraphicsQualityChoice.Low));
            Assert.That(_quality.Saves, Is.EqualTo(0), "kept on the device once the menu closes");
        }

        [Test]
        public void Closing_KeepsTheGraphicsChoice()
        {
            _choice.Settings.OnNext(Unit.Default);
            _menu.Quality.OnNext(GraphicsQualityChoice.Medium);

            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_quality.Saves, Is.EqualTo(1));
        }

        [Test]
        public void Opening_ShowsTheLanguageChoice_AndWhatAutoGives()
        {
            _language.Choice = _language.Find("es");

            _choice.Settings.OnNext(Unit.Default);

            Assert.That(_menu.ShownLanguage, Is.SameAs(_language.Find("es")));
            Assert.That(_menu.ShownDetectedLanguage, Is.SameAs(_language.Find("zh-Hans")));
            Assert.That(_menu.ListedLanguages, Is.EqualTo(_language.Languages), "every language is listed");
        }

        [Test]
        public void PickingARow_ChoosesItsLanguage_AndRewritesBothCaptions()
        {
            _choice.Settings.OnNext(Unit.Default);
            _menu.QualityShows = 0;

            _menu.LanguagePicks.OnNext(3);

            Assert.That(_language.Choice, Is.SameAs(_language.Languages[2]), "row 0 is Auto, so row 3 is the third");
            Assert.That(_menu.ShownLanguage, Is.SameAs(_language.Languages[2]));
            Assert.That(_menu.QualityShows, Is.EqualTo(1), "the graphics caption is written in the new language");
        }

        [Test]
        public void PickingTheFirstRow_ChoosesAuto()
        {
            _language.Choice = _language.Find("es");
            _choice.Settings.OnNext(Unit.Default);

            _menu.LanguagePicks.OnNext(0);

            Assert.That(_language.Choice, Is.Null);
            Assert.That(_menu.ShownLanguage, Is.Null, "Auto shows as no choice, with the language it gives");
            Assert.That(_menu.ShownDetectedLanguage, Is.SameAs(_language.Find("zh-Hans")));
        }

        [Test]
        public void PickingARowPastTheList_ChangesNothing()
        {
            _language.Choice = _language.Find("es");
            _choice.Settings.OnNext(Unit.Default);

            _menu.LanguagePicks.OnNext(_language.Languages.Count + 1);
            _menu.LanguagePicks.OnNext(-1);

            Assert.That(_language.Choice, Is.SameAs(_language.Find("es")));
        }

        [Test]
        public void Closing_KeepsTheLanguageChoice()
        {
            _choice.Settings.OnNext(Unit.Default);
            _menu.LanguagePicks.OnNext(1);

            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_language.Saves, Is.EqualTo(1));
        }

        private sealed class FakeChoice : ILaunchChoiceView
        {
            internal readonly Subject<Unit> Settings = new();

            public IObservable<Unit> MainPressed => Observable.Never<Unit>();

            public IObservable<Unit> StartOverPressed => Observable.Never<Unit>();

            public IObservable<Unit> SettingsPressed => Settings;

            public IObservable<Unit> ScoreboardPressed => Observable.Never<Unit>();

            public void AskForAd(Func<Cysharp.Threading.Tasks.UniTask<bool>> ask)
            {
            }

            public void Offer(bool saved)
            {
            }

            public void Write(string main, string ad, string startOver, string settings, string scoreboard)
            {
            }

            public void ShowTopScores(IReadOnlyList<string> names)
            {
            }
        }

        private sealed class FakeAscent : ILaunchAscent
        {
            public bool Triggered { get; private set; }

            public void Play()
            {
                Triggered = true;
            }
        }
    }
}
