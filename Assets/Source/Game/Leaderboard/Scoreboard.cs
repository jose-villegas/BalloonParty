using System;
using System.Collections.Generic;
using System.Globalization;
using BalloonParty.Localization;
using Shared.Leaderboards;
using Shared.Localization;
using UniRx;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The scoreboard screen over the package's <see cref="LeaderboardBrowser" />, which chooses the page, loads it
    ///     and says what to show: the board and the tab last shown (the world's and All time the first time; the
    ///     player's country's board has a tab beside the world's when it has one, <see cref="LeaderboardTargets" />),
    ///     a loading line meanwhile, then the rows or one line in their place. This writes each in the game's words:
    ///     rows unpacked (<see cref="LeaderboardEntry" />) to rank, name, and the level reached with the time it took,
    ///     the player's own marked and pinned under the list when they stand below it; or not signed in, with the
    ///     sign-in button; no connection; no board here; or no scores yet. What it wrote is written again in a new
    ///     language.
    /// </summary>
    internal sealed class Scoreboard : IDisposable
    {
        /// <summary>How many of the top rows a page shows.</summary>
        internal const int RowCount = 8;

        private readonly IScoreboardView _view;
        private readonly ILocalizer _localizer;
        private readonly LeaderboardTargets _targets;
        private readonly LeaderboardBrowser _browser;
        private readonly CompositeDisposable _subscriptions = new();

        /// <param name="submitter">The game's, to load the board shown again when a score reaches it; null not to.</param>
        internal Scoreboard(IScoreboardView view, ILeaderboardService service, ILocalizer localizer,
            LeaderboardTargets targets, LeaderboardSubmitter submitter = null)
        {
            _view = view;
            _localizer = localizer;
            _targets = targets;
            _browser = new LeaderboardBrowser(service, targets, RowCount, submitter);
            _browser.Shown += Write;
            _view.BoardChosen.Subscribe(_browser.Choose).AddTo(_subscriptions);
            _view.TabChosen.Subscribe(_browser.Choose).AddTo(_subscriptions);
            _view.SignInPressed.Subscribe(_ => _browser.SignIn()).AddTo(_subscriptions);
            _view.Closed.Subscribe(_ => Close()).AddTo(_subscriptions);
            _localizer.LanguageChanges().Subscribe(_ => WriteAgain()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _browser.Shown -= Write;
            _browser.Dispose();
            _subscriptions.Dispose();
        }

        internal void Open()
        {
            _view.Show();
            _view.ShowBoards(_targets.HasCountry ? _targets.Country.Country : string.Empty);
            _browser.Open();
        }

        internal void Close()
        {
            _browser.Close();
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

        private void Write(LeaderboardShown shown)
        {
            _view.ShowBoard(shown.Target.IsWorld ? LeaderboardRegion.World : LeaderboardRegion.Country);
            _view.ShowTab(shown.Span);
            switch (shown.Showing)
            {
                case LeaderboardShowing.Loading:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Loading), false);
                    return;
                case LeaderboardShowing.SignedOut:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.SignedOut), true);
                    return;
                case LeaderboardShowing.Offline:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Offline), false);
                    return;
                case LeaderboardShowing.Unavailable:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Unavailable), false);
                    return;
                case LeaderboardShowing.Empty:
                    _view.ShowState(_localizer.Get(LocalizationKeys.Scoreboard.Empty), false);
                    return;
            }

            var rows = new List<ScoreboardRow>(shown.Rows.Count);
            foreach (var row in shown.Rows)
            {
                rows.Add(Written(row));
            }

            _view.ShowRows(rows, shown.HasPinned, shown.HasPinned ? Written(shown.Pinned) : default);
        }

        private ScoreboardRow Written(LeaderboardRow row)
        {
            var entry = LeaderboardEntry.Unpack(row.Value);
            var reached = _localizer.Format(LocalizationKeys.Scoreboard.Reached, LocalizationArgs.Level, entry.Level,
                LocalizationArgs.Time, Clock(entry.Seconds));
            return new ScoreboardRow(row.Rank.ToString(CultureInfo.InvariantCulture), row.Name, reached, row.IsPlayer);
        }

        private void WriteAgain()
        {
            if (_browser.IsOpen)
            {
                Write(_browser.Last);
            }
        }
    }
}
