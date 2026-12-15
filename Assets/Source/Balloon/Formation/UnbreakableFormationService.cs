using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Projectile;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using UniRx;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Random = UnityEngine.Random;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Keeps the board's unbreakables in formations (@ref plan_formation_catalog). On each cycle of the
    ///     unbreakables' clock (<see cref="IUnbreakableFormationSettings.BeatsPerCycle" />) the balancer asks it to
    ///     arrange, and every <see cref="IUnbreakableFormationSettings.ReshapeEveryCycles" /> cycles the board takes a
    ///     template from the catalog (<see cref="TemplateSelector" />): every unbreakable on it goes to a slot of one
    ///     of the template's formations, and the ones it still lacks are called from the spawner
    ///     (<see cref="IUnbreakableCaller" />), rising to their slots. It hands the balancer the moves and
    ///     anchors the members. A formation that loses members keeps the rest standing till the next reshape.
    ///     <para>
    ///         The board's toughs are one snake of their own (<see cref="IUnbreakableFormationSettings.ToughSnakes" />):
    ///         it starts from the deepest with every other tough lined up behind it at once, even while they are still
    ///         gliding in, each tough that arrives later falls in behind its tail as soon as it appears, and it walks
    ///         through the balloons in its way, keeping its order and its shape, until its last member pops.
    ///     </para>
    ///     <para>
    ///         The balloon an item cover stands round is its host (<see cref="ICoveredHosts" />) for as long as the
    ///         cover holds that shape, and the service holds it in its slot meanwhile
    ///         (<see cref="IWriteableCoverHost" />), anchored as the members are, so it stays inside.
    ///     </para>
    ///     <para>
    ///         The work is done by plain collaborators it owns, which share its formations:
    ///         <see cref="FormationRoster" /> (with <see cref="CoverHolds" />), <see cref="TemplateApplier" />,
    ///         <see cref="ToughSnakeKeeper" />, <see cref="SnakeStepper" /> and <see cref="FormationTurner" />. The
    ///         service keeps the clock's entry points and the guard that tells its own moves from a member lost.
    ///     </para>
    /// </summary>
    internal sealed class UnbreakableFormationService : IStartable, IRunResettable, IDisposable,
        IToughSnakeBody, ICoveredHosts
    {
        private readonly SlotGrid _grid;
        private readonly IUnbreakableFormationSettings _settings;
        private readonly CompositeDisposable _subscriptions = new();
        private readonly FormationRoster _roster;
        private readonly CoverHolds _covers;
        private readonly SnakeStepper _stepper;
        private readonly FormationTurner _turner;
        private readonly ToughSnakeKeeper _keeper;
        private readonly TemplateApplier _applier;

        private bool _arranging;
        // Counts the cycles arranged in the run: every ReshapeEveryCycles of them, from the first, the board
        // reshapes, and every TurnReverseEveryCycles of them the turning formations turn the other way, all on the
        // same one.
        private int _cycles;

        public int ResetOrder => RunResetOrder.Quiesce;

        // Exposed for tests.
        internal IReadOnlyList<IWriteableFormationMember> Members => _roster.Members;
        internal IReadOnlyList<StandingFormation> Formations => _roster.Formations;
        internal FormationShape? CurrentShape => Formations.Count > 0 ? Formations[0].Shape : null;
        internal Func<float> Random01 { get; set; } = () => Random.value;
        internal bool HasToughSnake => _roster.ToughSnake() != null;

        // The tough snake's head has landed: a snake formed from toughs still rising takes no step until it has.
        internal bool ToughSnakeLanded =>
            _roster.ToughSnake() is { MemberList: { Count: > 0 } members } && members[0].IsStable.Value;
        internal bool HasUnbreakableSnake => _roster.HasShape(FormationShape.Snake);
        internal bool HasTurningFormation =>
            _roster.HasShape(FormationShape.Ring) || _roster.HasShape(FormationShape.Spinner)
            || _roster.HasShape(FormationShape.Hinge) || _roster.HasShape(FormationShape.SpinningCross);

        public IReadOnlyList<ISlotActor> ToughSnakeMembers =>
            _roster.ToughSnake() is { } snake ? snake.MemberList : Array.Empty<ISlotActor>();

        public IReadOnlyList<CoveredHost> CoveredHosts => _covers.CoveredHosts;

        // The unbreakables' beat and the tough snake's step interval (IUnbreakableFormationSettings); the balancer
        // keeps the clocks.
        internal float ToughSnakeStepSeconds => _settings?.ToughSnakeStepSeconds ?? 0f;
        internal float BeatSeconds => _settings?.BeatSeconds ?? 0f;
        internal int BeatsPerCycle => _settings?.BeatsPerCycle ?? 1;
        internal int SnakeStepsPerBeat => Mathf.Max(1, _settings?.SnakeStepsPerBeat ?? 1);

        [Inject]
        internal UnbreakableFormationService(
            SlotGrid grid, IBalloonsConfiguration balloonsConfig, IProjectileRegistry projectiles = null,
            IActiveLevelParameters level = null, IUnbreakableCaller caller = null, ILevelProgress progress = null)
        {
            _grid = grid;
            _settings = balloonsConfig.UnbreakableFormation;

            // Read through the property at every draw, so a test that sets Random01 after construction reaches
            // every collaborator.
            Func<float> random01 = () => Random01();
            _roster = new FormationRoster(grid);
            _covers = _roster.Covers;
            _stepper = new SnakeStepper(grid, _settings, projectiles);
            _turner = new FormationTurner(grid, _settings, _roster, _stepper);
            _keeper = new ToughSnakeKeeper(grid, _settings, _roster, _stepper, random01);
            _applier = new TemplateApplier(grid, _settings, level, progress, caller, _roster, _stepper, random01);
        }

        public void Start()
        {
            _grid.OnChanged.Subscribe(OnGridChanged).AddTo(_subscriptions);
        }

        public void ResetRun(int generation)
        {
            _roster.ResetRun();
            _keeper.Unblock();
            _cycles = 0;
            _applier.ResetRun();
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        /// <summary>
        ///     Runs once per cycle of the unbreakables' clock, with or without unbreakables on the board. On a reshape
        ///     (the run's first cycle, then every <see cref="IUnbreakableFormationSettings.ReshapeEveryCycles" />) the
        ///     board takes the template picked, in one batch of moves, and then calls the unbreakables it lacks; with
        ///     no template that fits, and on any other cycle, every formation holds. Then the toughs start their snake
        ///     if none walks. <paramref name="relocate" /> carries out a batch of moves at once and owns the grid
        ///     change and the glides.
        /// </summary>
        internal void ArrangeOnCycle(Action<IReadOnlyList<SlotMove>> relocate)
        {
            if (!Enabled())
            {
                _roster.ReleaseAll();
                return;
            }

            _roster.NextPass();

            // The members' own moves remove and place them; that is not a member being lost.
            _arranging = true;
            try
            {
                _cycles++;
                _turner.TurnBackOnTheBeat(_cycles);
                if (_applier.ReshapeDue(_cycles))
                {
                    _applier.Reshape(relocate);
                }

                if (_settings.ToughSnakes)
                {
                    _keeper.GatherToughs(relocate);
                }
            }
            finally
            {
                _arranging = false;
            }

            _roster.RebuildMemberList();
        }

        /// <summary>
        ///     True when the toughs can form up: either <see cref="IUnbreakableFormationSettings.ToughSnakeMinMembers" /> toughs
        ///     are on the board with no snake yet, or a snake walks and a tough is free of it or a popped member left a
        ///     gap in its body. A tough still gliding in
        ///     counts at the slot it is heading for. The balancer asks every frame, so the toughs never wait for a wave
        ///     start, a beat or a landing. Read-only.
        /// </summary>
        internal bool ToughsDueToGather()
        {
            if (!Enabled() || !_settings.ToughSnakes)
            {
                return false;
            }

            return _keeper.DueToGather();
        }

        /// <summary>
        ///     Forms the toughs into one body: with no snake, the deepest tough starts one where it stands; then every
        ///     free tough, landed or still gliding in, falls in behind the tail at once, along a line of slots on from
        ///     it (<see cref="SnakeBody" />). A balloon on that line moves out to a slot a tough left.
        ///     <paramref name="relocate" /> carries out the moves as one batch.
        /// </summary>
        internal void GatherToughSnake(Action<IReadOnlyList<SlotMove>> relocate)
        {
            if (!Enabled() || !_settings.ToughSnakes)
            {
                return;
            }

            _arranging = true;
            try
            {
                _keeper.GatherToughs(relocate);
            }
            finally
            {
                _arranging = false;
            }
        }

        /// <summary>
        ///     Every unbreakable snake steps once: its head into the next open slot (<see cref="SnakeWalk" />), each member after
        ///     it into the slot the one ahead just left. A snake boxed in turns round and its tail leads. Like
        ///     <see cref="ArrangeOnCycle" />, <paramref name="relocate" /> carries out each step's moves at once.
        ///     <paramref name="afterArranging" />: the same balance just arranged on a cycle, and a snake formed or
        ///     re-planned there waits for the next beat rather than stepping off its slots the moment it lands.
        /// </summary>
        internal void StepSnakes(Action<IReadOnlyList<SlotMove>> relocate, bool afterArranging = false)
        {
            var lastRow = _stepper.LastSnakeRow();
            var formations = _roster.Formations;
            _arranging = true;
            try
            {
                for (var i = 0; i < formations.Count; i++)
                {
                    var formation = formations[i];
                    if (formation.Shape == FormationShape.Snake && !formation.Armoured
                        && _roster.MovesNow(formation, afterArranging))
                    {
                        _stepper.Walk(formation, lastRow, relocate);
                    }
                }
            }
            finally
            {
                _arranging = false;
            }
        }

        /// <summary>
        ///     Every ring, spinner and hinge turns once, the way it is turning. A ring's members each go to the next
        ///     of its centre's neighbours; a spinner's go 60° round the member in its middle, a hinge's round its
        ///     pivot, swinging back at the ends of its arc. A balloon in the way
        ///     goes to a slot the formation leaves. One that cannot turn that way turns back at once, and one that
        ///     cannot turn either way misses the beat. Like <see cref="StepSnakes" />,
        ///     <paramref name="relocate" /> carries out each turn's moves at once, and with
        ///     <paramref name="afterArranging" /> a formation formed or re-planned in the same balance waits for
        ///     the next beat.
        /// </summary>
        internal void TurnOnTheBeat(Action<IReadOnlyList<SlotMove>> relocate, bool afterArranging = false)
        {
            var formations = _roster.Formations;
            _arranging = true;
            try
            {
                for (var i = 0; i < formations.Count; i++)
                {
                    var formation = formations[i];
                    if (FormationTurner.TurnsOnBeat(formation.Shape) && _roster.MovesNow(formation, afterArranging))
                    {
                        _turner.Turn(formation, relocate);
                    }
                }
            }
            finally
            {
                _arranging = false;
            }
        }

        /// <summary>
        ///     The tough snake steps once, as <see cref="StepSnakes" /> steps an unbreakable one, and the toughs
        ///     that arrived meanwhile fall in behind its new tail. <paramref name="afterArranging" />: as for
        ///     <see cref="StepSnakes" />.
        /// </summary>
        internal void StepToughSnake(Action<IReadOnlyList<SlotMove>> relocate, bool afterArranging = false)
        {
            _arranging = true;
            try
            {
                _keeper.Step(relocate, afterArranging);
            }
            finally
            {
                _arranging = false;
            }
        }

        private void OnGridChanged(SlotGridChangedEvent change)
        {
            // Before the arranging guard, so a covered balloon that goes while the service is moving its own members
            // is let go all the same.
            _covers.DropHostsThatLeft();
            if (_arranging)
            {
                return;
            }

            // Something moved, so a tough that had nowhere to fall in may have somewhere now.
            _keeper.Unblock();
            if (change.ChangeType == SlotGridChangeType.Removed)
            {
                _roster.DropLostMembers();
            }
        }

        // The settings turn formations on; in a build with cheats, the PlayMode tests can hold the board still.
        private bool Enabled()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            if (BalloonParty.Cheats.CheatState.NoFormations)
            {
                return false;
            }
#endif
            return _settings != null && _settings.Enabled;
        }
    }
}
