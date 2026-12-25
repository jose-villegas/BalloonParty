using System;
using BalloonParty.Balloon.Spawner;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Assist;
using BalloonParty.Game.Health;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Game.Upgrades;
using BalloonParty.Shared;
using UniRx;
using VContainer.Unity;
using Random = UnityEngine.Random;

namespace BalloonParty.Balloon.Reward
{
    /// <summary>
    ///     Decides when the reward balloons come (PLAN-RewardBalloons, PLAN-DiscoBalloon). At most one of each on the
    ///     board, and only a type the catalogue has an entry for.
    ///     <para>
    ///         The golden balloon, disco ball and Lucky Wrap share their rules (<see cref="PlatedRewardSchedule" />)
    ///         and differ only in their numbers: on a purple level, rolled every
    ///         <see cref="IRewardBalloonSettings.PurpleRollEveryLines" /> lines from a share of the level done, each
    ///         further one rarer; elsewhere, now and then a single one, likelier early in the run and the longer
    ///         since the last, and always one on its sure level. The disco ball's first on a purple level is sure.
    ///     </para>
    ///     <para>
    ///         The heart, on a purple level, is rolled every few lines from the level's start (at full hearts too),
    ///         each further one rarer (<see cref="IRewardBalloonSettings.PurpleHeartChances" />). Elsewhere it comes from
    ///         a chance per second of play while a heart is missing, likelier the more are, after a cooldown since the
    ///         last: each line rolls for the seconds since the one before, so a faster spawn clock brings it no sooner.
    ///     </para>
    ///     <para>
    ///         The nuke (PLAN-NukeBalloon) rolls on every line from its first level, its chance raised by the trouble
    ///         the player is in (<see cref="NukeSchedule" />, <see cref="INukeOdds" />).
    ///     </para>
    ///     A line brings one at most: the nuke first, then the golden balloon, Disco, Lucky Wrap and the heart. One that
    ///     loses the line stays due for the next. The Party Favors card (<see cref="IWeaponStats.RewardBalloonOdds" />)
    ///     raises every roll's chance, the nuke's too: that one still only rises with trouble.
    /// </summary>
    internal sealed class RewardBalloonService : IRewardBalloonRequests, IPlatedRewardsOnBoard, IStartable,
        IRunResettable, IDisposable
    {
        private readonly IRewardBalloonSettings _settings;
        private readonly ILevelProgress _levelProgress;
        private readonly IActiveLevelParameters _levelParams;
        private readonly IPlayerHealth _health;
        private readonly IPlayerNeed _need;
        private readonly IWeaponStats _weapon;
        private readonly ISpawnClock _spawnClock;
        private readonly PityRoll _heartPity;
        private readonly PlatedRewardSchedule _golden;
        private readonly PlatedRewardSchedule _disco;
        private readonly PlatedRewardSchedule _wrap;
        private readonly ILuckyWrapSettings _wrapSettings;
        private readonly NukeSchedule _nuke;
        private readonly bool _goldenPlaceable;
        private readonly bool _discoPlaceable;
        private readonly bool _heartPlaceable;
        private readonly bool _nukePlaceable;

        private IDisposable _levelSubscription;
        private int _heartsThisLevel;
        // A purple level's lines counted towards the heart's next roll.
        private int _heartRollLines;
        private bool _purpleHeartOwed;
        private bool _heartAlive;
        // A heart rolled for a line that had no room for it, still owed to the next.
        private bool _heartPending;
        private float _secondsSinceHeart;
        // The spawn clock's seconds on the level at the last line, and the seconds since the one before it.
        private float _lastLineAt;
        private float _lineSeconds;
        // Which placement a leave callback belongs to; a stale one (an earlier balloon, or one from before a run
        // reset) must not clear the flag of the balloon on the board now.
        private int _heartPlacement;

        public int ResetOrder => RunResetOrder.Counters;
        public bool AnyOnBoard => _golden.OnBoard || _disco.OnBoard || _wrap.OnBoard;

        // Party Favors' multiplier on every reward roll, read live so a card picked mid-run applies at once.
        private float Odds => 1f + Math.Max(0f, _weapon.RewardBalloonOdds);

        private int LevelNumber => _levelProgress.Level.Value;

        // A seam for tests, as UnbreakableFormationService's.
        internal Func<float> Random01 { get; set; } = () => Random.value;

        public RewardBalloonService(
            IBalloonsConfiguration balloons,
            ILevelProgress levelProgress,
            IActiveLevelParameters levelParams,
            IPlayerHealth health,
            IPlayerNeed need,
            IAssistSettings assist,
            IWeaponStats weapon,
            INukeOdds nukeOdds,
            ISpawnClock spawnClock)
        {
            _settings = balloons.RewardBalloons;
            _levelProgress = levelProgress;
            _levelParams = levelParams;
            _health = health;
            _need = need;
            _weapon = weapon;
            _spawnClock = spawnClock;
            _heartPity = new PityRoll(assist.HeartPity);
            // Through the property each draw, so a test's seam set after construction still reaches the schedules.
            _golden = new PlatedRewardSchedule(() => Random01());
            _disco = new PlatedRewardSchedule(() => Random01());
            _wrap = new PlatedRewardSchedule(() => Random01());
            _wrapSettings = HasEntry(balloons, BalloonType.LuckyWrap) ? balloons.LuckyWrap : null;
            _nuke = new NukeSchedule(balloons.NukeOdds, nukeOdds, () => Random01());
            _goldenPlaceable = HasEntry(balloons, BalloonType.Golden);
            _discoPlaceable = HasEntry(balloons, BalloonType.Disco);
            _heartPlaceable = HasEntry(balloons, BalloonType.Heart);
            _nukePlaceable = HasEntry(balloons, BalloonType.Nuke);
            _secondsSinceHeart = _settings.HeartCooldownSeconds;
        }

        public void Start()
        {
            // Every new level gets its own reward balloons; a retry's restart is a run reset.
            _levelSubscription = _levelProgress.Level.Subscribe(_ => ForgetLevelsRewards());
        }

        public bool TryTakeDue(out BalloonType type)
        {
            type = default;
            if (_levelProgress.Phase.Value != LevelUpPhase.Playing)
            {
                return false;
            }

            var now = _spawnClock.SecondsOnLevel;
            _lineSeconds = Math.Max(0f, now - _lastLineAt);
            _lastLineAt = now;
            _secondsSinceHeart += _lineSeconds;
            if (_nukePlaceable && _nuke.Due(_levelProgress.Level.Value, Odds))
            {
                type = BalloonType.Nuke;
                return true;
            }

            if (_goldenPlaceable && PlatedDue(_golden, PlatedRewardTuning.Golden(_settings)))
            {
                type = BalloonType.Golden;
                return true;
            }

            if (_discoPlaceable && PlatedDue(_disco, PlatedRewardTuning.Disco(_settings)))
            {
                type = BalloonType.Disco;
                return true;
            }

            if (_wrapSettings != null && PlatedDue(_wrap, PlatedRewardTuning.LuckyWrap(_settings, _wrapSettings)))
            {
                type = BalloonType.LuckyWrap;
                return true;
            }

            if (HeartDue())
            {
                type = BalloonType.Heart;
                return true;
            }

            return false;
        }

        public Action Placed(BalloonType type)
        {
            switch (type)
            {
                case BalloonType.Golden:
                    return _golden.Placed(_levelProgress.Level.Value);
                case BalloonType.Disco:
                    return _disco.Placed(_levelProgress.Level.Value);
                case BalloonType.LuckyWrap:
                    return _wrap.Placed(_levelProgress.Level.Value);
                case BalloonType.Nuke:
                    return _nuke.Placed();
                case BalloonType.Heart:
                {
                    _heartsThisLevel++;
                    _heartAlive = true;
                    _heartPending = false;
                    _purpleHeartOwed = false;
                    _secondsSinceHeart = 0f;
                    var placement = ++_heartPlacement;
                    return () => HeartLeft(placement);
                }
                default:
                    return null;
            }
        }

        public void ResetRun(int generation)
        {
            _golden.ResetRun(_settings.PurpleRollEveryLines);
            _disco.ResetRun(_settings.PurpleRollEveryLines);
            _wrap.ResetRun(_settings.PurpleRollEveryLines);
            _nuke.ResetRun();
            _heartPlacement++;
            ForgetHeartsLevel();
            _heartAlive = false;
            _heartPending = false;
            _secondsSinceHeart = _settings.HeartCooldownSeconds;
            _lastLineAt = 0f;
            _heartPity.Clear();
        }

        public void Dispose()
        {
            _levelSubscription?.Dispose();
        }

        /// <summary>
        ///     The heart balloon's chance per second of play off a purple level: none at full hearts (or past them),
        ///     more the more are missing.
        /// </summary>
        internal static float HeartChance(IRewardBalloonSettings settings, int missingHearts)
        {
            if (missingHearts <= 0)
            {
                return 0f;
            }

            return missingHearts == 1 ? settings.HeartChanceMissingOne : settings.HeartChanceMissingTwo;
        }

        /// <summary>
        ///     What every heart balloon roll is multiplied by on <paramref name="level" />: 1 on the first, half
        ///     <see cref="IRewardBalloonSettings.HeartChanceHalvedAfterLevels" /> in, a third at twice that.
        /// </summary>
        internal static float HeartRunEase(IRewardBalloonSettings settings, int level)
        {
            var halvedAfter = settings.HeartChanceHalvedAfterLevels;
            return halvedAfter > 0 ? 1f / (1f + Math.Max(0, level - 1) / (float)halvedAfter) : 1f;
        }

        private static bool HasEntry(IBalloonsConfiguration balloons, BalloonType type)
        {
            foreach (var entry in balloons.Entries)
            {
                if (entry.BalloonType == type)
                {
                    return true;
                }
            }

            return false;
        }

        private bool PlatedDue(PlatedRewardSchedule schedule, in PlatedRewardTuning tuning)
        {
            return schedule.Due(
                in tuning, _levelParams.Current, _levelProgress.Level.Value, _levelProgress,
                _settings.PurpleRollEveryLines, Odds);
        }

        private void ForgetLevelsRewards()
        {
            _golden.ForgetLevel(_settings.PurpleRollEveryLines);
            _disco.ForgetLevel(_settings.PurpleRollEveryLines);
            _wrap.ForgetLevel(_settings.PurpleRollEveryLines);
            _nuke.ForgetLevel();
            ForgetHeartsLevel();
        }

        private void ForgetHeartsLevel()
        {
            // The spawn clock counts each level from 0.
            _lastLineAt = 0f;
            _heartsThisLevel = 0;
            _purpleHeartOwed = false;
            // Primed so the heart's first line on a purple level rolls.
            _heartRollLines = _settings.PurpleRollEveryLines - 1;
        }

        private bool HeartDue()
        {
            if (!_heartPlaceable || _heartAlive)
            {
                return false;
            }

            var level = _levelParams.Current;
            if (level is { IsExtraColorLevel: true })
            {
                if (!_purpleHeartOwed)
                {
                    _purpleHeartOwed = PlatedRewardSchedule.RollPurple(
                        _settings.PurpleHeartChances, _heartsThisLevel, ref _heartRollLines,
                        _settings.PurpleRollEveryLines, Random01, Odds * HeartRunEase(_settings, LevelNumber));
                }

                return _purpleHeartOwed;
            }

            var missing = _health.Max - _health.Current.Value;
            if (_heartPending)
            {
                // Healed in the meantime (a level-up refill): the help is no longer needed.
                _heartPending = missing > 0;
                return _heartPending;
            }

            if (_secondsSinceHeart < _settings.HeartCooldownSeconds)
            {
                return false;
            }

            var perSecond = Math.Min(1f, HeartChance(_settings, missing) * Odds * HeartRunEase(_settings, LevelNumber));
            _heartPending = RollHeart(perSecond);
            return _heartPending;
        }

        // The line rolls for the seconds since the one before, and a miss builds that many seconds of pity
        // (IAssistSettings.HeartPity): a faster spawn clock rolls more often, each roll for less.
        private bool RollHeart(float perSecond)
        {
            var need = _need.Need;
            var chance = Math.Min(1f, _heartPity.ChanceFor(perSecond, need) * _lineSeconds);
            if (chance <= 0f)
            {
                return false;
            }

            var hit = chance >= 1f || Random01() < chance;
            _heartPity.Record(hit, need, _lineSeconds);
            return hit;
        }

        private void HeartLeft(int placement)
        {
            if (placement == _heartPlacement)
            {
                _heartAlive = false;
            }
        }
    }
}
