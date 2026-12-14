using System;
using BalloonParty.Game.Leaderboard;
using Shared.Leaderboards;
using Shared.Localization;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's scoreboard. The Scoreboard balloon, or its banner, opens it (<see cref="Scoreboard" />:
    ///     the boards this build sends to, read through the app scope's <see cref="ILeaderboardService" />, and loaded
    ///     again when its <see cref="LeaderboardSubmitter" /> sends a score to the board shown), unless the screen is
    ///     already on its way into the game.
    /// </summary>
    internal sealed class LaunchScoreboardController : IStartable, IDisposable
    {
        private readonly ILaunchChoiceView _choice;
        private readonly IScoreboardView _view;
        private readonly ILaunchAscent _ascent;
        private readonly Scoreboard _scoreboard;
        private readonly CompositeDisposable _subscriptions = new();

        public LaunchScoreboardController(
            ILaunchChoiceView choice,
            IScoreboardView view,
            ILaunchAscent ascent,
            ILeaderboardService service,
            ILocalizer localizer,
            LeaderboardTargets targets,
            LeaderboardSubmitter submitter)
        {
            _choice = choice;
            _view = view;
            _ascent = ascent;
            _scoreboard = new Scoreboard(view, service, localizer, targets, submitter);
        }

        public void Start()
        {
            _view.Hide();
            _choice.ScoreboardPressed.Subscribe(_ => Open()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            _scoreboard.Dispose();
        }

        private void Open()
        {
            if (!_ascent.Triggered)
            {
                _scoreboard.Open();
            }
        }
    }
}
