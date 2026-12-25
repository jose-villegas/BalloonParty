using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Balloon.View;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Palette;
using BalloonParty.Game.Level;
using BalloonParty.Item;
using BalloonParty.Item.Effects;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared;
using BalloonParty.Shared.Extensions;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Actor.Archetype;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using BalloonParty.Thrower;
using UnityEngine;

namespace BalloonParty.Solver
{
    /// <summary>Everything one <see cref="ShotSimulator.Simulate" /> sweep needs, gathered from the
    /// live game — shared by the editor Shot Solver window and the Fire Best Shot cheat so the two
    /// can never gather differently.</summary>
    internal readonly struct ShotSolveContext
    {
        public readonly IReadOnlyList<ShotBalloonSnapshot> Board;
        public readonly Vector4 WallLimitsClockwise;
        public readonly Vector2 ThrowerPivot;
        public readonly Vector3 SpawnLocalOffset;
        public readonly int StartingShields;

        /// <summary>Mirrors <c>IRunConfig.StreakGrantsShields</c> — see ShotScoreRules.</summary>
        public readonly bool StreakGrantsShields;
        public readonly float ProjectileContactRadius;
        public readonly float ProjectileSpeed;
        public readonly ShotCruiseConfig CruiseConfig;
        public readonly ShotBoardDynamics Dynamics;
        public readonly float NudgeAmplitude;

        /// <summary>The board-global colours a rainbow pays/counts under (Phase D-core) — the live
        /// active level's <see cref="ILevelParameters.AllowedColors" />. Was per-balloon on
        /// <c>ColorProfile</c>; hoisted here since it's board-global, not per-target.</summary>
        public readonly IReadOnlyList<string> AllowedColors;

        /// <summary>The reserved rainbow/wildcard colour marker (<c>GamePalette.RainbowColorId</c>) —
        /// threaded through so <c>ShotSimulator</c>'s pop-neighbour conversion can write it without
        /// depending on <see cref="IGamePalette" /> itself (a plain string is all the sim needs).</summary>
        public readonly string RainbowColorId;

        /// <summary>Item-carrier selection + params (Phase C) — a peer of <see cref="Dynamics" />: both
        /// are opt-in board-scoped services <c>ShotSimulator.Simulate</c> accepts nullable.</summary>
        public readonly ShotItemLayer Items;

        /// <summary>What the loaded ball already carries before it fires (<see cref="ShotBoardGather.SeedFor" />):
        /// a ball armed in the thrower plans as the lance it is. <c>default</c> for a plain ball.</summary>
        public readonly ShotFlightSeed LoadedSeed;

        /// <summary>The hit a ripe cluster's ripple deals each balloon it reaches (<c>IRipeBubbleSettings.RippleDamage</c>).</summary>
        public readonly int RippleDamage;

        /// <summary>How far that ripple reaches between slot centres, in world units (<c>IRipeBubbleSettings.RippleRadius</c>).</summary>
        public readonly float RippleRadius;

        /// <summary>The meadow's mushrooms (<see cref="ShotBumperLayer.Gather" />), a peer of
        /// <see cref="Dynamics" /> and <see cref="Items" />; null on a board without them.</summary>
        public readonly ShotBumperLayer Bumpers;

        public ShotSolveContext(
            IReadOnlyList<ShotBalloonSnapshot> board, Vector4 wallLimitsClockwise, Vector2 throwerPivot,
            Vector3 spawnLocalOffset, int startingShields, bool streakGrantsShields,
            float projectileContactRadius,
            float projectileSpeed, ShotCruiseConfig cruiseConfig, ShotBoardDynamics dynamics,
            float nudgeAmplitude, IReadOnlyList<string> allowedColors, string rainbowColorId, ShotItemLayer items,
            int rippleDamage, float rippleRadius, in ShotFlightSeed loadedSeed = default,
            ShotBumperLayer bumpers = null)
        {
            Board = board;
            WallLimitsClockwise = wallLimitsClockwise;
            ThrowerPivot = throwerPivot;
            SpawnLocalOffset = spawnLocalOffset;
            StartingShields = startingShields;
            StreakGrantsShields = streakGrantsShields;
            ProjectileContactRadius = projectileContactRadius;
            ProjectileSpeed = projectileSpeed;
            CruiseConfig = cruiseConfig;
            Dynamics = dynamics;
            NudgeAmplitude = nudgeAmplitude;
            AllowedColors = allowedColors;
            RainbowColorId = rainbowColorId;
            Items = items;
            LoadedSeed = loadedSeed;
            RippleDamage = rippleDamage;
            RippleRadius = rippleRadius;
            Bumpers = bumpers;
        }
    }

