using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BalloonParty.Game;
using NSubstitute;
using NUnit.Framework;
using Shared.Leaderboards;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     When the names on the Scoreboard balloon's lower ribbons are read, and which. The service answers when the
    ///     test says, and what waits on it goes on at once.
    /// </summary>
    [TestFixture]
    public class LaunchTopScoresControllerTests
    {
        private SynchronizationContext _context;
        private FakeService _service;
        private LeaderboardTargets _targets;
        private LeaderboardSubmitter _submitter;
        private LaunchTopScoresController _controller;
        private List<string[]> _shown;

        [SetUp]
        public void SetUp()
        {
            _context = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            _service = new FakeService();
            _targets = new LeaderboardTargets(LeaderboardBoard.Live, "BR");
            _submitter = new LeaderboardSubmitter(_service, Substitute.For<IUnsentScoreStore>(), _targets);
            _shown = new List<string[]>();
            var choice = Substitute.For<ILaunchChoiceView>();
            choice.When(view => view.ShowTopScores(Arg.Any<IReadOnlyList<string>>()))
                .Do(call => _shown.Add(new List<string>(call.Arg<IReadOnlyList<string>>()).ToArray()));
            _controller = new LaunchTopScoresController(choice, _service, _targets, _submitter);
        }

        [TearDown]
        public void TearDown()
        {
            _submitter.Dispose();
            SynchronizationContext.SetSynchronizationContext(_context);
        }

        [Test]
        public void Opening_ReadsTheWorldsTopThreeThisWeek_AndShowsTheirNamesInOrder()
        {
            _controller.Start();

            Assert.That(_service.Asked, Is.EqualTo(new[] { (_targets.World, LeaderboardSpan.Week, 3) }));
            Assert.That(_shown, Is.Empty, "nothing until the board answers");

            _service.Answer(0, PageOf("Mango", "Kiwi", "Rosa"));

            Assert.That(_shown, Is.EqualTo(new[] { new[] { "Mango", "Kiwi", "Rosa" } }));
            _controller.Dispose();
        }

        [Test]
        public void AWeekWithOneScore_ShowsThatOneAlone()
        {
            _controller.Start();
            _service.Answer(0, PageOf("Mango"));

            Assert.That(_shown, Is.EqualTo(new[] { new[] { "Mango" } }));
            _controller.Dispose();
        }

        [TestCase(LeaderboardStatus.SignedOut)]
        [TestCase(LeaderboardStatus.Failed)]
        [TestCase(LeaderboardStatus.Unavailable)]
        public void ABoardThatCantBeRead_ShowsNothing(LeaderboardStatus status)
        {
            _controller.Start();
            _service.Answer(0, LeaderboardPage.Without(status));

            Assert.That(_shown, Is.Empty);
            _controller.Dispose();
        }

        [Test]
        public void SigningIn_ReadsThemAgain_AndOnlyTheLastAnswerCounts()
        {
            _controller.Start();
            _service.RaiseSignedIn(false);
            Assert.That(_service.Asked, Has.Count.EqualTo(1), "signing out asks nothing");

            _service.RaiseSignedIn(true);
            Assert.That(_service.Asked, Has.Count.EqualTo(2));

            _service.Answer(1, PageOf("New"));
            _service.Answer(0, PageOf("Old"));

            Assert.That(_shown, Is.EqualTo(new[] { new[] { "New" } }));
            _controller.Dispose();
        }

        // A score goes to both of the player's boards, and only the world's is on the ribbons.
        [Test]
        public void AScoreReachingTheWorldsBoard_ReadsThemAgain_Once()
        {
            _controller.Start();

            _submitter.Submit(100);

            Assert.That(_service.Asked, Has.Count.EqualTo(2));
            _controller.Dispose();
        }

        [Test]
        public void LeavingTheLaunchScreen_DropsAnAnswerOnItsWay()
        {
            _controller.Start();
            _controller.Dispose();

            _service.Answer(0, PageOf("Mango"));
            _service.RaiseSignedIn(true);

            Assert.That(_shown, Is.Empty);
            Assert.That(_service.Asked, Has.Count.EqualTo(1), "and asks nothing more");
        }

        private static LeaderboardPage PageOf(params string[] names)
        {
            var rows = new LeaderboardRow[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                rows[i] = new LeaderboardRow(i + 1, names[i], 1000 - i, false);
            }

            return new LeaderboardPage(rows, false, default);
        }

        private sealed class FakeService : ILeaderboardService
        {
            internal readonly List<(LeaderboardTarget Target, LeaderboardSpan Span, int Count)> Asked = new();

            private readonly List<TaskCompletionSource<LeaderboardPage>> _answers = new();

            public event Action<bool> SignedInChanged;

            public bool HasBoard => true;

            public bool SignedIn => false;

            public Task<bool> SignInAsync(CancellationToken ct)
            {
                return Task.FromResult(true);
            }

            public Task<bool> SubmitAsync(LeaderboardTarget target, long value, CancellationToken ct)
            {
                return Task.FromResult(true);
            }

            public Task<LeaderboardPage> LoadAsync(
                LeaderboardTarget target, LeaderboardSpan span, int count, CancellationToken ct)
            {
                Asked.Add((target, span, count));
                var answer = new TaskCompletionSource<LeaderboardPage>();
                _answers.Add(answer);
                return answer.Task;
            }

            internal void Answer(int question, LeaderboardPage page)
            {
                _answers[question].SetResult(page);
            }

            internal void RaiseSignedIn(bool signedIn)
            {
                SignedInChanged?.Invoke(signedIn);
            }
        }
    }
}
