using System;
using System.Collections.Generic;
using Shared.Leaderboards;
using UniRx;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>A row as the scoreboard shows it: each part written out, the player's own marked.</summary>
    internal readonly struct ScoreboardRow
    {
        internal string Rank { get; }
        internal string Name { get; }

        /// <summary>The level reached and the time it took.</summary>
        internal string Reached { get; }

        internal bool IsPlayer { get; }

        internal ScoreboardRow(string rank, string name, string reached, bool isPlayer)
        {
            Rank = rank;
            Name = name;
            Reached = reached;
            IsPlayer = isPlayer;
        }
    }

    /// <summary>The scoreboard's two boards: the world's, and the player's country's.</summary>
    internal enum ScoreboardBoard
    {
        World,
        Country
    }

    /// <summary>The scoreboard screen as <see cref="Scoreboard" /> sees it.</summary>
    internal interface IScoreboardView
    {
        /// <summary>A board's tab was pressed: the world's or the country's.</summary>
        IObservable<ScoreboardBoard> BoardChosen { get; }

        /// <summary>A tab was pressed: Today, This week or All time.</summary>
        IObservable<LeaderboardSpan> TabChosen { get; }

        /// <summary>Sign in was pressed, where the screen offers it.</summary>
        IObservable<Unit> SignInPressed { get; }

        /// <summary>Done, or a tap beside the screen.</summary>
        IObservable<Unit> Closed { get; }

        void Show();

        void Hide();

        /// <summary>
        ///     Shows the country's tab, its flag and its code, beside the world's; with no country (empty), the
        ///     world's alone.
        /// </summary>
        void ShowBoards(string country);

        /// <summary>Marks the chosen board's tab.</summary>
        void ShowBoard(ScoreboardBoard board);

        /// <summary>Marks the chosen tab.</summary>
        void ShowTab(LeaderboardSpan span);

        /// <summary>
        ///     Shows these rows in the list, and under them, when <paramref name="hasPinned" />, the player's own row
        ///     from below the list.
        /// </summary>
        void ShowRows(IReadOnlyList<ScoreboardRow> rows, bool hasPinned, ScoreboardRow pinned);

        /// <summary>One line in place of the list, with the sign-in button under it when <paramref name="offerSignIn" />.</summary>
        void ShowState(string text, bool offerSignIn);
    }
}