    /// <summary>Gathers the live board/thrower/config into a <see cref="ShotSolveContext" /> and hosts
    /// the shared per-angle plumbing (rotated launch origin, one-call simulate).</summary>
    internal static class ShotBoardGather
    {
        /// <summary>Snapshots the live game. <paramref name="pulseExecutionDelay" /> models the
        /// balancer's render-frame lag (callers estimate ~1.5 × frame time); <paramref name="firstPulseIn" />
        /// is the live balancer's <c>SecondsUntilNextPulse</c>. <paramref name="loaded" /> is the ball in the
        /// thrower (<c>IProjectileRegistry.Loaded</c>): one already armed there plans as a lance.
        /// <paramref name="bumpers" /> is the board's mushrooms (<see cref="ShotBumperLayer.Gather" />), null on
        /// a board without them. It has no default: a caller that left it out would aim through the mushrooms
        /// and never see a chain.</summary>
        internal static ShotSolveContext Gather(
            SlotGrid grid, IProjectileFlightConfig config, int startingShields, ISlotGridConfig gridConfig,
            IBalloonsConfiguration balloonsConfig, IItemConfiguration itemConfig, ThrowerView thrower,
            ThrowerSettings throwerSettings, IGamePalette palette, IActiveLevelParameters levelParams,
            IRunConfig runConfig, float pulseExecutionDelay, float firstPulseIn,
            IProjectileModel loaded, ShotBumperLayer bumpers)
        {
            var targets = new List<ShotBalloonSnapshot>();
            var otherDynamicActors = new List<ShotDynamicActorSnapshot>();
            var staticActors = new List<ShotStaticActorSnapshot>();
            CollectBoard(grid, balloonsConfig, palette, targets, otherDynamicActors, staticActors);

            var dynamics = new ShotBoardDynamics(
                gridConfig, balloonsConfig, targets, otherDynamicActors, staticActors, pulseExecutionDelay,
                firstPulseIn);
            var cruiseConfig = new ShotCruiseConfig(config);
            var lattice = ShotSlotLattice.From(gridConfig);
            var items = new ShotItemLayer(
                ItemEffectParams.FromConfiguration(itemConfig), in lattice, GamePalette.RainbowColorId);

            // Un-rotate the spawn point back into the thrower's aim-neutral frame so per-angle
            // simulation can re-rotate it — the launch origin orbits the pivot with the aim.
            //
            // The collider offset rides along in that same frame: the simulator models the shot as a
            // circle, and that circle sits at the collider, not at the transform the spawn point
            // describes. Both rotate with the aim, so folding them here leaves OriginForAngle
            // untouched — and skipping it launches every simulated path with a fixed forward bias of
            // the offset, which on the current prefab is larger than the projectile's own radius.
            var spawnLocalOffset =
                (Quaternion.Inverse(thrower.Rotation) * (thrower.SpawnPointPosition - thrower.Position))
                + ResolveProjectileColliderOffset(throwerSettings);

            return new ShotSolveContext(
                targets,
                config.LimitsClockwise,
                thrower.Position,
                spawnLocalOffset,
                startingShields,
                runConfig?.StreakGrantsShields ?? true,
                ResolveProjectileContactRadius(throwerSettings),
                config.ProjectileSpeed,
                cruiseConfig,
                dynamics,
                balloonsConfig.NudgeDistance,
                levelParams.Current.AllowedColors,
                GamePalette.RainbowColorId,
                items,
                RippleDamageOf(balloonsConfig),
                RippleRadiusOf(balloonsConfig),
                SeedFor(loaded),
                bumpers);
        }

