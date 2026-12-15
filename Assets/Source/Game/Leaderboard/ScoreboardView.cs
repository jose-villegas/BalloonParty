using System;
using System.Collections.Generic;
using BalloonParty.UI;
using Shared.Leaderboards;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The scoreboard screen: two board tabs (World, and the player's country, its flag beside its code), three
    ///     time tabs (Today, This week, All time), a list of rows with the player's own pinned under it when they are
    ///     off it, and in the list's place one line where there are no rows to show, with a sign-in button under it
    ///     where signing in would show them, over a backdrop that closes it. Wire each board tab's On Click to
    ///     <see cref="ChooseBoard" /> with its <see cref="LeaderboardRegion" /> as a number, each time tab's to
    ///     <see cref="ChooseTab" /> with its <see cref="LeaderboardSpan" />, the sign-in button's to
    ///     <see cref="SignIn" />, and Done's and the backdrop's to <see cref="Close" />.
    ///     <see cref="Scoreboard" /> fills it, through <see cref="LaunchScoreboardController" />.
    /// </summary>
    public class ScoreboardView : MonoBehaviour, IScoreboardView
    {
        [SerializeField] private PopupFloat _float;

        [Tooltip("Each tab's chosen look, in the order of LeaderboardSpan: shown on the chosen one.")]
        [SerializeField] private GameObject[] _tabChosen = Array.Empty<GameObject>();

        [Tooltip("Each board tab's chosen look, in the order of LeaderboardRegion: shown on the chosen one.")]
        [SerializeField] private GameObject[] _boardChosen = Array.Empty<GameObject>();

        [Tooltip("The country's tab, hidden when the player's country has no board.")]
        [SerializeField] private GameObject _countryTab;

        [Tooltip("The country's flag on its tab, over both its looks.")]
        [SerializeField] private Image _countryFlag;

        [Tooltip("The country's code on its tab, in its plain and its chosen look.")]
        [SerializeField] private TMP_Text[] _countryCodes = Array.Empty<TMP_Text>();

        [Tooltip("The countries' flags, each named by its country's code in lower case (br).")]
        [SerializeField] private Sprite[] _flags = Array.Empty<Sprite>();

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

        private readonly Subject<LeaderboardRegion> _boardChosenPressed = new();
        private readonly Subject<LeaderboardSpan> _tabChosenPressed = new();
        private readonly Subject<Unit> _signInPressed = new();
        private readonly Subject<Unit> _closed = new();

        IObservable<LeaderboardRegion> IScoreboardView.BoardChosen => _boardChosenPressed;

        IObservable<LeaderboardSpan> IScoreboardView.TabChosen => _tabChosenPressed;

        IObservable<Unit> IScoreboardView.SignInPressed => _signInPressed;

        IObservable<Unit> IScoreboardView.Closed => _closed;

        private void OnDestroy()
        {
            _boardChosenPressed.Dispose();
            _tabChosenPressed.Dispose();
            _signInPressed.Dispose();
            _closed.Dispose();
        }

        void IScoreboardView.Show()
        {
            _float.Open();
        }

        void IScoreboardView.Hide()
        {
            _float.Close();
        }

        void IScoreboardView.ShowBoards(string country)
        {
            var hasCountry = !string.IsNullOrEmpty(country);
            if (_countryTab != null)
            {
                _countryTab.SetActive(hasCountry);
            }

            if (!hasCountry)
            {
                return;
            }

            foreach (var code in _countryCodes)
            {
                if (code != null)
                {
                    code.text = country;
                }
            }

            if (_countryFlag != null)
            {
                _countryFlag.sprite = FlagOf(country);
                _countryFlag.enabled = _countryFlag.sprite != null;
            }
        }

        void IScoreboardView.ShowBoard(LeaderboardRegion board)
        {
            MarkChosen(_boardChosen, (int)board);
        }

        void IScoreboardView.ShowTab(LeaderboardSpan span)
        {
            MarkChosen(_tabChosen, (int)span);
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

        public void ChooseBoard(int board)
        {
            if (Enum.IsDefined(typeof(LeaderboardRegion), board))
            {
                _boardChosenPressed.OnNext((LeaderboardRegion)board);
            }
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

        private static void MarkChosen(IReadOnlyList<GameObject> chosen, int index)
        {
            for (var i = 0; i < chosen.Count; i++)
            {
                if (chosen[i] != null)
                {
                    chosen[i].SetActive(i == index);
                }
            }
        }

        private Sprite FlagOf(string country)
        {
            foreach (var flag in _flags)
            {
                if (flag != null && string.Equals(flag.name, country, StringComparison.OrdinalIgnoreCase))
                {
                    return flag;
                }
            }

            return null;
        }
    }
}
