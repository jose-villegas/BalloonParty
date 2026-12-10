using System;
using BalloonParty.Game;
using BalloonParty.Game.Run;
using BalloonParty.Localization;
using BalloonParty.Tests.Localization;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     What the launch screen's balloons do, with and without a saved run. The banner passes its tap on to the
    ///     big balloon, so a main press here is the banner's too (the scene's wiring is in
    ///     <see cref="LaunchBalloonsTests" />).
    /// </summary>
    [TestFixture]
    public class LaunchChoiceControllerTests
    {
        private FakeView _view;
        private FakeAscent _ascent;
        private FakeSave _save;
        private RunResumeRequest _request;
        private Localizer _localizer;

        [SetUp]
        public void SetUp()
        {
            _view = new FakeView();
            _ascent = new FakeAscent();
            _save = new FakeSave();
            _request = new RunResumeRequest();
            _localizer = TestLocalizer.Create(
                "launch.play = play\nlaunch.continue = continue\nlaunch.start_over = start over\nlaunch.settings = settings\n" +
                "launch.scoreboard = scores",
                "launch.play = jugar\nlaunch.continue = continuar\nlaunch.start_over = nueva partida\n" +
                "launch.settings = ajustes\nlaunch.scoreboard = récords");
        }

        [TearDown]
        public void TearDown()
        {
            _localizer.Dispose();
        }

        [Test]
        public void WithNoSave_TheScreenOffersPlayAlone()
        {
            Start(saved: false);

            Assert.That(_view.Offered, Is.False);
        }

        [Test]
        public void WithASave_TheScreenOffersContinueAndStartOver()
        {
            Start(saved: true);

            Assert.That(_view.Offered, Is.True);
        }

        [Test]
        public void WithNoSave_TheRibbonsSayPlay_StartOver_SettingsAndScores()
        {
            Start(saved: false);

            Assert.That(_view.Written, Is.EqualTo(("play", "start over", "settings", "scores")));
        }

        [Test]
        public void WithASave_TheBigBalloonsRibbonSaysContinue()
        {
            Start(saved: true);

            Assert.That(_view.Written.Main, Is.EqualTo("continue"));
        }

        [Test]
        public void ALanguageChange_RewritesTheRibbons()
        {
            Start(saved: true);

            _localizer.UseCode("es");

            Assert.That(_view.Written, Is.EqualTo(("continuar", "nueva partida", "ajustes", "récords")));
        }

        [Test]
        public void WithNoSave_TheBigBalloonPlays_ANewRun()
        {
            Start(saved: false);

            _view.Main.OnNext(Unit.Default);

            Assert.That(_ascent.Plays, Is.EqualTo(1), "the ascent into the game");
            Assert.That(_request.Pending.Value, Is.False, "nothing to resume");
        }

        [Test]
        public void WithASave_TheBigBalloonContinues_TheSavedRun()
        {
            Start(saved: true);

            _view.Main.OnNext(Unit.Default);

            Assert.That(_request.Pending.Value, Is.True, "the resume is handed to the game");
            Assert.That(_ascent.Plays, Is.EqualTo(1), "the ascent into the game");
        }

        [Test]
        public void WithASave_StartOverPlays_ANewRun()
        {
            Start(saved: true);

            _view.StartOver.OnNext(Unit.Default);

            Assert.That(_ascent.Plays, Is.EqualTo(1), "the ascent into the game");
            Assert.That(_request.Pending.Value, Is.False, "the saved run is not resumed");
        }

        [Test]
        public void OnlyTheFirstPressCounts()
        {
            Start(saved: true);

            _view.StartOver.OnNext(Unit.Default);
            _view.Main.OnNext(Unit.Default);

            Assert.That(_ascent.Plays, Is.EqualTo(1));
            Assert.That(_request.Pending.Value, Is.False, "Continue after Start over resumes nothing");
        }

        [Test]
        public void TheSettingsBalloon_NeitherPlaysNorContinues()
        {
            Start(saved: true);

            _view.Settings.OnNext(Unit.Default);

            Assert.That(_ascent.Plays, Is.EqualTo(0), "the screen stays");
            Assert.That(_request.Pending.Value, Is.False);
        }

        [Test]
        public void AfterDispose_APressDoesNothing()
        {
            var controller = Start(saved: true);

            controller.Dispose();
            _view.Main.OnNext(Unit.Default);

            Assert.That(_ascent.Plays, Is.EqualTo(0));
            Assert.That(_request.Pending.Value, Is.False);
        }

        private LaunchChoiceController Start(bool saved)
        {
            _save.Saved = saved;
            var controller = new LaunchChoiceController(_view, _ascent, _save, _request, _localizer);
            controller.Start();
            return controller;
        }

        private sealed class FakeView : ILaunchChoiceView
        {
            internal readonly Subject<Unit> Main = new();
            internal readonly Subject<Unit> StartOver = new();
            internal readonly Subject<Unit> Settings = new();

            internal bool? Offered { get; private set; }
            internal (string Main, string StartOver, string Settings, string Scoreboard) Written { get; private set; }

            public IObservable<Unit> MainPressed => Main;

            public IObservable<Unit> StartOverPressed => StartOver;

            public IObservable<Unit> SettingsPressed => Settings;

            public IObservable<Unit> ScoreboardPressed => Observable.Never<Unit>();

            public void Offer(bool saved)
            {
                Offered = saved;
            }

            public void Write(string main, string startOver, string settings, string scoreboard)
            {
                Written = (main, startOver, settings, scoreboard);
            }
        }

        private sealed class FakeAscent : ILaunchAscent
        {
            internal int Plays { get; private set; }

            public bool Triggered => Plays > 0;

            public void Play()
            {
                Plays++;
            }
        }

        private sealed class FakeSave : IRunSave
        {
            internal bool Saved;

            public bool TryLoad(out RunSnapshot snapshot)
            {
                snapshot = null;
                return Saved;
            }

            public void Write(RunSnapshot snapshot)
            {
            }

            public void Clear()
            {
                Saved = false;
            }
        }
    }
}