        /// <summary>The hit a ripe cluster's ripple deals each balloon it reaches, as the game's <c>RipeBubbleBurst</c>
        /// reads it. No fallback: a configuration without the ripe bubble block is a broken one, not a ripple of 1.</summary>
        internal static int RippleDamageOf(IBalloonsConfiguration balloonsConfig)
        {
            return balloonsConfig.RipeBubble.RippleDamage;
        }

        /// <summary>How far a ripe cluster's ripple reaches, as the game's <c>RipeBubbleBurst</c> reads it, with no
        /// fallback either.</summary>
        internal static float RippleRadiusOf(IBalloonsConfiguration balloonsConfig)
        {
            return balloonsConfig.RipeBubble.RippleRadius;
        }

        internal static ShotSimulationResult SimulateAt(
            float angleDegrees, in ShotSolveContext context, ShotBalloonState[] workingSet,
            List<Vector2> pathOut = null, List<float> timesOut = null, float radiusBias = 0f,
            string targetColorId = null)
        {
            return ShotSimulator.Simulate(
                context.Board, context.WallLimitsClockwise, OriginForAngle(angleDegrees, context),
                DirectionFromDegrees(angleDegrees), context.StartingShields, context.ProjectileContactRadius,
                workingSet, pathOut: pathOut, projectileSpeed: context.ProjectileSpeed,
                cruiseConfig: context.CruiseConfig, dynamics: context.Dynamics, timestampsOut: timesOut,
                targetColorId: targetColorId, radiusBias: radiusBias, allowedColors: context.AllowedColors,
                rainbowColorId: context.RainbowColorId, seed: context.LoadedSeed, items: context.Items,
                streakGrantsShields: context.StreakGrantsShields, rippleDamage: context.RippleDamage,
                rippleRadius: context.RippleRadius, bumpers: context.Bumpers);
        }

        /// <summary>
        ///     What <paramref name="loaded" />, the ball in the thrower, already carries: a lance armed there (a Snipe
        ///     pickup, or the Sharpshooter card as it loaded) with its speed and rainbow grants, or a rainbow Shield
        ///     grant that ends at the next wall. <c>default</c> for a plain ball or none.
        /// </summary>
        internal static ShotFlightSeed SeedFor(IProjectileModel loaded)
        {
            if (loaded == null)
            {
                return default;
            }

            var rainbow = loaded.HasBuff(ProjectileBuffId.RainbowShield);
            if (loaded.IsPiercing.Value)
            {
                var speed = loaded.HasBuff(ProjectileBuffId.Speed)
                    ? loaded.ComputeBuffedValue(ProjectileBuffId.Speed, 1f)
                    : 0f;
                return ShotFlightSeed.Armed(speed, rainbow);
            }

            return rainbow ? ShotFlightSeed.WithRainbowBuff(untilWall: true) : default;
        }

        // The thrower rotates around its pivot to aim (ThrowerView.RotateTo: fire-direction angle − 90°),
        // carrying the child spawn point with it — so the true launch origin orbits the pivot per angle.
        internal static Vector2 OriginForAngle(float angleDegrees, in ShotSolveContext context)
        {
            var rotation = Quaternion.AngleAxis(angleDegrees - 90f, Vector3.forward);
            return context.ThrowerPivot + (Vector2)(rotation * context.SpawnLocalOffset);
        }

