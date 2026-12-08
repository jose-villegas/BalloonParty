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
        private FakeMenu _menu;
        private FakeAscent _ascent;
        private FakeStore _store;
        private AudioVolumes _volumes;
        private FakeQuality _quality;
        private LaunchSettingsController _controller;

        [SetUp]
        public void SetUp()
        {
            _choice = new FakeChoice();
            _menu = new FakeMenu();
            _ascent = new FakeAscent();
            _store = new FakeStore();
            _store.Levels[AudioVolume.Effects] = 0.4f;
            _store.Levels[AudioVolume.Music] = 0.7f;
            _volumes = new AudioVolumes(_store);
            _quality = new FakeQuality();
            _controller = new LaunchSettingsController(_choice, _menu, _ascent, _volumes, _quality);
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

        private sealed class FakeChoice : ILaunchChoiceView
        {
            internal readonly Subject<Unit> Settings = new();

            public IObservable<Unit> MainPressed => Observable.Never<Unit>();

            public IObservable<Unit> StartOverPressed => Observable.Never<Unit>();

            public IObservable<Unit> SettingsPressed => Settings;

            public void Offer(bool saved)
            {
            }
        }

        private sealed class FakeMenu : ILaunchSettingsView
        {
            internal readonly Subject<float> Effects = new();
            internal readonly Subject<float> Music = new();
            internal readonly Subject<Unit> Closed = new();
            internal readonly Subject<GraphicsQualityChoice> Quality = new();

            internal bool Open { get; private set; } = true;
            internal float ShownEffects { get; private set; } = -1f;
            internal float ShownMusic { get; private set; } = -1f;
            internal GraphicsQualityChoice? ShownQuality { get; private set; }
            internal GraphicsQuality? ShownDetected { get; private set; }

            IObservable<float> ILaunchSettingsView.EffectsChanged => Effects;

            IObservable<float> ILaunchSettingsView.MusicChanged => Music;

            IObservable<GraphicsQualityChoice> ILaunchSettingsView.QualityChosen => Quality;

            IObservable<Unit> ILaunchSettingsView.Closed => Closed;

            public void Show(float effects, float music)
            {
                ShownEffects = effects;
                ShownMusic = music;
                Open = true;
            }

            public void ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected)
            {
                ShownQuality = choice;
                ShownDetected = detected;
            }

            public void Hide()
            {
                Open = false;
            }
        }

        private sealed class FakeQuality : IGraphicsQualitySelection
        {
            private readonly ReactiveProperty<GraphicsQuality> _current = new(GraphicsQuality.Medium);

            public IReadOnlyReactiveProperty<GraphicsQuality> Current => _current;
            public IGraphicsQualityTier Tier => null;
            public GraphicsQuality Detected => GraphicsQuality.Medium;
            public GraphicsQualityChoice Choice { get; set; }
            internal int Saves { get; private set; }

            public void Choose(GraphicsQualityChoice choice)
            {
                Choice = choice;
            }

            public void Save()
            {
                Saves++;
            }

            public bool StepDownAuto()
            {
                return false;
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

        private sealed class FakeStore : IAudioVolumeStore
        {
            internal readonly Dictionary<AudioVolume, float> Levels = new();

            internal int Flushes { get; private set; }

            public float Read(AudioVolume volume, float fallback)
            {
                return Levels.TryGetValue(volume, out var level) ? level : fallback;
            }

            public void Write(AudioVolume volume, float level)
            {
                Levels[volume] = level;
            }

            public void Flush()
            {
                Flushes++;
            }
        }
    }
}
