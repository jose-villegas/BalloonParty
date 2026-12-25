using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.View;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using MessagePipe;
using UniRx;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Balloon.Reward
{
    internal sealed class LuckyWrapWave : IStartable, ITickable, IRunResettable, IDisposable
    {
        private readonly ISubscriber<ActorHitMessage> _hits;
        private readonly ISubscriber<GameOverMessage> _gameOver;
        private readonly ILevelProgress _level;
        private readonly SlotGrid _grid;
        private readonly ILuckyWrapSettings _settings;
        private readonly ILuckyWrapView _view;
        private readonly ISoundPlayer _sounds;
        private readonly CompositeDisposable _subscriptions = new();
        private readonly List<BalloonModelBase> _waiting = new();

        private Vector3 _center;
        private float _reach;
        private float _time;
        private int _multiplier;
        private WrapTier _tier;

        public int ResetOrder => RunResetOrder.Quiesce;
        internal Func<float> Random01 { get; set; } = () => UnityEngine.Random.value;

        public LuckyWrapWave(ISubscriber<ActorHitMessage> hits, ISubscriber<GameOverMessage> gameOver,
            ILevelProgress level, SlotGrid grid, IBalloonsConfiguration balloons, ILuckyWrapView view,
            ISoundPlayer sounds)
        {
            _hits = hits;
            _gameOver = gameOver;
            _level = level;
            _grid = grid;
            _settings = balloons.LuckyWrap;
            _view = view;
            _sounds = sounds;
        }

        public void Start()
        {
            _hits.Subscribe(OnHit).AddTo(_subscriptions);
            _gameOver.Subscribe(_ => Stop()).AddTo(_subscriptions);
            _level.Level.Skip(1).Subscribe(_ => Stop()).AddTo(_subscriptions);
        }

        public void Tick()
        {
            Advance(Time.deltaTime);
        }

        public void ResetRun(int generation)
        {
            Stop();
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        internal void OnHit(ActorHitMessage message)
        {
            if (!RewardBalloonPop.TryGet(message, out var source) || source is not LuckyWrapModel gift
                || !gift.TryOpen())
            {
                return;
            }

            Stop();
            var gold = Random01() < _settings.GoldChance || _settings.GoldChance >= 1f;
            _tier = gold ? WrapTier.Gold : WrapTier.Silver;
            _center = message.WorldPosition;
            _reach = BoardDisc.FarthestReach(_grid, _center);
            _time = 0f;
            _multiplier = gold ? _settings.GoldMultiplier : _settings.SilverMultiplier;
            // Remember identities only. A replacement in the same slot must not inherit the wave.
            foreach (var slot in _grid.AllOccupiedSlots())
            {
                if (_grid.At(slot) is BalloonModelBase model && model is IHasScore && model.Wrap < _tier)
                {
                    _waiting.Add(model);
                }
            }

            _view.Show(_center, gold);
        }

        internal void Advance(float seconds)
        {
            if (_tier == WrapTier.None || seconds <= 0f)
            {
                return;
            }

            var gold = _tier == WrapTier.Gold;
            var release = _settings.ReleaseSeconds + (gold ? _settings.CatchSeconds : 0f);
            var previous = _time;
            _time += seconds;
            if (previous < release && _time >= release)
            {
                _sounds.Play(gold ? GameSoundId.BalloonPopGold : GameSoundId.BalloonPopSilver, _center);
            }

            var since = _time - release;
            var progress = Mathf.Clamp01(since / _settings.SweepSeconds);
            var echo = gold ? Mathf.Clamp01((since - _settings.ReturnSeconds) / _settings.SweepSeconds) : 0f;
            var radius = BoardDisc.RadiusAt(_reach, progress);
            _view.Draw(_time, radius, BoardDisc.RadiusAt(_reach, echo), _reach);
            if (since >= 0f)
            {
                Sweep(progress >= 1f ? float.PositiveInfinity : radius * radius);
            }

            if ((gold ? echo : progress) >= 1f)
            {
                Stop();
            }
        }

        private void Sweep(float radiusSquared)
        {
            for (var i = _waiting.Count - 1; i >= 0; i--)
            {
                var model = _waiting[i];
                var slot = model.SlotIndex.Value;
                if (_grid.InBounds(slot) && ReferenceEquals(_grid.At(slot), model))
                {
                    var view = _grid.ActorViewAt<BalloonView>(slot);
                    var position = view != null ? view.ContactCenter : _grid.IndexToWorldPosition(slot);
                    if (((Vector2)(position - _center)).sqrMagnitude > radiusSquared)
                    {
                        continue;
                    }

                    if (model.TryWrap(_tier, _multiplier))
                    {
                        view?.ShowWrap(model, (Vector2)(position - _center));
                    }
                }

                _waiting.RemoveAt(i);
            }
        }

        private void Stop()
        {
            if (_tier == WrapTier.None)
            {
                return;
            }

            _waiting.Clear();
            _tier = WrapTier.None;
            _view.Hide();
        }
    }
}