        internal static Vector2 DirectionFromDegrees(float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        // Every occupied slot feeds the dynamic-board sim's SlotGrid: poppable/deflectable shot
        // targets — including never-popping Unbreakables — carry geometry + balance/nudge properties;
        // any other Dynamic occupant carries balance properties only; Static occupants their slot only.
        private static void CollectBoard(
            SlotGrid grid, IBalloonsConfiguration balloonsConfig, IGamePalette palette,
            List<ShotBalloonSnapshot> targets, List<ShotDynamicActorSnapshot> otherDynamicActors,
            List<ShotStaticActorSnapshot> staticActors)
        {
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    if (grid.IsEmpty(col, row))
                    {
                        continue;
                    }

                    var index = new Vector2Int(col, row);
                    var actor = grid.At(index);

                    if (actor.Kind == SlotActorKind.Static)
                    {
                        // A static always occupies its slot for the balance planner; an interactive
                        // archetype (Deflector/Gatekeeper/Absorber — IHitable) ADDITIONALLY becomes a
                        // collision target, still at that same slot (Phase A).
                        staticActors.Add(new ShotStaticActorSnapshot(index));
                        if (actor is IHitable hitable
                            && TryBuildStaticContactSnapshot(grid, index, hitable, out var staticTarget))
                        {
                            targets.Add(staticTarget);
                        }

                        continue;
                    }

                    if (TryBuildTargetSnapshot(grid, balloonsConfig, palette, index, actor, out var target))
                    {
                        targets.Add(target);
                        continue;
                    }

                    var influence = actor as IBalanceInfluence;
                    var biasSource = actor as IBalanceBiasSource;
                    otherDynamicActors.Add(new ShotDynamicActorSnapshot(
                        index, influence?.BalancePriority ?? 0, influence?.MaxBalanceSteps ?? 0,
                        balloonsConfig.ResolveMoveSpeed(influence?.MoveSpeed ?? 0f),
                        influence?.DirectBalanceMotion ?? false, influence?.OmnidirectionalBalance ?? false,
                        biasSource?.ColorId ?? "", biasSource?.BiasKind ?? BalanceBiasKind.None,
                        biasSource?.BiasValue ?? 0f, biasSource?.BiasTypeId ?? 0));
                }
            }
        }

        /// <summary>The shot target the actor in <paramref name="index" /> is, if it is one: where its view is, and
        /// the centre of its slot beside it, which a ripe cluster's ripple is measured between as the game measures
        /// it.</summary>
        internal static bool TryBuildTargetSnapshot(
            SlotGrid grid, IBalloonsConfiguration balloonsConfig, IGamePalette palette, Vector2Int index,
            IWriteableSlotActor actor, out ShotBalloonSnapshot snapshot)
        {
            if (!TryBuildTargetAtView(grid, balloonsConfig, palette, index, actor, out snapshot))
            {
                return false;
            }

            snapshot = snapshot.AtSlotCenter(grid.IndexToWorldPosition(index));
            return true;
        }

        // Durable + scorable actors are poppable/deflectable targets. Unbreakables have no
        // IHasDurability (EvaluateHit never mutates HitsRemaining) yet still DEFLECT the live shot,
        // so they enter as never-popping deflect geometry — int.MaxValue durability keeps the sim's
        // HitsRemaining > 1 branch permanently deflecting (deflects score nothing, matching the game).
        private static bool TryBuildTargetAtView(
            SlotGrid grid, IBalloonsConfiguration balloonsConfig, IGamePalette palette, Vector2Int index,
            IWriteableSlotActor actor, out ShotBalloonSnapshot snapshot)
        {
            snapshot = default;

            // The reward balloons score nothing and have no durability, so they take their own branch before the
            // scored balloons' guards below.
            if (actor is IBalloonModel { TypeName: var type } && type.IsReward())
            {
                LocateTarget(grid, index, out var rewardPosition, out var rewardRadius);
                var rewardBalance = BuildTargetBalance(balloonsConfig, index, actor);
                var rewardHits = actor is IHasDurability rewardDurable ? rewardDurable.HitsRemaining.Value : 1;
                return TryBuildRewardSnapshot(
                    type, rewardPosition, rewardRadius, rewardHits, rewardBalance, out snapshot);
            }

            int hitsRemaining;
            if (actor is IHasDurability durable)
            {
                hitsRemaining = durable.HitsRemaining.Value;
            }
            else if (actor is UnbreakableBalloonModel)
            {
                hitsRemaining = int.MaxValue;
            }
            else
            {
                return false;
            }

            var scored = actor as IHasScore;
            if (scored == null)
            {
                return false;
            }

            var colorId = actor is IHasColor colorable ? colorable.Color.Value : null;

            // The marker, not WashesProjectileColor(): a coat washes too, but it comes off with the first hit, so the
            // simulation decides the wash at each contact from the marker and Coat: soap washes, and so does a coat
            // under a hit that is not piercing. The marker alone also tells the effect board a cluster from a
            // paint-resisting tough.
            var washesProjectileColor = actor is IWashesProjectileColor;
            var coat = actor is ICoatable coatable ? coatable.Coat.Value : 0;

            // Unbreakable scatters its score across palette colors and breaks the streak (same as
            // ToughBalloonModel). The solver approximates this via ResolveToughPop (flat score, streak
            // reset) — no PaysSourceColor override needed.
            var paysSourceColor = false;
            var view = LocateTarget(grid, index, out var position, out var radius);
            var balance = BuildTargetBalance(balloonsConfig, index, actor);
            var item = BuildItemProfile(actor, view);

            if (actor is BubbleClusterModel cluster)
            {
                snapshot = ShotBalloonSnapshot.ForBubbleClusterTarget(
                    position, radius, hitsRemaining, balance, cluster.Ripe.Value, cluster.WrapMultiplier);
                return true;
            }

            // A rainbow balloon's colour IS a real (non-empty) IHasColor value — the reserved
            // GamePalette.RainbowColorId marker — so it must be classified BEFORE the colored/tough
            // branch below, or it silently mis-scores as an ordinary green target (the latent bug
            // this factory closes).
            if (!string.IsNullOrEmpty(colorId) && palette.IsRainbow(colorId))
            {
                snapshot = ShotBalloonSnapshot.ForRainbowTarget(
                    position, radius, colorId, scored.ScoreValue, hitsRemaining, balance, item, coat);
            }
            else if (string.IsNullOrEmpty(colorId))
            {
                snapshot = ShotBalloonSnapshot.ForToughTarget(
                    position, radius, scored.ScoreValue, hitsRemaining, balance, washesProjectileColor,
                    paysSourceColor, coat);
            }
            else
            {
                snapshot = ShotBalloonSnapshot.ForColorTarget(
                    position, radius, colorId, scored.ScoreValue, hitsRemaining, balance, item, coat);
            }

            return true;
        }

