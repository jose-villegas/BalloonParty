using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using BalloonParty.Localization;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using UniRx;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     What the scoreboard screen does: opens on the tab last shown (All time the first time), loads that tab's
    ///     page through <see cref="ILeaderboardService" /> with a loading line meanwhile, and shows its rows unpacked
    ///     (<see cref="LeaderboardEntry" />): rank, name, and the level reached with the time it took. The player's own
    ///     row is marked, and pinned under the list when they stand below it. A page that didn't load shows one line
    ///     in its place: not signed in, with the sign-in button; no connection; no board here; or no scores yet. The
    ///     tab loads again whenever the player signs in while it shows, from the button or the sign-in at launch. Only the answer for the tab last asked for is shown, and none
    ///     once the screen is closed. What it wrote is written again in a new language.
    /// </summary>
    internal sealed class Scoreboard : IDisposable
    {
        /// <summary>How many of the top rows a page shows.</summary>
        internal const int RowCount = 8;

        private readonly IScoreboardView _view;
        private readonly ILeaderboardService _service;
        private readonly ILocalizer _localizer;
        private readonly LeaderboardBoard _board;
        private readonly CompositeDisposable _subscriptions = new();
        private readonly CancellationTokenSource _lifetime = new();

        private LeaderboardSpan _span = LeaderboardSpan.AllTime;
        private bool _open;
        private int _asked;
        private Action _shown;

        internal Scoreboard(IScoreboardView view, ILeaderboardService service, ILocalizer localizer,
            LeaderboardBoard board)
        {
            _view = view;
            _service = service;
            _localizer = localizer;
            _board = board;
            _view.TabChosen.Subscribe(Choose).AddTo(_subscriptions);
            _view.SignInPressed.Subscribe(_ => SignInAsync().Forget()).AddTo(_subscriptions);
            _service.SignedIn.Skip(1).Where(signedIn => signedIn).Subscribe(_ => SignedIn()).AddTo(_subscriptions);
            _view.Closed.Subscribe(_ => Close()).AddTo(_subscriptions);
            _localizer.Language.Skip(1).Subscribe(_ => WriteAgain()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        internal void Open()
        {
            _open = true;
            _view.Show();
            Load();
        }

        internal void Close()
        {
            _open = false;
            _asked++;
            _shown = null;
            _view.Hide();
        }

        /// <summary>A run clock's seconds as numbers, <c>m:ss</c> or past an hour <c>h:mm:ss</c>, cut to the second below.</summary>
        internal static string Clock(double seconds)
        {
            var whole = seconds > 0d ? (long)Math.Floor(seconds) : 0L;
            var hours = whole / 3600L;
            var minutes = whole / 60L % 60L;
            var rest = whole % 60L;
            return hours > 0L
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", hours, minutes, rest)
                : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", minutes, rest);
        }

        private void Choose(LeaderboardSpan span)
        {
            if (!_open)
            {
                return;
            }

            _span = span;
            Load();
        }

        private void Load()
        {
            var asked = ++_asked;
            _view.ShowTab(_span);
            Show(() => _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Loading), false));
            LoadAsync(asked, _span).Forget();
        }

        private async UniTaskVoid LoadAsync(int asked, LeaderboardSpan span)
        {
            LeaderboardPage page;
            try
            {
                page = await _service.LoadAsync(_board, span, RowCount, _lifetime.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Leaderboard", $"The scoreboard couldn't load: {e.Message}");
                page = LeaderboardPage.Without(LeaderboardStatus.Failed);
            }

            if (asked == _asked && page != null)
            {
                Show(() => Write(page));
            }
        }

        // A sign-in that succeeds turns SignedIn true, which loads the tab again.
        private async UniTaskVoid SignInAsync()
        {
            try
            {
                await _service.SignInAsync(_lifetime.Token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Log.Warn("Leaderboard", $"The sign-in failed: {e.Message}");
            }
        }

        private void SignedIn()
        {
            if (_open)
            {
                Load();
            }
        }

        private void Write(LeaderboardPage page)
        {
            switch (page.Status)
            {
                case LeaderboardStatus.SignedOut:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.SignedOut), true);
                    return;
                case LeaderboardStatus.Failed:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Offline), false);
                    return;
                case LeaderboardStatus.Unavailable:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Unavailable), false);
                    return;
            }

            var rows = new List<ScoreboardRow>(page.Rows.Count);
            var listed = false;
            foreach (var row in page.Rows)
            {
                rows.Add(Written(row));
                listed |= row.IsPlayer;
            }

            if (rows.Count == 0 && !page.HasPlayer)
            {
                _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Empty), false);
                return;
            }

            var pinned = page.HasPlayer && !listed;
            _view.ShowRows(rows, pinned, pinned ? Written(page.Player) : default);
        }

        private ScoreboardRow Written(LeaderboardRow row)
        {
            var entry = LeaderboardEntry.Unpack(row.Value);
            var reached = _localizer.Format(LocalizationKeys.Scoreboard.Reached, LocalizationArgs.Level, entry.Level,
                LocalizationArgs.Time, Clock(entry.Seconds));
            return new ScoreboardRow(row.Rank.ToString(CultureInfo.InvariantCulture), row.Name, reached, row.IsPlayer);
        }

        private void Show(Action write)
        {
            _shown = write;
            write();
        }

        private void WriteAgain()
        {
            if (_open)
            {
                _shown?.Invoke();
            }
        }
    }
}
