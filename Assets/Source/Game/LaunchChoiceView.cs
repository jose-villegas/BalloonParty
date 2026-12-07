using System;
using UniRx;
using UnityEngine;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's two balloons and what their ribbons say. The big balloon always shows: it says Play,
    ///     or Continue while a run is saved. The small one shows only while a run is saved and says Start over. Wire
    ///     <see cref="Main" /> to the big balloon's <c>ScaleDownButton</c> On Scale Complete and
    ///     <see cref="StartOver" /> to the small one's; the banner passes its tap on to the big balloon's button, so
    ///     it presses that balloon. <see cref="LaunchChoiceController" /> decides what each press does.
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

        IObservable<Unit> ILaunchChoiceView.MainPressed => _mainPressed;

        IObservable<Unit> ILaunchChoiceView.StartOverPressed => _startOverPressed;

        private void OnDestroy()
        {
            _mainPressed.Dispose();
            _startOverPressed.Dispose();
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
    }
}
