using System;
using BalloonParty.Game.Run;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     What the launch screen's balloons do. With no run saved the big balloon (and the banner) is Play: it
    ///     starts a new run. While a run is saved it is Continue: it hands the resume to the game
    ///     (<see cref="IRunResumeRequest" />), which restores the run behind the launch screen, and the small Start
    ///     over balloon starts a new run in its place. Either way out plays the same ascent into the game, and only
    ///     the first press counts.
    /// </summary>
    internal sealed class LaunchChoiceController : IStartable, IDisposable
    {
        private readonly ILaunchChoiceView _view;
        private readonly ILaunchAscent _ascent;
        private readonly IRunSave _save;
        private readonly IRunResumeRequest _request;
        private readonly CompositeDisposable _subscriptions = new();

        private bool _saved;

        public LaunchChoiceController(
            ILaunchChoiceView view,
            ILaunchAscent ascent,
            IRunSave save,
            IRunResumeRequest request)
        {
            _view = view;
            _ascent = ascent;
            _save = save;
            _request = request;
        }

        public void Start()
        {
            _saved = _save.TryLoad(out _);
            _view.Offer(_saved);
            _view.MainPressed.Subscribe(_ => Leave(_saved)).AddTo(_subscriptions);
            _view.StartOverPressed.Subscribe(_ => Leave(false)).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        // A new run needs nothing from here: the game starts one unless a resume is waiting, and the save goes with it.
        private void Leave(bool resume)
        {
            if (_ascent.Triggered)
            {
                return;
            }

            if (resume)
            {
                _request.Request();
            }

            _ascent.Play();
        }
    }
}
