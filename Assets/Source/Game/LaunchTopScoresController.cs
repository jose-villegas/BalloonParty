using System;
using System.Collections.Generic;
using System.Threading;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using Shared.Leaderboards;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The names on the Scoreboard balloon's three lower ribbons: the world's board's top three this week, read as
    ///     the launch screen opens, and again when the player signs in or a score of theirs reaches that board. A
    ///     board that can't be read leaves the ribbons as they are: none, until one was.
    /// </summary>
    internal sealed class LaunchTopScoresController : IStartable, IDisposable
    {
        internal const int Places = 3;

        private readonly ILaunchChoiceView _choice;
        private readonly ILeaderboardService _service;
        private readonly LeaderboardTargets _targets;
        private readonly LeaderboardSubmitter _submitter;
        private readonly CancellationTokenSource _lifetime = new();

        private int _asked;

        public LaunchTopScoresController(
            ILaunchChoiceView choice,
            ILeaderboardService service,
            LeaderboardTargets targets,
            LeaderboardSubmitter submitter)
        {
            _choice = choice;
            _service = service;
            _targets = targets;
            _submitter = submitter;
        }

        public void Start()
        {
            _service.SignedInChanged += OnSignedInChanged;
            _submitter.Sent += OnSent;
            LoadAsync().Forget();
        }

        public void Dispose()
        {
            _service.SignedInChanged -= OnSignedInChanged;
            _submitter.Sent -= OnSent;
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private async UniTaskVoid LoadAsync()
        {
            var question = ++_asked;
            var token = _lifetime.Token;
            LeaderboardPage page;
            try
            {
                page = await _service.LoadAsync(_targets.World, LeaderboardSpan.Week, Places, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Log.Warn("Launch", $"The week's top scores couldn't load: {exception.Message}");
                return;
            }

            if (question != _asked || token.IsCancellationRequested || page?.Status != LeaderboardStatus.Loaded)
            {
                return;
            }

            var names = new List<string>(Places);
            for (var i = 0; i < page.Rows.Count && i < Places; i++)
            {
                names.Add(page.Rows[i].Name);
            }

            _choice.ShowTopScores(names);
        }

        private void OnSignedInChanged(bool signedIn)
        {
            if (signedIn)
            {
                LoadAsync().Forget();
            }
        }

        private void OnSent(LeaderboardTarget target)
        {
            if (target.Equals(_targets.World))
            {
                LoadAsync().Forget();
            }
        }
    }
}
