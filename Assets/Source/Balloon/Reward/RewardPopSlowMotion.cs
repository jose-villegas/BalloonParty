using System;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Game.Run;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Pause;
using MessagePipe;
using UniRx;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Balloon.Reward
{
    internal sealed class RewardPopSlowMotion : IStartable, ITickable, IRunResettable, IDisposable
    {
        private readonly ISubscriber<ActorHitMessage> _hits;
        private readonly ISubscriber<GameOverMessage> _gameOver;
        private readonly IRewardBalloonSettings _settings;
        private readonly ITimeScaleClaims _timeScale;
        private readonly CompositeDisposable _subscriptions = new();

        private float _remaining;

        public int ResetOrder => RunResetOrder.Quiesce;
        internal float Scale { get; private set; } = 1f;

        public RewardPopSlowMotion(ISubscriber<ActorHitMessage> hits, ISubscriber<GameOverMessage> gameOver,
            IBalloonsConfiguration balloons, ITimeScaleClaims timeScale)
        {
            _hits = hits;
            _gameOver = gameOver;
            _settings = balloons.RewardBalloons;
            _timeScale = timeScale;
        }

        public void Start()
        {
            _hits.Subscribe(OnHit).AddTo(_subscriptions);
            _gameOver.Subscribe(_ => Stop()).AddTo(_subscriptions);
        }

        public void Tick()
        {
            if (_remaining > 0f)
            {
                Advance(UnscaledClock.DeltaTime);
            }
        }

        public void ResetRun(int generation)
        {
            Stop();
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            Stop();
        }

        internal void OnHit(ActorHitMessage hit)
        {
            if (!RewardBalloonPop.TryGet(hit, out var balloon) ||
                balloon.TypeName is not (BalloonType.Disco or BalloonType.Golden or BalloonType.LuckyWrap) ||
                _settings.PopSlowMoSeconds <= 0f || _settings.PopSlowMoTimeScale >= 1f)
            {
                return;
            }

            // Chain reactions refresh a single claim so several gifts never compound the slowdown.
            _remaining = _settings.PopSlowMoSeconds;
            Scale = _settings.PopSlowMoTimeScale;
            _timeScale.Claim(TimeScaleSource.RewardPop, Scale);
        }

        internal void Advance(float seconds)
        {
            if (_remaining <= 0f || seconds <= 0f)
            {
                return;
            }

            if (seconds >= _remaining)
            {
                Stop();
                return;
            }

            _remaining -= seconds;
            Scale = Mathf.SmoothStep(1f, _settings.PopSlowMoTimeScale, _remaining / _settings.PopSlowMoSeconds);
            _timeScale.Claim(TimeScaleSource.RewardPop, Scale);
        }

        private void Stop()
        {
            if (_remaining > 0f)
            {
                _remaining = 0f;
                Scale = 1f;
                _timeScale.Release(TimeScaleSource.RewardPop);
            }
        }
    }
}
