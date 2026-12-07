using System;
using UniRx;
using UnityEngine;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's balloons and what their ribbons say. The big balloon always shows: it says Play, or
    ///     Continue while a run is saved. The small one below it shows only while a run is saved and says Start over.
    ///     The Settings balloon above them always shows. Wire <see cref="Main" /> to the big balloon's
    ///     <c>ScaleDownButton</c> On Scale Complete, <see cref="StartOver" /> to the small one's and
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
    }
}
