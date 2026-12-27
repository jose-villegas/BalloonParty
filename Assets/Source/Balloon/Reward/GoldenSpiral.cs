using System;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.View;
using BalloonParty.Game.Run;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using MessagePipe;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Balloon.Reward
{
    internal sealed class GoldenSpiral : IStartable, ITickable, IRunResettable, IDisposable
    {
        private readonly ISubscriber<ActorHitMessage> _hits;
        private readonly ISubscriber<GameOverMessage> _gameOver;
        private readonly IGoldenSpiralView _view;
        private readonly RewardPopSlowMotion _slowMotion;
        private readonly CompositeDisposable _subscriptions = new();
        private readonly Random _random = new();

        private IBalloonModel _last;
        private bool _playing;

        public int ResetOrder => RunResetOrder.Quiesce;

        public GoldenSpiral(ISubscriber<ActorHitMessage> hits, ISubscriber<GameOverMessage> gameOver,
            IGoldenSpiralView view, RewardPopSlowMotion slowMotion)
        {
            _hits = hits;
            _gameOver = gameOver;
            _view = view;
            _slowMotion = slowMotion;
        }

        public void Start()
        {
            _hits.Subscribe(OnHit).AddTo(_subscriptions);
            _gameOver.Subscribe(_ => Stop()).AddTo(_subscriptions);
        }

        public void Tick()
        {
            // The card reveal can freeze the board. Apply only the pop dip to the reveal clock.
            if (_playing && UnscaledClock.DeltaTime > 0f)
            {
                _playing = _view.Advance(UnscaledClock.DeltaTime * _slowMotion.Scale);
            }
        }

        public void ResetRun(int generation)
        {
            Stop();
            _last = null;
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            Stop();
        }

        internal void OnHit(ActorHitMessage hit)
        {
            if (!RewardBalloonPop.TryGet(hit, out var gift) || gift is not GoldenBalloonModel ||
                ReferenceEquals(gift, _last))
            {
                return;
            }

            Stop();
            _last = gift;
            // Randomise the whole fan once, independently of gameplay's random stream.
            _view.Show(hit.WorldPosition, (float)_random.NextDouble() * 360f);
            _playing = true;
        }

        private void Stop()
        {
            if (_playing)
            {
                _view.Stop();
                _playing = false;
            }
        }
    }
}
