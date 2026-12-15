using System;
using System.Threading;
using BalloonParty.Game.Run;
using BalloonParty.Localization;
using Cysharp.Threading.Tasks;
using Shared.Localization;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     What the launch screen's balloons do. With no run saved the big balloon (and the banner) is Play: it
    ///     starts a new run. While a run is saved it is Continue: it hands the resume to the game
    ///     (<see cref="IRunResumeRequest" />), which restores the run behind the launch screen, and the small Start
    ///     over balloon starts a new run in its place. Continuing a lost run may cost an ad (<see cref="IContinueGate" />):
    ///     the big balloon's ribbon says so and the balloon asks for it before it goes, and any other balloon's
    ///     press calls off one still loading. Either way out plays the same ascent into the game, and only
    ///     the first press counts. The ribbons are written in the player's language, and again when it changes.
    /// </summary>
    internal sealed class LaunchChoiceController : IStartable, IDisposable
    {
        private readonly ILaunchChoiceView _view;
        private readonly ILaunchAscent _ascent;
        private readonly IRunSave _save;
        private readonly IRunResumeRequest _request;
        private readonly ILocalizer _localizer;
        private readonly IContinueGate _gate;
        private readonly CompositeDisposable _subscriptions = new();

        private bool _saved;
        private bool _needsAd;
        private CancellationTokenSource _ad;

        public LaunchChoiceController(
            ILaunchChoiceView view,
            ILaunchAscent ascent,
            IRunSave save,
            IRunResumeRequest request,
            ILocalizer localizer,
            IContinueGate gate)
        {
            _view = view;
            _ascent = ascent;
            _save = save;
            _request = request;
            _localizer = localizer;
            _gate = gate;
        }

        public void Start()
        {
            _saved = _save.TryLoad(out _);
            _view.Offer(_saved);
            _needsAd = _saved && _gate.NeedsAd;
            if (_needsAd)
            {
                _view.AskForAd(PassGateAsync);
                Observable.Merge(_view.StartOverPressed, _view.SettingsPressed, _view.ScoreboardPressed)
                    .Subscribe(_ => CallOffAd()).AddTo(_subscriptions);
            }

            WriteRibbons();
            _localizer.LanguageChanges().Subscribe(_ => WriteRibbons()).AddTo(_subscriptions);
            _view.MainPressed.Subscribe(_ => Leave(_saved)).AddTo(_subscriptions);
            _view.StartOverPressed.Subscribe(_ => Leave(false)).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            CallOffAd();
        }

        private UniTask<bool> PassGateAsync()
        {
            CallOffAd();
            _ad = new CancellationTokenSource();
            return _gate.TryPassAsync(_ad.Token);
        }

        private void CallOffAd()
        {
            _ad?.Cancel();
            _ad?.Dispose();
            _ad = null;
        }

        private void WriteRibbons()
        {
            _view.Write(_localizer.Get(_saved ? LocalizationKeys.Launch.Continue : LocalizationKeys.Launch.Play),
                _needsAd ? _localizer.Get(LocalizationKeys.GameOver.Ad) : null,
                _localizer.Get(LocalizationKeys.Launch.StartOver), _localizer.Get(LocalizationKeys.Launch.Settings),
                _localizer.Get(LocalizationKeys.Launch.Scoreboard));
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
