using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Tests.Localization;
using NUnit.Framework;
using Shared.Leaderboards;
using Shared.Localization;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     What the scoreboard screen shows for each page the leaderboard answers with, and that only the answer to the
    ///     last question asked is shown. The service answers at once unless a test holds its answer back; without
    ///     Unity's context, a held answer lands as soon as the test gives it.
    /// </summary>
    [TestFixture]
    public class ScoreboardTests
    {
        private const string English =
            "scoreboard.reached = Level {level} in {time}\nscoreboard.loading = Loading\n" +
            "scoreboard.offline = Offline\nscoreboard.signed_out = Signed out\nscoreboard.empty = Empty\n" +
            "scoreboard.unavailable = Unavailable";

        private const string Spanish =
            "scoreboard.reached = Nivel {level} en {time}\nscoreboard.loading = Cargando\n" +
            "scoreboard.offline = Sin conexión\nscoreboard.signed_out = Sin sesión\nscoreboard.empty = Vacío\n" +
            "scoreboard.unavailable = No disponible";

        private static readonly LeaderboardTarget World = LeaderboardTarget.World(LeaderboardBoard.Live);
        private static readonly LeaderboardTarget Brazil = LeaderboardTarget.In(LeaderboardBoard.Live, "BR");

        private FakeView _view;
        private FakeService _service;
        private Localizer _localizer;
        private Scoreboard _scoreboard;
        private SynchronizationContext _context;

        [SetUp]
        public void SetUp()
        {
            _context = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            _view = new FakeView();
            _service = new FakeService();
            _localizer = TestLocalizer.Create(English, Spanish);
            _scoreboard = new Scoreboard(_view, _service, _localizer, new LeaderboardTargets(LeaderboardBoard.Live, ""));
        }

        [TearDown]
        public void TearDown()
        {
            _scoreboard.Dispose();
            _localizer.Dispose();
            SynchronizationContext.SetSynchronizationContext(_context);
        }

        [Test]
        public void Opening_ShowsAllTime_AndItsRows()
        {
            _service.Answer = Page(Row(1, "Mango", 14, 751.9d), Row(2, "Kiwi", 12, 600d));

            _scoreboard.Open();

            Assert.That(_view.Shown, Is.True);
            Assert.That(_view.Tab, Is.EqualTo(LeaderboardSpan.AllTime));
            Assert.That(_service.Asked, Is.EqualTo(new[] { LeaderboardSpan.AllTime }));
            Assert.That(_service.Counts[0], Is.EqualTo(Scoreboard.RowCount), "a page of the top rows");
            Assert.That(_view.Rows, Has.Count.EqualTo(2));
            Assert.That(_view.Rows[0].Rank, Is.EqualTo("1"));
            Assert.That(_view.Rows[0].Name, Is.EqualTo("Mango"));
            Assert.That(_view.Rows[0].Reached, Is.EqualTo("Level 14 in 12:31"), "the time is cut to the second");
            Assert.That(_view.State, Is.Null, "no line in the list's place");
        }

        [Test]
        public void Opening_WithoutACountryBoard_ShowsTheWorldsAlone()
        {
            _scoreboard.Open();

            Assert.That(_view.Country, Is.Empty, "no country tab");
            Assert.That(_view.Board, Is.EqualTo(LeaderboardRegion.World));
            Assert.That(_service.Targets, Is.EqualTo(new[] { World }));
        }

        [Test]
        public void Opening_WithACountryBoard_ShowsItsTab_AndStartsOnTheWorlds()
        {
            WithCountry("BR");

            _scoreboard.Open();

            Assert.That(_view.Country, Is.EqualTo("BR"));
            Assert.That(_view.Board, Is.EqualTo(LeaderboardRegion.World));
            Assert.That(_service.Targets, Is.EqualTo(new[] { World }));
        }

        [Test]
        public void ChoosingTheCountry_LoadsItsBoard_OnTheSpanChosen()
        {
            WithCountry("BR");
            _scoreboard.Open();
            _view.Tabs.OnNext(LeaderboardSpan.Today);

            _view.Boards.OnNext(LeaderboardRegion.Country);

            Assert.That(_view.Board, Is.EqualTo(LeaderboardRegion.Country));
            Assert.That(_view.Tab, Is.EqualTo(LeaderboardSpan.Today));
            Assert.That(_service.Targets[^1], Is.EqualTo(Brazil));
            Assert.That(_service.Asked[^1], Is.EqualTo(LeaderboardSpan.Today));
        }

        [Test]
        public void ChoosingTheCountry_WithoutABoard_DoesNothing()
        {
            _scoreboard.Open();

            _view.Boards.OnNext(LeaderboardRegion.Country);

            Assert.That(_view.Board, Is.EqualTo(LeaderboardRegion.World));
            Assert.That(_service.Targets, Is.EqualTo(new[] { World }));
        }

        [Test]
        public void Reopening_ShowsTheBoardLastChosen()
        {
            WithCountry("BR");
            _scoreboard.Open();
            _view.Boards.OnNext(LeaderboardRegion.Country);
            _scoreboard.Close();

            _scoreboard.Open();

            Assert.That(_view.Board, Is.EqualTo(LeaderboardRegion.Country));
            Assert.That(_service.Targets[^1], Is.EqualTo(Brazil));
        }

        [Test]
        public void WhileThePageLoads_TheLoadingLineShows()
        {
            _service.Hold();

            _scoreboard.Open();

            Assert.That(_view.State, Is.EqualTo("Loading"));
            Assert.That(_view.OffersSignIn, Is.False);
        }

        [Test]
        public void ATab_LoadsItsOwnPage_AndIsMarked()
        {
            _scoreboard.Open();

            _view.Tabs.OnNext(LeaderboardSpan.Today);

            Assert.That(_view.Tab, Is.EqualTo(LeaderboardSpan.Today));
            Assert.That(_service.Asked[^1], Is.EqualTo(LeaderboardSpan.Today));
        }

        [Test]
        public void ReopenedAfterClosing_TheTabLastShownShows()
        {
            _scoreboard.Open();
            _view.Tabs.OnNext(LeaderboardSpan.Week);
            _view.Done.OnNext(Unit.Default);

            _scoreboard.Open();

            Assert.That(_view.Tab, Is.EqualTo(LeaderboardSpan.Week));
            Assert.That(_service.Asked[^1], Is.EqualTo(LeaderboardSpan.Week));
        }

        [Test]
        public void AnAnswerForATabNoLongerShown_IsDropped()
        {
            _service.Hold();
            _scoreboard.Open();
            var allTime = _service.Held;
            _service.Hold();
            _view.Tabs.OnNext(LeaderboardSpan.Today);
            var today = _service.Held;

            today.TrySetResult(Page(Row(1, "Rosa", 5, 100d)));
            allTime.TrySetResult(Page(Row(1, "Mango", 30, 900d)));

            Assert.That(_view.Rows[0].Name, Is.EqualTo("Rosa"), "today's page, not the late all-time one");
        }

        [Test]
        public void Closing_HidesIt_AndALateAnswerShowsNothing()
        {
            _service.Hold();
            _scoreboard.Open();

            _view.Done.OnNext(Unit.Default);
            _service.Held.TrySetResult(Page(Row(1, "Mango", 30, 900d)));

            Assert.That(_view.Shown, Is.False);
            Assert.That(_view.Rows, Is.Null);
        }

        [Test]
        public void TheTabs_DoNothing_WhileItIsClosed()
        {
            _view.Tabs.OnNext(LeaderboardSpan.Today);

            Assert.That(_service.Asked, Is.Empty);
        }

        [Test]
        public void ThePlayerBelowTheList_IsPinnedUnderIt()
        {
            _service.Answer = new LeaderboardPage(new[] { Row(1, "Mango", 30, 900d) }, true,
                new LeaderboardRow(23, "Me", LeaderboardEntry.Reached(6, 754.2d).Pack(), true));

            _scoreboard.Open();

            Assert.That(_view.HasPinned, Is.True);
            Assert.That(_view.Pinned.Rank, Is.EqualTo("23"));
            Assert.That(_view.Pinned.Reached, Is.EqualTo("Level 6 in 12:34"));
            Assert.That(_view.Pinned.IsPlayer, Is.True);
        }

        [Test]
        public void ThePlayerOnTheList_IsMarkedThere_AndNotPinnedAgain()
        {
            var me = new LeaderboardRow(2, "Me", LeaderboardEntry.Reached(20, 800d).Pack(), true);
            _service.Answer = new LeaderboardPage(new[] { Row(1, "Mango", 30, 900d), me }, true, me);

            _scoreboard.Open();

            Assert.That(_view.HasPinned, Is.False);
            Assert.That(_view.Rows[1].IsPlayer, Is.True);
            Assert.That(_view.Rows[0].IsPlayer, Is.False);
        }

        [Test]
        public void SignedOut_OffersSignIn_AndSigningInLoadsTheTabAgain()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.SignedOut);
            _scoreboard.Open();

            Assert.That(_view.State, Is.EqualTo("Signed out"));
            Assert.That(_view.OffersSignIn, Is.True);

            _service.Answer = Page(Row(1, "Mango", 30, 900d));
            _view.SignIn.OnNext(Unit.Default);

            Assert.That(_service.SignIns, Is.EqualTo(1));
            Assert.That(_view.Rows[0].Name, Is.EqualTo("Mango"));
        }

        [Test]
        public void SignedInAtLaunchWhileItShows_TheTabLoadsAgain()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.SignedOut);
            _scoreboard.Open();

            _service.Answer = Page(Row(1, "Mango", 30, 900d));
            _service.SignInFromLaunch();

            Assert.That(_view.Rows[0].Name, Is.EqualTo("Mango"));
        }

        [Test]
        public void SignedInAfterATabChange_TheTabShownLoadsAgain()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.SignedOut);
            _scoreboard.Open();
            _view.Tabs.OnNext(LeaderboardSpan.Week);

            _service.Answer = Page(Row(1, "Kiwi", 24, 700d));
            _view.SignIn.OnNext(Unit.Default);

            Assert.That(_service.Asked[^1], Is.EqualTo(LeaderboardSpan.Week));
            Assert.That(_view.Rows[0].Name, Is.EqualTo("Kiwi"));
        }

        [Test]
        public void SignedInWhileClosed_NothingLoads()
        {
            _scoreboard.Open();
            _view.Done.OnNext(Unit.Default);
            var asked = _service.Asked.Count;

            _service.SignInFromLaunch();

            Assert.That(_service.Asked, Has.Count.EqualTo(asked));
        }

        [Test]
        public void ASignInThatFails_LeavesTheOffer()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.SignedOut);
            _service.SignsIn = false;
            _scoreboard.Open();

            _view.SignIn.OnNext(Unit.Default);

            Assert.That(_service.Asked, Has.Count.EqualTo(1), "nothing loads again");
            Assert.That(_view.OffersSignIn, Is.True);
        }

        [Test]
        public void APageThatFailed_SaysThereIsNoConnection_WithoutTheSignIn()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.Failed);

            _scoreboard.Open();

            Assert.That(_view.State, Is.EqualTo("Offline"));
            Assert.That(_view.OffersSignIn, Is.False);
        }

        [Test]
        public void WhereThereIsNoBoard_ItSaysSo_WithoutTheSignIn()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.Unavailable);

            _scoreboard.Open();

            Assert.That(_view.State, Is.EqualTo("Unavailable"));
            Assert.That(_view.OffersSignIn, Is.False);
        }

        [Test]
        public void AServiceThatThrows_ShowsTheOfflineLine()
        {
            _service.Throws = true;

            _scoreboard.Open();

            Assert.That(_view.State, Is.EqualTo("Offline"));
        }

        [Test]
        public void ABoardWithNoScores_SaysSo()
        {
            _service.Answer = new LeaderboardPage(Array.Empty<LeaderboardRow>(), false, default);

            _scoreboard.Open();

            Assert.That(_view.State, Is.EqualTo("Empty"));
        }

        [Test]
        public void ALanguageChange_WritesTheRowsAgain()
        {
            _service.Answer = Page(Row(1, "Mango", 14, 751.9d));
            _scoreboard.Open();
            var asked = _service.Asked.Count;

            _localizer.UseCode("es");

            Assert.That(_view.Rows[0].Reached, Is.EqualTo("Nivel 14 en 12:31"));
            Assert.That(_service.Asked, Has.Count.EqualTo(asked), "without loading again");
        }

        [Test]
        public void ALanguageChange_WritesTheLineAgain()
        {
            _service.Answer = LeaderboardPage.Without(LeaderboardStatus.Failed);
            _scoreboard.Open();

            _localizer.UseCode("es");

            Assert.That(_view.State, Is.EqualTo("Sin conexión"));
        }

        [TestCase(0d, "0:00")]
        [TestCase(-3d, "0:00")]
        [TestCase(59.99d, "0:59")]
        [TestCase(754.2d, "12:34")]
        [TestCase(3599d, "59:59")]
        [TestCase(3600d, "1:00:00")]
        [TestCase(37230.5d, "10:20:30")]
        public void TheClock_IsMinutesAndSeconds_AndHoursPastAnHour(double seconds, string written)
        {
            Assert.That(Scoreboard.Clock(seconds), Is.EqualTo(written));
        }

        // The made-up page the Editor shows: fewer players the shorter the span, ranked best first, the player below.
        [Test]
        public void TheSamplePage_RanksItsPlayersBestFirst_WithThePlayerBelowThem()
        {
            var today = LeaderboardSample.Page(World, LeaderboardSpan.Today, Scoreboard.RowCount);
            var week = LeaderboardSample.Page(World, LeaderboardSpan.Week, Scoreboard.RowCount);
            var allTime = LeaderboardSample.Page(World, LeaderboardSpan.AllTime, Scoreboard.RowCount);

            Assert.That(today.Rows.Count, Is.LessThan(week.Rows.Count));
            Assert.That(allTime.Rows.Count, Is.EqualTo(Scoreboard.RowCount), "no more than asked for");
            foreach (var page in new[] { today, week, allTime })
            {
                Assert.That(page.Status, Is.EqualTo(LeaderboardStatus.Loaded));
                for (var i = 1; i < page.Rows.Count; i++)
                {
                    Assert.That(page.Rows[i].Value, Is.LessThan(page.Rows[i - 1].Value), $"row {i + 1} below {i}");
                    Assert.That(page.Rows[i].Rank, Is.EqualTo(i + 1));
                }

                Assert.That(page.HasPlayer, Is.True);
                Assert.That(page.Player.IsPlayer, Is.True);
                Assert.That(page.Player.Rank, Is.GreaterThan(page.Rows.Count), "below the list");
            }
        }

        private static LeaderboardRow Row(long rank, string name, int level, double seconds)
        {
            return new LeaderboardRow(rank, name, LeaderboardEntry.Reached(level, seconds).Pack(), false);
        }

        private static LeaderboardPage Page(params LeaderboardRow[] rows)
        {
            return new LeaderboardPage(rows, false, default);
        }

        private void WithCountry(string country)
        {
            _scoreboard.Dispose();
            _scoreboard = new Scoreboard(_view, _service, _localizer, new LeaderboardTargets(LeaderboardBoard.Live, country));
        }

        private sealed class FakeView : IScoreboardView
        {
            internal readonly Subject<LeaderboardRegion> Boards = new();
            internal readonly Subject<LeaderboardSpan> Tabs = new();
            internal readonly Subject<Unit> SignIn = new();
            internal readonly Subject<Unit> Done = new();

            internal bool Shown { get; private set; }
            internal string Country { get; private set; }
            internal LeaderboardRegion Board { get; private set; }
            internal LeaderboardSpan Tab { get; private set; }
            internal IReadOnlyList<ScoreboardRow> Rows { get; private set; }
            internal bool HasPinned { get; private set; }
            internal ScoreboardRow Pinned { get; private set; }
            internal string State { get; private set; }
            internal bool OffersSignIn { get; private set; }

            public IObservable<LeaderboardRegion> BoardChosen => Boards;

            public IObservable<LeaderboardSpan> TabChosen => Tabs;

            public IObservable<Unit> SignInPressed => SignIn;

            public IObservable<Unit> Closed => Done;

            public void Show()
            {
                Shown = true;
            }

            public void Hide()
            {
                Shown = false;
            }

            public void ShowBoards(string country)
            {
                Country = country;
            }

            public void ShowBoard(LeaderboardRegion board)
            {
                Board = board;
            }

            public void ShowTab(LeaderboardSpan span)
            {
                Tab = span;
            }

            public void ShowRows(IReadOnlyList<ScoreboardRow> rows, bool hasPinned, ScoreboardRow pinned)
            {
                Rows = new List<ScoreboardRow>(rows);
                HasPinned = hasPinned;
                Pinned = pinned;
                State = null;
                OffersSignIn = false;
            }

            public void ShowState(string text, bool offerSignIn)
            {
                State = text;
                OffersSignIn = offerSignIn;
            }
        }

        private sealed class FakeService : ILeaderboardService
        {
            internal readonly List<LeaderboardTarget> Targets = new();
            internal readonly List<LeaderboardSpan> Asked = new();
            internal readonly List<int> Counts = new();
            private bool _holding;

            internal LeaderboardPage Answer { get; set; } = new(Array.Empty<LeaderboardRow>(), false, default);
            internal bool Throws { get; set; }
            internal bool SignsIn { get; set; } = true;
            internal int SignIns { get; private set; }

            // The answer the last held load waits on (Hold holds the next one).
            internal TaskCompletionSource<LeaderboardPage> Held { get; private set; }

            public bool HasBoard => true;

            public bool SignedIn { get; private set; }

            public event Action<bool> SignedInChanged;

            public Task<bool> SignInAsync(CancellationToken ct)
            {
                SignIns++;
                SetSignedIn(SignsIn);
                return Task.FromResult(SignsIn);
            }

            public Task<bool> SubmitAsync(LeaderboardTarget target, long value, CancellationToken ct)
            {
                return Task.FromResult(true);
            }

            public Task<LeaderboardPage> LoadAsync(LeaderboardTarget target, LeaderboardSpan span, int count,
                CancellationToken ct)
            {
                Targets.Add(target);
                Asked.Add(span);
                Counts.Add(count);
                if (Throws)
                {
                    throw new InvalidOperationException("no connection");
                }

                if (_holding)
                {
                    _holding = false;
                    Held = new TaskCompletionSource<LeaderboardPage>();
                    return Held.Task;
                }

                return Task.FromResult(Answer);
            }

            internal void Hold()
            {
                _holding = true;
            }

            // The sign-in Play Games starts at launch, not one the scoreboard asked for.
            internal void SignInFromLaunch()
            {
                SetSignedIn(true);
            }

            private void SetSignedIn(bool signedIn)
            {
                if (SignedIn == signedIn)
                {
                    return;
                }

                SignedIn = signedIn;
                SignedInChanged?.Invoke(signedIn);
            }
        }
    }
}
