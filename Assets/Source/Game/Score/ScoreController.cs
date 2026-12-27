using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Palette;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.TimeOfDay;
using BalloonParty.Slots.Capabilities;
using MessagePipe;
using UniRx;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Game.Score
{
    /// <summary>Score keeping only — level progression lives in <c>LevelController</c>.</summary>
    internal class ScoreController : IStartable, IDisposable, IRunResettable, IRunScore
    {
        // At night, all pops score double — a flat x2 on the awarded points.
        private const int NightScoreMultiplier = 2;

        // A streak of one is a single pop, not a streak, so the first pop of a colour never announces.
        private const int MinAnnouncedStreak = 2;

        private readonly ILevelProgress _levelProgress;
        private readonly IGamePalette _palette;
        private readonly IRetryState _retryState;
        private readonly Dictionary<string, int> _persistentScore = new();
        private readonly Dictionary<string, int> _lastTrailScore = new();
        private readonly IPublisher<ScorePointsGroupMessage> _scoredPublisher;
        private readonly IPublisher<StreakGrewMessage> _streakGrewPublisher;
        private readonly ColorStreakTracker _streakTracker;
        private readonly ReactiveProperty<int> _totalScore = new(0);
        private readonly ISubscriber<ScoreTrailArrivedMessage> _trailArrivedSubscriber;
        private readonly ISubscriber<ScoreLevelUpMessage> _levelUpSubscriber;
        private readonly ITimeOfDayNight _timeOfDayNight;
        private readonly List<string> _colorKeys = new();

        // The score the run WILL show once every in-flight trail lands — summed at publish time (when points
        // are granted), so it leads _totalScore, which banks per arrival. A level-up freezes the survivors and
        // only banks them at CompleteAll, so the popup would show a low _totalScore; OnLevelUp snaps it to
        // _projectedTotal. _snapCredit records how much that snap pre-counted, so the survivors' later arrivals
        // are absorbed rather than double-added.
        private int _projectedTotal;
        private int _snapCredit;
        private int _levelStartScore;
        private IDisposable _trailSubscription;
        private IDisposable _levelUpSubscription;

        public IReadOnlyReactiveProperty<int> TotalScore => _totalScore;

        public int LevelStartScore => _levelStartScore;

        // Resets after grid/gameplay state — no teardown dependencies.
        public int ResetOrder => RunResetOrder.Score;

        public ScoreController(
            ISubscriber<ScoreTrailArrivedMessage> trailArrivedSubscriber,
            ISubscriber<ScoreLevelUpMessage> levelUpSubscriber,
            IPublisher<ScorePointsGroupMessage> scoredPublisher,
            IPublisher<StreakGrewMessage> streakGrewPublisher,
            ILevelProgress levelProgress,
            IGamePalette palette,
            IRetryState retryState,
            ColorStreakTracker streakTracker,
            ITimeOfDayNight timeOfDayNight)
        {
            _trailArrivedSubscriber = trailArrivedSubscriber;
            _levelUpSubscriber = levelUpSubscriber;
            _scoredPublisher = scoredPublisher;
            _streakGrewPublisher = streakGrewPublisher;
            _levelProgress = levelProgress;
            _palette = palette;
            _retryState = retryState;
            _streakTracker = streakTracker;
            _timeOfDayNight = timeOfDayNight;
        }

        public void Dispose()
        {
            _trailSubscription?.Dispose();
            _levelUpSubscription?.Dispose();
        }

        public void Start()
        {
            _colorKeys.AddRange(_palette.ProgressColorNames);

            ClearRunState();

            _trailSubscription = _trailArrivedSubscriber.Subscribe(OnTrailArrived);
            _levelUpSubscription = _levelUpSubscriber.Subscribe(OnLevelUp);
        }

        public void ResetRun(int generation)
        {
            ClearRunState();
        }

        private void ClearRunState()
        {
            // A resume is a retry of the saved level, starting from the score that level began with.
            var resuming = _retryState.Resuming;
            if (resuming != null)
            {
                _levelStartScore = resuming.LevelStartScore;
            }

            if (_retryState.RetryLevel > 0)
            {
                _totalScore.Value = _levelStartScore;
                _projectedTotal = _levelStartScore;
            }
            else
            {
                _totalScore.Value = 0;
                _projectedTotal = 0;
                _levelStartScore = 0;
            }

            _snapCredit = 0;
            _lastTrailScore.Clear();

            foreach (var key in _colorKeys)
            {
                _persistentScore[key] = 0;
            }
        }

        // Invoked directly by HitPipeline, not bus-subscribed, so the streak tracker stays current.
        internal void OnActorHit(ActorHitMessage msg)
        {
            if (msg.Outcome != HitOutcome.Pop && msg.Outcome != HitOutcome.PassThrough)
            {
                return;
            }

            if (msg.Actor is not IHasScoreColor scoreColor)
            {
                return;
            }

            using var attributionPool = UnityEngine.Pool.ListPool<ScoreAttribution>.Get(out var attributions);
            using var incompletePool = UnityEngine.Pool.ListPool<string>.Get(out var incompleteColors);
            CollectIncompleteColors(incompleteColors);
            scoreColor.ResolveScoreAttribution(in msg.Context, incompleteColors, attributions);
            PublishAttributionGroup(
                attributions, msg.WorldPosition, msg.Context.Flags, msg.ProjectileDirection,
                _streakTracker.For(msg.Context.Projectile));
        }

        // Colours still short of the level's threshold — a scatter pop confines its split to these, so
        // completing a colour never wastes the points that would've landed on it (see ResolveScoreAttribution).
        private void CollectIncompleteColors(List<string> incompleteColors)
        {
            var required = _levelProgress.GetRequiredPoints();
            foreach (var color in _colorKeys)
            {
                if (_levelProgress.GetProgress(color) < required)
                {
                    incompleteColors.Add(color);
                }
            }
        }

        private void PublishAttributionGroup(
            IReadOnlyList<ScoreAttribution> attributions, Vector3 worldPosition, DamageFlags flags,
            Vector3 hitDirection, ColorStreak streak)
        {
            if (attributions.Count == 0)
            {
                return;
            }

            using var resolvedPool =
                UnityEngine.Pool.ListPool<(string Color, int Points, int LastScore)>.Get(out var resolved);

            var streakBefore = streak.CurrentStreak;
            var multiplier = RecordStreakMultiplier(attributions, flags, streak);
            AnnounceStreakGrowth(streak, streakBefore, flags, worldPosition);
            if (_timeOfDayNight.IsNight)
            {
                multiplier *= NightScoreMultiplier;
            }
            ResolveAttributions(attributions, multiplier, resolved);

            if (resolved.Count > 0)
            {
                Log.Info("Score", multiplier > 1
                    ? $"Pop awarded {resolved.Count} color(s), ×{multiplier} streak"
                    : $"Pop awarded {resolved.Count} color(s)");
            }

            PublishPoints(resolved, multiplier, worldPosition, hitDirection);
        }

        // A mixed group breaks the streak — unless exactly one entry is a wildcard's streak anchor
        // (e.g. the rainbow balloon), in which case the streak records against that colour instead.
        private static int RecordStreakMultiplier(
            IReadOnlyList<ScoreAttribution> attributions, DamageFlags flags, ColorStreak streak)
        {
            // WildcardStreak/CarryStreak are only ever meant to ride a direct hit (ProjectileHitResolver
            // is their sole producer today) — but DamageFlags is also plain serialized data on
            // ItemSettings, so nothing stops a future content author from ticking one on a Bomb/Laser/
            // Lightning in the inspector and silently reopening the "item pop grows the streak" exploit
            // this method exists to close. Catch that in dev builds rather than trust the convention.
            Log.Assert(
                flags.HasFlag(DamageFlags.DirectHit)
                || !(flags.HasFlag(DamageFlags.WildcardStreak) || flags.HasFlag(DamageFlags.CarryStreak)),
                "ScoreController",
                "WildcardStreak/CarryStreak without DirectHit — only ProjectileHitResolver may author these flags.");

            // Before the rainbow flags: a balloon the shot painted itself is still rainbow, and must not climb.
            if (flags.HasFlag(DamageFlags.OwnPaint))
            {
                return Math.Max(1, streak.CurrentStreak);
            }

            // A ripe cluster's ripple lands the burst delay after the pop that set it off, while the shot
            // has flown on: a break or a restart here would act on a streak the shot built since, and a cluster's
            // breaksStreak would end it. So a ripple hit scores at the streak as it stands and leaves it alone.
            if (flags.HasFlag(DamageFlags.Ripple))
            {
                return Math.Max(1, streak.CurrentStreak);
            }

            // A colour-agnostic (rainbow-buffed) projectile keeps the streak climbing on any pop.
            // WildcardStreak is only ever set on the shot's own hits, never an item/AOE one, so this
            // branch already excludes bombs/lasers/lightning without needing its own DirectHit check.
            if (flags.HasFlag(DamageFlags.WildcardStreak))
            {
                return streak.RecordWildcard();
            }

            // The shot popping a rainbow, coloured yet or not: increment the streak colour-agnostically
            // (like a wildcard) and arm carry so the multiplier transfers to the next real colour.
            if (flags.HasFlag(DamageFlags.CarryStreak))
            {
                return streak.RecordWildcard();
            }

            // Only the shot itself (contact pop or pierce discharge) grows the streak. An item/AOE pop
            // (Bomb/Laser/Lightning — never DirectHit) still scores at whatever multiplier is already
            // live on a matching colour and still breaks the streak on a mismatch, it just can't climb
            // it further — a bomb can't farm combo the player didn't earn by aim.
            var canIncrement = flags.HasFlag(DamageFlags.DirectHit);

            if (attributions.Count == 1)
            {
                return streak.Record(attributions[0].ColorId, attributions[0].BreaksStreak, canIncrement);
            }

            var primaryIndex = -1;
            for (var i = 0; i < attributions.Count; i++)
            {
                if (!attributions[i].IsPrimary)
                {
                    continue;
                }

                if (primaryIndex >= 0)
                {
                    // More than one primary is ambiguous — fall back to the break path.
                    primaryIndex = -1;
                    break;
                }

                primaryIndex = i;
            }

            if (primaryIndex >= 0)
            {
                var primary = attributions[primaryIndex];
                return streak.Record(primary.ColorId, primary.BreaksStreak, canIncrement);
            }

            // breaksStreak short-circuits Record before canIncrement is ever read — pass false, not
            // canIncrement, so this reads as the unconditional break it actually is.
            streak.Record(null, true, canIncrement: false);
            return 1;
        }

        // Night doubles the multiplier without growing the streak. Only the shot's own pop can grow it.
        private void AnnounceStreakGrowth(ColorStreak streak, int before, DamageFlags flags, Vector3 worldPosition)
        {
            var after = streak.CurrentStreak;
            if (!flags.HasFlag(DamageFlags.DirectHit) || after <= before || after < MinAnnouncedStreak)
            {
                return;
            }

            _streakGrewPublisher.Publish(new StreakGrewMessage(streak.Owner, streak.LastColor, after, worldPosition));
        }

        // The attribution contract is ONE entry per colour (see ScoreAttribution's doc): duplicates fan
        // a single pop into multiple same-colour score groups, which starves the shape decomposition —
        // aggregate at the source (ScoreAttributions.AddRandomPerColor) instead.
        private void ResolveAttributions(
            IReadOnlyList<ScoreAttribution> attributions, int multiplier,
            List<(string Color, int Points, int LastScore)> resolved)
        {
            for (var i = 0; i < attributions.Count; i++)
            {
                for (var j = i + 1; j < attributions.Count; j++)
                {
                    Log.Assert(attributions[i].ColorId != attributions[j].ColorId, "ScoreController",
                        $"Duplicate colour '{attributions[i].ColorId}' in one attribution group — " +
                        "aggregate per colour at the source.");
                }
            }
            foreach (var attribution in attributions)
            {
                var color = attribution.ColorId;
                var points = attribution.Points * multiplier;
                if (points <= 0 || string.IsNullOrEmpty(color) || !_persistentScore.ContainsKey(color))
                {
                    continue;
                }

                // Trail IDs must keep advancing even when the colour bar stops. LevelController
                // clamps the arrival watermark to its own projected progress.
                var (baseProgress, _) = _levelProgress.ClaimProgress(color, points);
                var lastScore = Math.Max(baseProgress, _lastTrailScore.GetValueOrDefault(color)) + points;
                _lastTrailScore[color] = lastScore;
                resolved.Add((color, points, lastScore));
            }
        }

        private void PublishPoints(
            IReadOnlyList<(string Color, int Points, int LastScore)> resolved, int multiplier, Vector3 worldPosition,
            Vector3 hitDirection)
        {
            foreach (var (color, points, lastScore) in resolved)
            {
                _scoredPublisher.Publish(new ScorePointsGroupMessage(
                    color,
                    worldPosition,
                    points,
                    lastScore,
                    multiplier,
                    hitDirection));

#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
                // Level lock: the trail flies for show but never banks (see OnTrailArrived) — keep the
                // projected total in step so a later snap can't reveal the withheld points.
                if (BalloonParty.Cheats.CheatState.BlockLevelUp)
                {
                    continue;
                }
#endif
                _projectedTotal += points;
            }
        }

        private void OnTrailArrived(ScoreTrailArrivedMessage msg)
        {
            if (!_persistentScore.ContainsKey(msg.ColorName))
            {
                return;
            }

#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            // Level lock (BlockLevelUpCheat): the trail still flew to the counter, but the score doesn't tick up.
            if (BalloonParty.Cheats.CheatState.BlockLevelUp)
            {
                return;
            }
#endif

            _persistentScore[msg.ColorName] += msg.Points;

            // Absorb points a level-up snap already counted (the frozen survivors from the previous level,
            // landing now at CompleteAll) so they don't double-add; the rest ticks the total as usual.
            var points = msg.Points;
            if (_snapCredit > 0)
            {
                var absorbed = Mathf.Min(_snapCredit, points);
                _snapCredit -= absorbed;
                points -= absorbed;
            }

            _totalScore.Value += points;
        }

        // The level-up popup appears while the last trails are still frozen in flight, so _totalScore would
        // read low. The level is complete, so its points are all granted (in _projectedTotal) — snap to it, and
        // credit the gap so the survivors' arrivals at CompleteAll are absorbed instead of counted twice.
        private void OnLevelUp(ScoreLevelUpMessage msg)
        {
            _lastTrailScore.Clear();
            _snapCredit += _projectedTotal - _totalScore.Value;
            _totalScore.Value = _projectedTotal;
            _levelStartScore = _projectedTotal;
        }
    }
}
