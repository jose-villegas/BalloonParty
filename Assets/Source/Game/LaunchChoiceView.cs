using System;
using BalloonParty.Shared.Diagnostics;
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
    ///     and a new run the small one. The Settings balloon above them always shows. Wire <see cref="Main" /> to the
    ///     big balloon's <c>ScaleDownButton</c> On Scale Complete, <see cref="StartOver" /> to the small one's and
    ///     <see cref="Settings" /> to the Settings balloon's; each balloon's banner passes its tap on to its own
    ///     balloon's button, so it presses that balloon. <see cref="LaunchChoiceController" /> decides what Main and
    ///     Start over do, <see cref="LaunchSettingsController" /> what Settings does.
    /// </summary>
    public class LaunchChoiceView : MonoBehaviour, ILaunchChoiceView
    {
        [Tooltip("The big balloon, always shown.")]
        [SerializeField] private LaunchBalloonView _main;

        [Tooltip("The small balloon, shown only while a run is saved.")]
        [SerializeField] private LaunchBalloonView _startOver;

        [Tooltip("What the big balloon's ribbon says with no run saved.")]
        [SerializeField] private string _playLabel = "play";

        [Tooltip("What the big balloon's ribbon says while a run is saved.")]
        [SerializeField] private string _continueLabel = "continue";

        private readonly Subject<Unit> _mainPressed = new();
        private readonly Subject<Unit> _startOverPressed = new();
        private readonly Subject<Unit> _settingsPressed = new();

        private bool _traded;

        IObservable<Unit> ILaunchChoiceView.MainPressed => _mainPressed;

        IObservable<Unit> ILaunchChoiceView.StartOverPressed => _startOverPressed;

        IObservable<Unit> ILaunchChoiceView.SettingsPressed => _settingsPressed;

        private void OnDestroy()
        {
            _mainPressed.Dispose();
            _startOverPressed.Dispose();
            _settingsPressed.Dispose();
        }

        void ILaunchChoiceView.Offer(bool saved)
        {
            _main.Write(saved ? _continueLabel : _playLabel);
            _startOver.gameObject.SetActive(saved);
            if (saved != _traded)
            {
                TradeColours();
                _traded = saved;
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

        // The small balloon is a copy of the big one, so their graphics pair up in hierarchy order.
        private void TradeColours()
        {
            var big = _main.Balloon.GetComponentsInChildren<Graphic>(true);
            var small = _startOver.Balloon.GetComponentsInChildren<Graphic>(true);
            if (big.Length != small.Length)
            {
                Log.Error("Launch", "The launch balloons aren't copies of one balloon: their colours stay put.", this);
                return;
            }

            for (var i = 0; i < big.Length; i++)
            {
                (big[i].color, small[i].color) = (small[i].color, big[i].color);
            }
        }
    }
}
