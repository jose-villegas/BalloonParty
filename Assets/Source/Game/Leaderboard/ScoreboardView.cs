using System;
using System.Collections.Generic;
using TMPro;
using UniRx;
using UnityEngine;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The scoreboard screen: three tabs (Today, This week, All time), a list of rows with the player's own pinned
    ///     under it when they are off it, and in the list's place one line where there are no rows to show, with a
    ///     sign-in button under it where signing in would show them, over a backdrop that closes it. Wire each tab's
    ///     On Click to <see cref="ChooseTab" /> with its <see cref="LeaderboardSpan" /> as a number, the sign-in
    ///     button's to <see cref="SignIn" />, and Done's and the backdrop's to <see cref="Close" />.
    ///     <see cref="Scoreboard" /> fills it, through <see cref="LaunchScoreboardController" />.
    /// </summary>
    public class ScoreboardView : MonoBehaviour, IScoreboardView
    {
        [Tooltip("Each tab's chosen look, in the order of LeaderboardSpan: shown on the chosen one.")]
        [SerializeField] private GameObject[] _tabChosen = Array.Empty<GameObject>();

        [Tooltip("The list, hidden while a line shows in its place.")]
        [SerializeField] private GameObject _list;

        [Tooltip("The list's rows, top first.")]
        [SerializeField] private ScoreboardRowView[] _rows = Array.Empty<ScoreboardRowView>();

        [Tooltip("Under the list, shown when the player stands below it: their own row.")]
        [SerializeField] private GameObject _pinned;

        [SerializeField] private ScoreboardRowView _pinnedRow;

        [Tooltip("The line shown in place of the list: loading, no connection, not signed in, no board, no scores.")]
        [SerializeField] private GameObject _state;

        [SerializeField] private TMP_Text _stateText;

        [Tooltip("Under the line, shown where signing in would show the board.")]
        [SerializeField] private GameObject _signIn;

        private readonly Subject<LeaderboardSpan> _tabChosenPressed = new();
        private readonly Subject<Unit> _signInPressed = new();
        private readonly Subject<Unit> _closed = new();

        IObservable<LeaderboardSpan> IScoreboardView.TabChosen => _tabChosenPressed;

        IObservable<Unit> IScoreboardView.SignInPressed => _signInPressed;

        IObservable<Unit> IScoreboardView.Closed => _closed;

        private void OnDestroy()
        {
            _tabChosenPressed.Dispose();
            _signInPressed.Dispose();
            _closed.Dispose();
        }

        void IScoreboardView.Show()
        {
            gameObject.SetActive(true);
        }

        void IScoreboardView.Hide()
        {
            gameObject.SetActive(false);
        }

        void IScoreboardView.ShowTab(LeaderboardSpan span)
        {
            for (var i = 0; i < _tabChosen.Length; i++)
            {
                if (_tabChosen[i] != null)
                {
                    _tabChosen[i].SetActive(i == (int)span);
                }
            }
        }

        void IScoreboardView.ShowRows(IReadOnlyList<ScoreboardRow> rows, bool hasPinned, ScoreboardRow pinned)
        {
            for (var i = 0; i < _rows.Length; i++)
            {
                var shown = i < rows.Count;
                _rows[i].gameObject.SetActive(shown);
                if (shown)
                {
                    _rows[i].Show(rows[i]);
                }
            }

            _pinned.SetActive(hasPinned);
            if (hasPinned)
            {
                _pinnedRow.Show(pinned);
            }

            _state.SetActive(false);
            _list.SetActive(true);
        }

        void IScoreboardView.ShowState(string text, bool offerSignIn)
        {
            _stateText.text = text;
            _signIn.SetActive(offerSignIn);
            _list.SetActive(false);
            _state.SetActive(true);
        }

        public void ChooseTab(int span)
        {
            if (Enum.IsDefined(typeof(LeaderboardSpan), span))
            {
                _tabChosenPressed.OnNext((LeaderboardSpan)span);
            }
        }

        public void SignIn()
        {
            _signInPressed.OnNext(Unit.Default);
        }

        public void Close()
        {
            _closed.OnNext(Unit.Default);
        }
    }
}