        // Only BalloonModel implements IHasItemSlot — a hosted item's spin is data-only until Phase C
        // reads it; only the Laser's held icon spins (ISpinningItemVisual), so every other item type
        // (or no item at all) gathers 0 for both spin fields. LaserItemRotation.CaptureSnapshot is
        // destructive (stops the spin) — this reads the same component through TransformCapture instead.
        // One snapshot per reward type, as BalloonModelFactory builds one model per type. An unmapped reward
        // is no target: the solver aims as if it were not there rather than failing the shot.
        private static bool TryBuildRewardSnapshot(
            BalloonType type, Vector2 position, float radius, int hitsRemaining, BalanceProfile balance,
            out ShotBalloonSnapshot snapshot)
        {
            switch (type)
            {
                case BalloonType.Golden:
                    snapshot = ShotBalloonSnapshot.ForGoldenTarget(position, radius, balance);
                    return true;
                case BalloonType.Heart:
                    snapshot = ShotBalloonSnapshot.ForHeartTarget(position, radius, balance);
                    return true;
                case BalloonType.Disco:
                    snapshot = ShotBalloonSnapshot.ForDiscoTarget(position, radius, balance);
                    return true;
                case BalloonType.LuckyWrap:
                    snapshot = ShotBalloonSnapshot.ForPlatedTarget(position, radius, balance, ShotRewardKind.LuckyWrap);
                    return true;
                case BalloonType.Nuke:
                    snapshot = ShotBalloonSnapshot.ForNukeTarget(position, radius, hitsRemaining, balance);
                    return true;
                default:
                    snapshot = default;
                    return false;
            }
        }

        // The view's live position, not the slot's lattice home: balance tweens and nudge wobble
        // displace views, and the shot collides with the view's collider — the slot is where the
        // balloon belongs, the view is where it IS right now.
        private static BalloonView LocateTarget(SlotGrid grid, Vector2Int index, out Vector2 position, out float radius)
        {
            var view = grid.ActorViewAt<BalloonView>(index);
            radius = view != null ? view.ContactRadius : 0f;
            position = view != null
                ? (Vector2)view.transform.position
                : (Vector2)grid.IndexToWorldPosition(index);
            return view;
        }

