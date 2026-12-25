using System;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using MessagePipe;
using VContainer.Unity;

namespace BalloonParty.Item.Snipe
{
    /// <summary>
    ///     A hard pity on the run's first bonus (purple) level: when the level is about to end
    ///     (<see cref="IAssistSettings.FirstBonusSnipeAtCompletion" /> of it done) and the player hasn't popped a
    ///     golden balloon or disco ball on it, which only piercing pops, while one still stands, the next ball loaded
    ///     is a Snipe lance whatever the Sharpshooter card's chance (<see cref="ISnipeGuarantee" />). Once a level; a
    ///     retry plays the level again, so it can give it again.
    /// </summary>
    internal sealed class BonusSnipeGift : IStartable, ITickable, IRunResettable, IDisposable
    {
        // How far the run's first bonus level is looked for; the shipped one is pinned to level 7.
        private const int FirstBonusSearchLevels = 100;

        private readonly ISubscriber<ActorHitMessage> _hits;
        private readonly ISnipeGuarantee _guarantee;
        private readonly IAssistSettings _settings;
        private readonly ILevelProgress _progress;
        private readonly IActiveLevelParameters _level;
        private readonly IPlatedRewardsOnBoard _plated;
        private readonly ILevelPacingConfiguration _pacing;
        private readonly IRunSeed _runSeed;

        // The run's first bonus level, 0 when it has none; -1 until looked up for this run's seed.
        private int _firstBonus = -1;
        // The level a golden balloon or disco ball was last popped on this attempt; 0 for none.
        private int _poppedOnLevel;
        private bool _given;
        private IDisposable _subscription;

        public int ResetOrder => RunResetOrder.Counters;

        internal BonusSnipeGift(
            ISubscriber<ActorHitMessage> hits, ISnipeGuarantee guarantee, IAssistSettings settings,
            ILevelProgress progress, IActiveLevelParameters level, IPlatedRewardsOnBoard plated, ILevelPacingConfiguration pacing, IRunSeed runSeed)
        {
            _hits = hits;
            _guarantee = guarantee;
            _settings = settings;
            _progress = progress;
            _level = level;
            _plated = plated;
            _pacing = pacing;
            _runSeed = runSeed;
        }

        public void Start()
        {
            _subscription = _hits.Subscribe(OnHit);
        }

        public void Tick()
        {
            var at = _settings.FirstBonusSnipeAtCompletion;
            if (_given || at <= 0f || _progress.Phase.Value != LevelUpPhase.Playing || !_plated.AnyOnBoard)
            {
                return;
            }

            var current = _level.Current;
            var level = _level.Level;
            if (current is not { IsExtraColorLevel: true } || level != FirstBonusLevel() || _poppedOnLevel == level
                || LevelCompletion.Of(_progress, current.AllowedColors) < at)
            {
                return;
            }

            _given = true;
            _guarantee.GuaranteeNext();
        }

        // A fresh run rolls a new seed, which may lay its bonus levels out elsewhere.
        public void ResetRun(int generation)
        {
            _given = false;
            _firstBonus = -1;
            _poppedOnLevel = 0;
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }

        private void OnHit(ActorHitMessage message)
        {
            if (RewardBalloonPop.TryGet(message, out var balloon)
                && balloon.TypeName is BalloonType.Golden or BalloonType.Disco or BalloonType.LuckyWrap)
            {
                _poppedOnLevel = _level.Level;
            }
        }

        private int FirstBonusLevel()
        {
            if (_firstBonus >= 0)
            {
                return _firstBonus;
            }

            _firstBonus = 0;
            for (var level = 1; level <= FirstBonusSearchLevels; level++)
            {
                if (_pacing.IsExtraColorLevel(level, _runSeed.Value))
                {
                    _firstBonus = level;
                    break;
                }
            }

            return _firstBonus;
        }
    }
}
