using System;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.UI;
using Cysharp.Threading.Tasks;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's balloons and what their ribbons say. The big balloon always shows: it says Play, or
    ///     Continue while a run is saved. The small one below it shows only while a run is saved and says Start over.
    ///     The colours go with the roles: the big balloon is built in Play's (the <c>GameStarter</c> balloon's) and
    ///     the small one in Continue's, and while a run is saved the two trade them, Continue being the big balloon
    ///     and a new run the small one. The Scoreboard and Settings balloons above them, side by side, always show.
    ///     Wire <see cref="Main" /> to the big balloon's <c>ScaleDownButton</c> On Scale Complete,
    ///     <see cref="StartOver" /> to the small one's, <see cref="Settings" /> to the Settings balloon's and
    ///     <see cref="Scoreboard" /> to the Scoreboard balloon's; each balloon's banner passes its tap on to its own
    ///     balloon's button, so it presses that balloon. <see cref="LaunchChoiceController" /> decides what Main and
    ///     Start over do, <see cref="LaunchSettingsController" /> what Settings does and
    ///     <see cref="LaunchScoreboardController" /> what Scoreboard does.
    /// </summary>
    public class LaunchChoiceView : MonoBehaviour, ILaunchChoiceView
    {
        [Tooltip("The big balloon, always shown.")]
        [SerializeField] private LaunchBalloonView _main;

        [Tooltip("The small balloon, shown only while a run is saved.")]
        [SerializeField] private LaunchBalloonView _startOver;

        [Tooltip("The Settings balloon, always shown.")]
        [SerializeField] private LaunchBalloonView _settings;

        [Tooltip("The Scoreboard balloon, always shown.")]
        [SerializeField] private LaunchBalloonView _scoreboard;

        [Tooltip("The ad mark on the big balloon, shown while Continue plays an ad.")]
        [SerializeField] private GameObject _adBadge;

        private readonly Subject<Unit> _mainPressed = new();
        private readonly Subject<Unit> _startOverPressed = new();
        private readonly Subject<Unit> _settingsPressed = new();
        private readonly Subject<Unit> _scoreboardPressed = new();

        private bool _traded;

        IObservable<Unit> ILaunchChoiceView.MainPressed => _mainPressed;

        IObservable<Unit> ILaunchChoiceView.StartOverPressed => _startOverPressed;

        IObservable<Unit> ILaunchChoiceView.SettingsPressed => _settingsPressed;

        IObservable<Unit> ILaunchChoiceView.ScoreboardPressed => _scoreboardPressed;

        private void OnDestroy()
        {
            _mainPressed.Dispose();
            _startOverPressed.Dispose();
            _settingsPressed.Dispose();
            _scoreboardPressed.Dispose();
        }

        void ILaunchChoiceView.Offer(bool saved)
        {
            _startOver.gameObject.SetActive(saved);
            if (saved != _traded)
            {
                TradeColours();
                _traded = saved;
            }
        }

        void ILaunchChoiceView.AskForAd(Func<UniTask<bool>> ask)
        {
            _main.Balloon.GetComponent<ScaleDownButton>().AskFirst = ask;
            if (_adBadge != null)
            {
                _adBadge.SetActive(true);
            }
        }

        void ILaunchChoiceView.Write(string main, string startOver, string settings, string scoreboard)
        {
            _main.Write(main);
            _startOver.Write(startOver);
            _settings.Write(settings);

            // A launch screen built before the scoreboard has no balloon for it.
            if (_scoreboard != null)
            {
                _scoreboard.Write(scoreboard);
            }
        }

        public void Main()
        {
            _mainPressed.OnNext(Unit.Default);
        }

        public void StartOver()
        {
            _startOverPressed.OnNext(Unit.Default);
        }

        public void Settings()
        {
            _settingsPressed.OnNext(Unit.Default);
        }

        public void Scoreboard()
        {
            _scoreboardPressed.OnNext(Unit.Default);
        }

        // The small balloon is a copy of the big one but for the ad mark, the big one's last child, so their
        // graphics pair up in hierarchy order.
        private void TradeColours()
        {
            var big = _main.Balloon.GetComponentsInChildren<Graphic>(true);
            var small = _startOver.Balloon.GetComponentsInChildren<Graphic>(true);
            var marks = _adBadge != null ? _adBadge.GetComponentsInChildren<Graphic>(true).Length : 0;
            if (big.Length - marks != small.Length)
            {
                Log.Error("Launch", "The launch balloons aren't copies of one balloon: their colours stay put.", this);
                return;
            }

            for (var i = 0; i < small.Length; i++)
            {
                (big[i].color, small[i].color) = (small[i].color, big[i].color);
            }
        }
    }
}