        private static BalanceProfile BuildTargetBalance(
            IBalloonsConfiguration balloonsConfig, Vector2Int index, IWriteableSlotActor actor)
        {
            var influence = actor as IBalanceInfluence;
            var biasSource = actor as IBalanceBiasSource;
            var nudgeOverrides = actor is IHasNudge nudgeable ? nudgeable.NudgeOverrides : null;
            return new BalanceProfile(
                index, influence?.BalancePriority ?? 0, influence?.MaxBalanceSteps ?? 0,
                balloonsConfig.ResolveMoveSpeed(influence?.MoveSpeed ?? 0f),
                influence?.DirectBalanceMotion ?? false, nudgeOverrides,
                omnidirectional: influence?.OmnidirectionalBalance ?? false,
                biasKind: biasSource?.BiasKind ?? BalanceBiasKind.None,
                biasValue: biasSource?.BiasValue ?? 0f,
                biasTypeId: biasSource?.BiasTypeId ?? 0,
                anchored: actor is IBalanceAnchor { IsAnchored: true });
        }

        private static ItemProfile? BuildItemProfile(IWriteableSlotActor actor, BalloonView view)
        {
            if (actor is not IHasItemSlot itemSlot || itemSlot.Item.Value == ItemType.None)
            {
                return null;
            }

            var spinning = view?.TransformCapture as ISpinningItemVisual;
            return new ItemProfile(itemSlot.Item.Value, spinning?.AngleDegrees ?? 0f, spinning?.SpinDegreesPerSecond ?? 0f);
        }

        // Interactive static archetypes (Deflector/Gatekeeper/Absorber) collide with the shot while
        // still occupying their slot for the planner (staticActors, in CollectBoard) — durability comes
        // from IHasDurability when present (Gatekeeper), else the deflect-forever convention
        // (int.MaxValue, mirroring TryBuildTargetSnapshot's Unbreakable case) for a static with no
        // durability capability at all (Deflector, Absorber).
        private static bool TryBuildStaticContactSnapshot(
            SlotGrid grid, Vector2Int index, IHitable hitable, out ShotBalloonSnapshot snapshot)
        {
            var hitsRemaining = hitable is IHasDurability durable ? durable.HitsRemaining.Value : int.MaxValue;

            // Mirrors TryBuildTargetSnapshot's view-position preference — a static's own view has no
            // balance tween to displace it, but this keeps both paths identical in shape.
            var view = grid.ActorViewAt<GridActorView>(index);
            var radius = view != null ? view.ContactRadius : 0f;
            var position = view != null
                ? (Vector2)view.transform.position
                : (Vector2)grid.IndexToWorldPosition(index);

            snapshot = ShotBalloonSnapshot.ForStaticContact(index, position, radius, ClassifyContactKind(hitable), hitsRemaining);
            return true;
        }

        // A damage-0 probe is non-mutating for all three archetypes: AbsorberActorModel/
        // DeflectorActorModel ignore damage entirely, and GatekeeperActorModel's
        // Math.Max(0, HitsRemaining - 0) writes back the same value — safe to call at gather time.
        // DeflectForever isn't a separate case: durability (HitsRemaining) alone decides whether a
        // Poppable-kind contact deflects forever (int.MaxValue) or eventually pops.
        internal static ShotContactKind ClassifyContactKind(IHitable actor)
        {
            return actor.EvaluateHit(new DamageContext(0)) == HitOutcome.Absorb
                ? ShotContactKind.Absorb
                : ShotContactKind.Poppable;
        }

        // Local-space collider offset, in the same aim-neutral frame as the spawn offset it is added
        // to. Read from the prefab rather than assumed, so retuning the collider retunes the solver.
        private static Vector3 ResolveProjectileColliderOffset(ThrowerSettings settings)
        {
            var prefabView = settings?.ProjectilePrefab;
            var collider = prefabView != null ? prefabView.GetComponent<Collider2D>() : null;
            return collider != null ? (Vector3)collider.offset : Vector3.zero;
        }

        // Mirrors ProjectileView.Awake's own (private) contact-radius derivation — a capsule's
        // cross-section half-extent, or a circle's radius, scaled by the prefab's world scale.
        private static float ResolveProjectileContactRadius(ThrowerSettings settings)
        {
            var prefabView = settings?.ProjectilePrefab;
            if (prefabView == null)
            {
                return 0f;
            }

            var collider = prefabView.GetComponent<Collider2D>();
            return ContactRadius.FromCollider(collider, prefabView.transform.lossyScale.x);
        }
    }
}
