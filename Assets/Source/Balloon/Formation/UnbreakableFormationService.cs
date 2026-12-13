using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Projectile;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Diagnostics;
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
    /// </summary>
    internal sealed class UnbreakableFormationService : IStartable, IRunResettable, IDisposable,
        IToughSnakeBody, ICoveredHosts
    {
        // West to east, so a snake heading east reverses to lead with its eastmost member.
        private static readonly Comparison<IWriteableFormationMember> ByColumn = (a, b) =>
            a.SlotIndex.Value.x - b.SlotIndex.Value.x;

        private static readonly Predicate<StandingFormation> OfUnbreakables = formation => !formation.Armoured;
        private static readonly Predicate<IWriteableFormationMember> Landed = member => member.IsStable.Value;

        private readonly SlotGrid _grid;
        private readonly IUnbreakableFormationSettings _settings;
        private readonly IProjectileRegistry _projectiles;
        private readonly IActiveLevelParameters _level;
        private readonly IUnbreakableCaller _caller;
        private readonly ShotWall _wall = new();
        private readonly List<IWriteableFormationMember> _candidates = new();
        private readonly List<IWriteableFormationMember> _members = new();
        private readonly List<StandingFormation> _formations = new();
        private readonly List<StandingFormation> _spareFormations = new();
        private readonly Dictionary<IWriteableFormationMember, StandingFormation> _formationOf = new();
        private readonly List<SlotMove> _moves = new();
        private readonly List<Vector2Int> _trail = new();
        private readonly List<Vector2Int> _line = new();
        private readonly List<Vector2Int> _headLine = new();
        private readonly List<Vector2Int> _groupFill = new();
        private readonly List<Vector2Int> _leftSlots = new();
        private readonly List<Vector2Int> _vacated = new();
        private readonly List<IWriteableFormationMember> _freeToughs = new();
        private readonly List<IWriteableFormationMember> _gathered = new();
        private readonly List<CoveredHost> _coveredHosts = new();
        private readonly CompositeDisposable _subscriptions = new();
        private readonly TemplateSelector _selector = new();
        private readonly TemplatePlan _plan = new();
        private readonly List<StandingFormation> _retiring = new();
        private readonly List<StandingFormation> _partFormations = new();
        private readonly List<StandingFormation> _heldBefore = new();
        private readonly List<FormationTemplate> _cheatCatalog = new();
        // Members called from the spawner that may still be rising to their slots.
        private readonly HashSet<IWriteableFormationMember> _rising = new();
        private readonly Func<int, int> _pickIndex;

        private bool _arranging;
        // The template the formations stand in now; null before the run's first.
        private FormationTemplate _standing;
        // Set when a reshape applied _plan, until its called unbreakables are on the board.

        // Set when free toughs had nowhere to fall in; cleared by the next change on the board.
        private bool _gatherBlocked;
        // Per slot (row * Columns + col), the size of the group of touching toughs it belongs to; 0 for none.
        private int[] _toughGroups;

        // Counts the cycles' arrangements, so a step in the same balance can skip the formations arranged in it.
        private int _arrangePass;
        // The last formation id handed out; each formation taken up gets the next.
        private int _lastFormationId;
        // Counts the cycles arranged in the run: every ReshapeEveryCycles of them, from the first, the board
        // reshapes, and every TurnReverseEveryCycles of them the turning formations turn the other way, all on the
        // same one.
        private int _cycles;

        public int ResetOrder => RunResetOrder.Quiesce;

        // Exposed for tests.
        internal IReadOnlyList<IWriteableFormationMember> Members => _members;
        internal IReadOnlyList<StandingFormation> Formations => _formations;
        internal FormationShape? CurrentShape => _formations.Count > 0 ? _formations[0].Shape : null;
        internal Func<float> Random01 { get; set; } = () => Random.value;
        internal bool HasToughSnake => ToughSnake() != null;

        // The tough snake's head has landed: a snake formed from toughs still rising takes no step until it has.
        internal bool ToughSnakeLanded => ToughSnake() is { MemberList: { Count: > 0 } members } && members[0].IsStable.Value;
        internal bool HasUnbreakableSnake => HasShape(FormationShape.Snake);
        internal bool HasTurningFormation => HasShape(FormationShape.Ring) || HasShape(FormationShape.Spinner);

        public IReadOnlyList<ISlotActor> ToughSnakeMembers =>
            ToughSnake() is { } snake ? snake.MemberList : Array.Empty<ISlotActor>();

        public IReadOnlyList<CoveredHost> CoveredHosts => _coveredHosts;

        // The unbreakables' beat and the tough snake's step interval (IUnbreakableFormationSettings); the balancer
        // keeps the clocks.
        internal float ToughSnakeStepSeconds => _settings?.ToughSnakeStepSeconds ?? 0f;
        internal float BeatSeconds => _settings?.BeatSeconds ?? 0f;
        internal int BeatsPerCycle => _settings?.BeatsPerCycle ?? 1;
        internal int SnakeStepsPerBeat => Mathf.Max(1, _settings?.SnakeStepsPerBeat ?? 1);

        [Inject]
        internal UnbreakableFormationService(
            SlotGrid grid, IBalloonsConfiguration balloonsConfig, IProjectileRegistry projectiles = null,
            IActiveLevelParameters level = null, IUnbreakableCaller caller = null)
        {
            _grid = grid;
            _settings = balloonsConfig.UnbreakableFormation;
            _projectiles = projectiles;
            _level = level;
            _caller = caller;
            _pickIndex = PickIndex;
        }

        public void Start()
        {
            _grid.OnChanged.Subscribe(OnGridChanged).AddTo(_subscriptions);
        }

        public void ResetRun(int generation)
        {
            ReleaseAll();
            _gatherBlocked = false;
            _cycles = 0;
            _standing = null;
            _rising.Clear();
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
            if (_settings == null || !_settings.Enabled)
            {
                ReleaseAll();
                return;
            }

            _arrangePass++;

            // The members' own moves remove and place them; that is not a member being lost.
            _arranging = true;
            try
            {
                _cycles++;
                TurnBackOnTheBeat();

                // With the cheat, the unbreakables put down form on the next cycle, and stand while none is free.
                var reshape = KeepFormations()
                    ? HasFreeUnbreakable()
                    : (_cycles - 1) % Mathf.Max(1, _settings.ReshapeEveryCycles) == 0;
                if (reshape)
                {
                    Reshape(relocate);
                }

                if (_settings.ToughSnakes)
                {
                    GatherToughs(relocate);
                }
            }
            finally
            {
                _arranging = false;
            }

            RebuildMemberList();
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
            if (_settings == null || !_settings.Enabled || !_settings.ToughSnakes)
            {
                return false;
            }

            var snake = ToughSnake();
            return snake == null ? FindToughHead() != null : !_gatherBlocked && (HasFreeTough() || GapAt(snake) > 0);
        }

        /// <summary>
        ///     Forms the toughs into one body: with no snake, the deepest tough starts one where it stands; then every
        ///     free tough, landed or still gliding in, falls in behind the tail at once, along a line of slots on from
        ///     it (<see cref="SnakeBody" />). A balloon on that line moves out to a slot a tough left.
        ///     <paramref name="relocate" /> carries out the moves as one batch.
        /// </summary>
        internal void GatherToughSnake(Action<IReadOnlyList<SlotMove>> relocate)
        {
            if (_settings == null || !_settings.Enabled || !_settings.ToughSnakes)
            {
                return;
            }

            _arranging = true;
            try
            {
                GatherToughs(relocate);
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
            var lastRow = LastSnakeRow();
            _arranging = true;
            try
            {
                for (var i = 0; i < _formations.Count; i++)
                {
                    var formation = _formations[i];
                    if (formation.Shape == FormationShape.Snake && !formation.Armoured
                        && formation.MemberList.Count > 0
                        && !(afterArranging && formation.ArrangedOnPass == _arrangePass)
                        && !AwaitsACalledMember(formation))
                    {
                        Walk(formation, lastRow, relocate);
                    }
                }
            }
            finally
            {
                _arranging = false;
            }
        }

        /// <summary>
        ///     Every ring and every spinner turns once, the way it is turning. A ring's members each go to the next
        ///     of its centre's neighbours; a spinner's go 60° round the member in its middle. A balloon in the way
        ///     goes to a slot the formation leaves. One that cannot turn that way turns back at once, and one that
        ///     cannot turn either way misses the beat. Like <see cref="StepSnakes" />,
        ///     <paramref name="relocate" /> carries out each turn's moves at once, and with
        ///     <paramref name="afterArranging" /> a formation formed or re-planned in the same balance waits for
        ///     the next beat.
        /// </summary>
        internal void TurnOnTheBeat(Action<IReadOnlyList<SlotMove>> relocate, bool afterArranging = false)
        {
            _arranging = true;
            try
            {
                for (var i = 0; i < _formations.Count; i++)
                {
                    var formation = _formations[i];
                    if (TurnsOnBeat(formation.Shape) && formation.MemberList.Count > 0
                        && !(afterArranging && formation.ArrangedOnPass == _arrangePass)
                        && !AwaitsACalledMember(formation))
                    {
                        Turn(formation, relocate);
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
            var snake = ToughSnake();
            if (snake == null)
            {
                return;
            }

            _arranging = true;
            try
            {
                if (snake.MemberList.Count > 0 && !(afterArranging && snake.ArrangedOnPass == _arrangePass))
                {
                    Walk(snake, LastSnakeRow(), relocate);
                }

                GatherToughs(relocate);
            }
            finally
            {
                _arranging = false;
            }
        }

        // Where the head of snake, walking its first walking members, steps next. The toughs' snake keeps to its
        // row (ToughSnakeRow, no deeper than the last row a snake walks): it climbs to it and slides along it, and
        // boxedIn (both ends tried) lets it dip below the row to get round what blocks it. An unbreakable snake
        // roams the rows it walks.
        private bool TryStep(
            StandingFormation snake, int walking, int lastRow, ShotWall wall, out int direction, bool boxedIn = false)
        {
            var members = snake.MemberList;
            var head = members[0].SlotIndex.Value;
            if (snake.Armoured)
            {
                var row = Mathf.Clamp(_settings.ToughSnakeRow, 0, lastRow);
                return SnakeWalk.TryStepTowardRow(_grid, head, snake.Heading, lastRow, row, boxedIn, out direction);
            }

            return SnakeWalk.TryStep(_grid, head, members[walking - 1].SlotIndex.Value, snake.Heading, lastRow, wall,
                out direction);
        }

        // A snake keeps a horizontal line's rows: never in the bottom HorizontalBottomClearance rows.
        private int LastSnakeRow()
        {
            return SnakeWalk.LastRow(_grid.Rows, _settings);
        }

        private bool HasShape(FormationShape shape)
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                if (_formations[i].Shape == shape && !_formations[i].Armoured)
                {
                    return true;
                }
            }

            return false;
        }

        // The shapes that turn about a centre on the beat.
        private static bool TurnsOnBeat(FormationShape shape)
        {
            return shape is FormationShape.Ring or FormationShape.Spinner;
        }

        private void Turn(StandingFormation formation, Action<IReadOnlyList<SlotMove>> relocate)
        {
            // A member a lance plowed holds its slot until the discharge shatters it, and the formation turns as one.
            if (AwaitsDischarge(formation))
            {
                return;
            }

            if (!TryTurn(formation, formation.Clockwise))
            {
                // Something it can't pass stands in its way: it turns back, as a snake boxed in does.
                if (!TryTurn(formation, !formation.Clockwise))
                {
                    return;
                }

                formation.Clockwise = !formation.Clockwise;
            }

            // Each member heads along its own arc round the centre. The one a spinner turns about goes nowhere: it
            // is not walking, and keeps the heading it has.
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (FormationSpinner.TryLocate(
                        formation.TurnCentre, members[i].SlotIndex.Value, FormationSpinner.Reach, out var around, out _))
                {
                    members[i].SetWalking(true);
                    members[i].SetFormationHeading(DirectionHeading(FormationRing.Tangent(around, formation.Clockwise)));
                }
            }

            relocate(_moves);
        }

        // The wall is loaded for each try: a ring's try does not leave it exactly as it found it (a free
        // unbreakable in the slot the arc would turn into is cleared off it), and the second try must not read that.
        private bool TryTurn(StandingFormation formation, bool clockwise)
        {
            return formation.Shape == FormationShape.Ring
                ? FormationRing.TryTurn(_grid, formation.TurnCentre, formation.MemberList, clockwise, LoadWall(), _moves)
                : FormationSpinner.TryTurn(_grid, formation.TurnCentre, formation.MemberList, clockwise, LoadWall(), _moves);
        }

        private void Walk(StandingFormation snake, int lastRow, Action<IReadOnlyList<SlotMove>> relocate)
        {
            var members = snake.MemberList;

            // A member a lance plowed stays where it was struck until the discharge shatters it, and the snake
            // splits there: the members ahead of it walk on, on the tick; it and those behind it wait, and close up
            // once it's gone. With the head plowed, the tail end leads.
            var walking = FreeFromHead(members);
            if (walking == 0)
            {
                walking = FreeFromTail(members);
                if (walking == 0)
                {
                    return;
                }

                TurnRound(snake);
            }

            // A tough never walls, so moving one can't close a wall. Every snake walks through the board's balloons
            // rather than wait for an empty slot, which a full board seldom has: it steps on every tick.
            var wall = snake.Armoured ? null : LoadWall();
            if (!TryStep(snake, walking, lastRow, wall, out var direction))
            {
                // A part split off a plowed member can't turn round through it.
                if (walking < members.Count)
                {
                    return;
                }

                TurnRound(snake);
                if (!TryStep(snake, members.Count, lastRow, wall, out direction)
                    && !(snake.Armoured && TryStep(snake, members.Count, lastRow, wall, out direction, boxedIn: true)))
                {
                    // Boxed in at both ends: it stays turned round, and next beat tries the other end again.
                    return;
                }
            }

            snake.Heading = direction;
            var heading = DirectionHeading(direction);

            // The trail: the slot ahead, then each member's slot head to tail. Even across a gap a popped member
            // left, the member behind it takes the slot the one ahead of it just left.
            _trail.Clear();
            _trail.Add(HexCoordinates.Step(members[0].SlotIndex.Value, direction));
            for (var i = 0; i < walking - 1; i++)
            {
                _trail.Add(members[i].SlotIndex.Value);
            }

            var tailSlot = members[walking - 1].SlotIndex.Value;
            _moves.Clear();
            for (var i = 0; i < walking; i++)
            {
                if (members[i].SlotIndex.Value != _trail[i])
                {
                    _moves.Add(new SlotMove(members[i], _trail[i]));
                }
            }

            // The balloon the head walks into goes round the snake to the slot its tail leaves.
            if (!_grid.IsEmpty(_trail[0].x, _trail[0].y))
            {
                _moves.Add(new SlotMove((IWriteableDynamicSlotActor)_grid.At(_trail[0]), tailSlot));
            }

            for (var i = 0; i < walking; i++)
            {
                members[i].SetWalking(true);
                members[i].SetFormationHeading(heading);
            }

            relocate(_moves);
        }

        private static void TurnRound(StandingFormation snake)
        {
            var members = snake.MemberList;
            members.Reverse();
            var back = members.Count > 1
                ? HexCoordinates.DirectionBetween(members[1].SlotIndex.Value, members[0].SlotIndex.Value)
                : -1;
            snake.Heading = back >= 0 ? back : HexCoordinates.Turn(snake.Heading, 3);
        }

        // How many members from the head on walk: those ahead of the first one a lance plowed.
        private int FreeFromHead(IReadOnlyList<IWriteableFormationMember> members)
        {
            for (var i = 0; i < members.Count; i++)
            {
                if (AwaitsDischarge(members[i]))
                {
                    return i;
                }
            }

            return members.Count;
        }

        private int FreeFromTail(IReadOnlyList<IWriteableFormationMember> members)
        {
            for (var i = members.Count - 1; i >= 0; i--)
            {
                if (AwaitsDischarge(members[i]))
                {
                    return members.Count - 1 - i;
                }
            }

            return members.Count;
        }

        // A balloon a piercing shot plowed through, held for the discharge that shatters it where it was struck:
        // nothing moves it till then.
        private bool AwaitsDischarge(IWriteableFormationMember member)
        {
            return _projectiles != null && member is IBalloonModel balloon && _projectiles.AwaitsDischarge(balloon);
        }

        private bool AwaitsDischarge(StandingFormation formation)
        {
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (AwaitsDischarge(members[i]))
                {
                    return true;
                }
            }

            return false;
        }

        // The board's wall, loaded; null when it is walled already, by a path nothing here controls, so a move
        // that keeps it is no worse than standing still.
        private ShotWall LoadWall()
        {
            _wall.Load(_grid);
            return _wall.Spans() ? null : _wall;
        }

        // Turning back has a beat of its own, one for the whole board: every TurnReverseEveryCycles cycles, every
        // ring and every spinner standing turns the other way, together.
        private void TurnBackOnTheBeat()
        {
            var every = _settings.TurnReverseEveryCycles;
            if (every <= 0 || _cycles % every != 0)
            {
                return;
            }

            for (var i = 0; i < _formations.Count; i++)
            {
                if (TurnsOnBeat(_formations[i].Shape))
                {
                    _formations[i].Clockwise = !_formations[i].Clockwise;
                }
            }
        }

        // The board's toughs are one body. They form up the moment they are on the board, still gliding in, so the
        // initial fill's run is the snake as it rises and the balancer, which leaves a formation's members be, never
        // pulls it apart: with no snake and ToughSnakeMinMembers toughs on the board, the deepest within the rows a snake
        // walks starts it where it stands, and every free tough falls in behind the tail at once.
        // reformed: the snake was just started over from the bigger group, so it isn't started over again.
        private void GatherToughs(Action<IReadOnlyList<SlotMove>> relocate, bool reformed = false)
        {
            var snake = ToughSnake() ?? StartToughSnake();
            if (snake == null)
            {
                return;
            }

            _gatherBlocked = false;
            CloseGaps(snake, relocate);
            _freeToughs.Clear();
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (!_grid.IsEmpty(col, row) && SnakeBody.IsFreeTough(_grid.At(new Vector2Int(col, row)))
                        && !AwaitsDischarge((IWriteableFormationMember)_grid.At(new Vector2Int(col, row))))
                    {
                        _freeToughs.Add((IWriteableFormationMember)_grid.At(new Vector2Int(col, row)));
                    }
                }
            }

            if (_freeToughs.Count == 0)
            {
                return;
            }

            var members = snake.MemberList;
            ExtendLine(snake);

            // Boxed in at both ends with more toughs free than it holds (a snake started in a pocket among bushes),
            // it starts over from a bigger group of free toughs, which the rest can reach. Only when one leads now,
            // so a snake no better start would help isn't broken up again at every change on the board.
            if (_line.Count < _freeToughs.Count && _freeToughs.Count > members.Count && !reformed
                && FindToughHead() is { } better && !_formationOf.ContainsKey(better))
            {
                Release(snake);
                _formations.Remove(snake);
                RebuildMemberList();
                GatherToughs(relocate, reformed: true);
                return;
            }

            var tail = members[^1].SlotIndex.Value;
            _gatherBlocked |= _line.Count < _freeToughs.Count;
            if (_line.Count == 0)
            {
                return;
            }

            PickGathered(tail);
            _moves.Clear();
            _leftSlots.Clear();
            for (var i = 0; i < _gathered.Count; i++)
            {
                var from = _gathered[i].SlotIndex.Value;
                if (!_line.Contains(from))
                {
                    _leftSlots.Add(from);
                }

                if (from != _line[i])
                {
                    _moves.Add(new SlotMove(_gathered[i], _line[i]));
                }
            }

            // The balloons on the line move out to the slots the toughs left; there are at least as many of those.
            var left = 0;
            for (var i = 0; i < _line.Count; i++)
            {
                var slot = _line[i];
                if (!_grid.IsEmpty(slot.x, slot.y) && !SnakeBody.IsFreeTough(_grid.At(slot)))
                {
                    _moves.Add(new SlotMove((IWriteableDynamicSlotActor)_grid.At(slot), _leftSlots[left++]));
                }
            }

            var walking = members[0].Walking;
            var heading = DirectionHeading(snake.Heading);
            for (var i = 0; i < _gathered.Count; i++)
            {
                var tough = _gathered[i];
                tough.SetInFormation(true);
                tough.SetWalking(walking);
                tough.SetFormationHeading(heading);
                members.Add(tough);
                _formationOf[tough] = snake;
                tough.SetFormationId(snake.Id);
            }

            RebuildMemberList();
            relocate(_moves);
        }

        // The line on from the tail, or, where the tail is boxed in and the head has more room, on from the head: the
        // snake turns round, as it does walking into a dead end, so the toughs fall in at whichever end takes more.
        private void ExtendLine(StandingFormation snake)
        {
            var members = snake.MemberList;
            var lastRow = LastSnakeRow();
            var tail = members[^1].SlotIndex.Value;
            var away = members.Count > 1 ? HexCoordinates.DirectionBetween(members[^2].SlotIndex.Value, tail) : -1;
            if (away < 0)
            {
                away = HexCoordinates.Turn(snake.Heading, 3);
            }

            SnakeBody.Extend(_grid, tail, away, lastRow, _freeToughs.Count, _line);
            if (_line.Count >= _freeToughs.Count)
            {
                return;
            }

            var head = members[0].SlotIndex.Value;
            var ahead = members.Count > 1 ? HexCoordinates.DirectionBetween(members[1].SlotIndex.Value, head) : -1;
            if (ahead < 0)
            {
                ahead = snake.Heading;
            }

            SnakeBody.Extend(_grid, head, ahead, lastRow, _freeToughs.Count, _headLine);
            if (_headLine.Count <= _line.Count)
            {
                return;
            }

            members.Reverse();
            snake.Heading = HexCoordinates.Turn(ahead, 3);
            _line.Clear();
            _line.AddRange(_headLine);
        }

        // Where a member popped, the members behind it close up at once, each into the slot of the one ahead, so the
        // body stays one line between steps. The first behind the gap takes the open slot beside the member ahead
        // nearest to it; a balloon there goes round to the slot the tail leaves. One with nowhere to go waits for
        // the next step, whose trail closes any gap.
        private void CloseGaps(StandingFormation snake, Action<IReadOnlyList<SlotMove>> relocate)
        {
            var members = snake.MemberList;
            var lastRow = LastSnakeRow();
            // Each pass closes the first gap, so there are never more passes than members.
            for (var pass = 0; pass < members.Count; pass++)
            {
                var gap = GapAt(snake);
                if (gap == 0)
                {
                    return;
                }

                // The members behind a plowed one wait for its discharge; its pop closes the gap's other end.
                if (FreeFromTail(members) < members.Count - gap)
                {
                    _gatherBlocked = true;
                    return;
                }

                var ahead = members[gap - 1].SlotIndex.Value;
                var behind = members[gap].SlotIndex.Value;
                var target = ahead;
                var best = int.MaxValue;
                for (var direction = 0; direction < HexCoordinates.Directions; direction++)
                {
                    var slot = HexCoordinates.Step(ahead, direction);
                    var distance = HexCoordinates.Distance(slot, behind);
                    if (distance < best && _grid.InBounds(slot) && slot.y <= lastRow && OpensForTheBody(slot))
                    {
                        best = distance;
                        target = slot;
                    }
                }

                if (target == ahead)
                {
                    _gatherBlocked = true;
                    return;
                }

                _moves.Clear();
                var tailSlot = members[^1].SlotIndex.Value;
                var previous = target;
                for (var i = gap; i < members.Count; i++)
                {
                    var from = members[i].SlotIndex.Value;
                    _moves.Add(new SlotMove(members[i], previous));
                    previous = from;
                }

                if (!_grid.IsEmpty(target.x, target.y))
                {
                    _moves.Add(new SlotMove((IWriteableDynamicSlotActor)_grid.At(target), tailSlot));
                }

                relocate(_moves);
            }
        }

        // A slot a member closing a gap may step into: empty, or a balloon it can walk through.
        private bool OpensForTheBody(Vector2Int slot)
        {
            return _grid.IsEmpty(slot.x, slot.y) || SnakeWalk.CanPassThrough(_grid.At(slot));
        }

        // The index of the first member not beside the one ahead of it, or 0 when the body is one line.
        private static int GapAt(StandingFormation snake)
        {
            var members = snake.MemberList;
            for (var i = 1; i < members.Count; i++)
            {
                if (HexCoordinates.Distance(members[i - 1].SlotIndex.Value, members[i].SlotIndex.Value) > 1)
                {
                    return i;
                }
            }

            return 0;
        }

        // Who falls in, in line order: the free toughs on the line, then the nearest of the rest to the tail, as
        // many as the line has slots.
        private void PickGathered(Vector2Int tail)
        {
            _gathered.Clear();
            for (var i = 0; i < _line.Count; i++)
            {
                var slot = _line[i];
                if (!_grid.IsEmpty(slot.x, slot.y) && SnakeBody.IsFreeTough(_grid.At(slot)))
                {
                    _gathered.Add((IWriteableFormationMember)_grid.At(slot));
                }
            }

            while (_gathered.Count < _line.Count)
            {
                IWriteableFormationMember nearest = null;
                var best = int.MaxValue;
                for (var i = 0; i < _freeToughs.Count; i++)
                {
                    var tough = _freeToughs[i];
                    var distance = HexCoordinates.Distance(tail, tough.SlotIndex.Value);
                    if (distance < best && !_gathered.Contains(tough))
                    {
                        best = distance;
                        nearest = tough;
                    }
                }

                _gathered.Add(nearest);
            }
        }

        private StandingFormation StartToughSnake()
        {
            var head = FindToughHead();
            if (head == null)
            {
                return null;
            }

            var snake = TakeSpareFormation();
            snake.Armoured = true;
            snake.Shape = FormationShape.Snake;
            snake.ArrangedOnPass = _arrangePass;
            snake.Heading = StartHeading(head.SlotIndex.Value);
            snake.MemberList.Add(head);
            _formationOf[head] = snake;
            head.SetFormationId(snake.Id);
            head.SetInFormation(true);
            head.SetWalking(false);
            head.SetFormationHeading(DirectionHeading(snake.Heading));
            _formations.Add(snake);
            RebuildMemberList();
            return snake;
        }

        // The body forms on the side away from the heading: toward a free tough beside the head, so toughs that
        // rise side by side are the body as they stand, else toward the farther edge, where it has room.
        private int StartHeading(Vector2Int head)
        {
            for (var direction = 0; direction < HexCoordinates.Directions; direction++)
            {
                var slot = HexCoordinates.Step(head, direction);
                if (_grid.InBounds(slot) && !_grid.IsEmpty(slot.x, slot.y)
                    && SnakeBody.IsFreeTough(_grid.At(slot)))
                {
                    return HexCoordinates.Turn(direction, 3);
                }
            }

            var roomWest = head.x;
            var roomEast = _grid.Columns - 1 - head.x;
            var east = roomWest != roomEast ? roomWest > roomEast : Random01() < 0.5f;
            return east ? 0 : 3;
        }

        // The tough to start a snake, or null: one in the biggest group of touching toughs, the deepest of it, within
        // the rows a snake walks, landed or still gliding in, once ToughSnakeMinMembers toughs are on the board.
        private IWriteableFormationMember FindToughHead()
        {
            if (CountToughs() < _settings.ToughSnakeMinMembers)
            {
                return null;
            }

            MeasureToughGroups();
            var lastRow = LastSnakeRow();
            IWriteableFormationMember head = null;
            var headGroup = 0;
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row <= lastRow && row < _grid.Rows; row++)
                {
                    if (_grid.IsEmpty(col, row) || _grid.At(new Vector2Int(col, row)) is not IArmouredFormationMember tough)
                    {
                        continue;
                    }

                    // The biggest group of touching toughs leads, so the snake starts where most of its body already
                    // is, not in a pocket the rest can't reach.
                    var group = _toughGroups[row * _grid.Columns + col];
                    if (head == null || group > headGroup || (group == headGroup && LeadsBetter(tough, head)))
                    {
                        head = tough;
                        headGroup = group;
                    }
                }
            }

            return head;
        }

        private int CountToughs()
        {
            var toughs = 0;
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (IsToughAt(new Vector2Int(col, row)))
                    {
                        toughs++;
                    }
                }
            }

            return toughs;
        }

        // Fills _toughGroups: each tough's slot gets the size of the group of toughs touching it, one to the next.
        private void MeasureToughGroups()
        {
            var slots = _grid.Columns * _grid.Rows;
            if (_toughGroups == null || _toughGroups.Length != slots)
            {
                _toughGroups = new int[slots];
            }

            Array.Clear(_toughGroups, 0, slots);
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (_toughGroups[row * _grid.Columns + col] == 0 && IsToughAt(new Vector2Int(col, row)))
                    {
                        FillToughGroup(new Vector2Int(col, row));
                    }
                }
            }
        }

        // Collects the group from seed (marking each slot -1 as it's reached), then writes its size to every slot.
        private void FillToughGroup(Vector2Int seed)
        {
            _groupFill.Clear();
            _groupFill.Add(seed);
            _toughGroups[seed.y * _grid.Columns + seed.x] = -1;
            for (var i = 0; i < _groupFill.Count; i++)
            {
                for (var direction = 0; direction < HexCoordinates.Directions; direction++)
                {
                    var next = HexCoordinates.Step(_groupFill[i], direction);
                    if (_grid.InBounds(next) && _toughGroups[next.y * _grid.Columns + next.x] == 0 && IsToughAt(next))
                    {
                        _toughGroups[next.y * _grid.Columns + next.x] = -1;
                        _groupFill.Add(next);
                    }
                }
            }

            for (var i = 0; i < _groupFill.Count; i++)
            {
                _toughGroups[_groupFill[i].y * _grid.Columns + _groupFill[i].x] = _groupFill.Count;
            }
        }

        private bool IsToughAt(Vector2Int slot)
        {
            return !_grid.IsEmpty(slot.x, slot.y) && _grid.At(slot) is IArmouredFormationMember;
        }

        private bool HasFreeTough()
        {
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (!_grid.IsEmpty(col, row) && SnakeBody.IsFreeTough(_grid.At(new Vector2Int(col, row))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The deeper row, then farther west: the west end of the initial fill's tough run, which bends onto the line
        // above at its east end, so the run is the body as it lands.
        private static bool LeadsBetter(IWriteableFormationMember tough, IWriteableFormationMember than)
        {
            var slot = tough.SlotIndex.Value;
            var thanSlot = than.SlotIndex.Value;
            return slot.y != thanSlot.y ? slot.y > thanSlot.y : slot.x < thanSlot.x;
        }

        private StandingFormation ToughSnake()
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                if (_formations[i].Armoured)
                {
                    return _formations[i];
                }
            }

            return null;
        }

        // Every unbreakable on the board goes into the template picked, and the formations standing now become its
        // parts. With one awaiting a lance's discharge, which holds its slot till then, the board waits for the next
        // reshape; with no template that fits, every formation holds till then.
        private void Reshape(Action<IReadOnlyList<SlotMove>> relocate)
        {
            if (!CollectUnbreakables())
            {
                return;
            }

            // The covers' balloons are free while the template is planned, so a line may trade one out; a cover
            // planned again, round it or another, holds whichever it chose.
            LetHostsGo();
            if (!_selector.TryPick(_grid, Catalog(), Query(), _candidates, _settings, _pickIndex, Random01, _plan))
            {
                HoldHostsAgain();
                return;
            }

            ApplyTemplate(relocate);
        }

        // False when an unbreakable awaits a lance's discharge.
        private bool CollectUnbreakables()
        {
            _candidates.Clear();
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (_grid.IsEmpty(col, row) || _grid.At(new Vector2Int(col, row)) is not IWriteableFormationMember member
                        || member is IArmouredFormationMember)
                    {
                        continue;
                    }

                    if (AwaitsDischarge(member))
                    {
                        return false;
                    }

                    _candidates.Add(member);
                }
            }

            return true;
        }

        private bool HasFreeUnbreakable()
        {
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (!_grid.IsEmpty(col, row)
                        && _grid.At(new Vector2Int(col, row)) is IWriteableFormationMember member and not IArmouredFormationMember
                        && !_formationOf.ContainsKey(member))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The level's scheduled scenario and number, and how many may be called: none on a level with no threats
        // (an extra-colour level), which re-forms what stands, nor for the cheat's boards, and a line's width
        // otherwise. A board the cheat's shapes are set for takes its templates whatever the level.
        private TemplateQuery Query()
        {
            var current = _level?.Current;
            var scenario = current?.ScheduledScenario ?? ScenarioKind.Sky;
            var maxCalls = KeepFormations() || (current?.IsExtraColorLevel ?? false) ? 0 : _grid.Columns;
            var level = CheatShapes() != FormationShapes.None ? int.MaxValue : _level?.Level ?? 0;
            return new TemplateQuery(scenario, level, maxCalls, _standing);
        }

        // With the cheat's shapes set, only the templates made of those shapes.
        private IReadOnlyList<FormationTemplate> Catalog()
        {
            var templates = _settings.Templates ?? Array.Empty<FormationTemplate>();
            var shapes = CheatShapes();
            if (shapes == FormationShapes.None)
            {
                return templates;
            }

            _cheatCatalog.Clear();
            for (var i = 0; i < templates.Count; i++)
            {
                var parts = templates[i].Parts;
                var allowed = true;
                for (var p = 0; p < parts.Count; p++)
                {
                    allowed &= shapes.Allows(parts[p].Shape);
                }

                if (allowed)
                {
                    _cheatCatalog.Add(templates[i]);
                }
            }

            return _cheatCatalog;
        }

        private void LetHostsGo()
        {
            _heldBefore.Clear();
            for (var i = 0; i < _formations.Count; i++)
            {
                if (_formations[i].Host != null)
                {
                    _heldBefore.Add(_formations[i]);
                    LetHostGo(_formations[i]);
                }
            }
        }

        // Nothing was planned, so every cover holds the balloon it stood round, as a ring holds its centre's.
        private void HoldHostsAgain()
        {
            for (var i = 0; i < _heldBefore.Count; i++)
            {
                var formation = _heldBefore[i];
                HoldHost(formation, formation.Shape,
                    formation.Shape == FormationShape.Ring ? formation.TurnCentre : formation.HostSlot);
            }

            _heldBefore.Clear();
        }

        // The template's parts take over the formations standing now, in order, each keeping its id; a part past
        // them takes up a new one, and a formation past the parts is let go, its members all given to the parts. A
        // member that stays in a formation never dips out of it. Every part's moves, and the balloons sent out of
        // their way, go to the balancer as one batch: a part may stand where another part's member leaves.
        private void ApplyTemplate(Action<IReadOnlyList<SlotMove>> relocate)
        {
            // A called member in a formation that never steps or turns is only let go of here, once it has landed.
            _rising.RemoveWhere(Landed);
            _retiring.Clear();
            for (var i = 0; i < _formations.Count; i++)
            {
                if (!_formations[i].Armoured)
                {
                    _retiring.Add(_formations[i]);
                    var members = _formations[i].MemberList;
                    for (var m = 0; m < members.Count; m++)
                    {
                        _formationOf.Remove(members[m]);
                    }

                    members.Clear();
                }
            }

            _formations.RemoveAll(OfUnbreakables);
            _partFormations.Clear();
            _moves.Clear();
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var formation = p < _retiring.Count ? _retiring[p] : TakeSpareFormation();
                _formations.Add(formation);
                _partFormations.Add(formation);
                TakeUp(formation, _plan.Part(p));
            }

            for (var i = _plan.PartCount; i < _retiring.Count; i++)
            {
                Release(_retiring[i]);
            }

            MoveBalloonsOutOfTheWay();
            relocate(_moves);
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var formation = _partFormations[p];
                if (formation.Shape == FormationShape.Snake)
                {
                    LineUpSnake(formation);
                }
                else if (TurnsOnBeat(formation.Shape))
                {
                    StartTurning(formation, _plan.Part(p).TurnCentre);
                }
            }

            _standing = _plan.Template;

            // Within the same arrangement, so nothing (the toughs' line least of all) takes a called slot first.
            CallUnbreakables();
        }

        private void TakeUp(StandingFormation formation, PartPlan part)
        {
            var shape = part.Part.Shape;
            formation.Shape = shape;
            formation.ArrangedOnPass = _arrangePass;

            // Before any member sets off: the balance that follows this arrangement must already find the cover's
            // balloon held, or it floats up out of an open cover while the members are on their way.
            HoldHost(formation, shape, shape == FormationShape.Ring ? part.TurnCentre : part.CoveredHost);
            var heading = HeadingFor(shape);
            var assignments = part.Assignments;
            for (var i = 0; i < assignments.Count; i++)
            {
                var member = assignments[i].Member;
                member.SetFormationHeading(heading);
                member.SetInFormation(true);

                // A snake sets it again at its first step; any other shape stands, so a glide into it reads red.
                member.SetWalking(false);
                formation.MemberList.Add(member);
                _formationOf[member] = formation;
                member.SetFormationId(formation.Id);
                if (member.SlotIndex.Value != assignments[i].Target)
                {
                    _moves.Add(new SlotMove(member, assignments[i].Target));
                }
            }
        }

        // A ring or a spinner turns about the slot its part was planned round, either way.
        private void StartTurning(StandingFormation formation, Vector2Int? centre)
        {
            Log.Assert(centre.HasValue, "UnbreakableFormations", "a turning formation was planned with no centre");
            formation.TurnCentre = centre.GetValueOrDefault();
            formation.Clockwise = Random01() < 0.5f;
        }

        // A cover has a host, the balloon the plan just made stands round, and so has a ring with a balloon at its
        // centre: held in its slot from now until the formation lets it go. A cover planned again round the same
        // balloon holds it again at once, so whatever a view hangs on it (its ring of light) carries on.
        private void HoldHost(StandingFormation formation, FormationShape shape, Vector2Int? centre)
        {
            LetHostGo(formation);
            if (shape is FormationShape.ItemCover or FormationShape.Ring && centre is { } hostSlot
                && !_grid.IsEmpty(hostSlot.x, hostSlot.y) && _grid.At(hostSlot) is IWriteableCoverHost host)
            {
                host.SetHeldByCover(true);
                formation.Host = _grid.At(hostSlot);
                formation.HostSlot = hostSlot;
                formation.HostLit = shape == FormationShape.ItemCover;
                RebuildCoveredHosts();
            }
        }

        // Every way a cover ends for its balloon comes through here, so none leaves a balloon held for good, and
        // the list the views read follows here and nowhere else: whatever the caller does next (plan again,
        // release, nothing), no balloon stays listed that no cover holds.
        private void LetHostGo(StandingFormation formation)
        {
            if (formation.Host == null)
            {
                return;
            }

            if (formation.Host is IWriteableCoverHost host)
            {
                host.SetHeldByCover(false);
            }

            formation.Host = null;
            RebuildCoveredHosts();
        }

        // Held, a covered balloon leaves its slot only by what takes anchored balloons off the board on purpose:
        // a pop (a hit, an item, a nuke's blast), the level's ascent, a run's clearing. It is gone from its
        // cover then, which stands round nothing until it changes.
        private void DropHostsThatLeft()
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                var formation = _formations[i];
                if (formation.Host != null && _grid.At(formation.HostSlot) != formation.Host)
                {
                    LetHostGo(formation);
                }
            }
        }

        // The covered balloons are whatever the standing covers hold. Only HoldHost and LetHostGo write a
        // standing formation's host, and each rebuilds this. A ring holds its centre balloon too, but that one is
        // not listed: the list is for the ring of light a cover closes over its balloon, and a ring's own light
        // stays on its unbreakables, with the middle left open (the owner's ask, 2026-11-21).
        private void RebuildCoveredHosts()
        {
            _coveredHosts.Clear();
            for (var i = 0; i < _formations.Count; i++)
            {
                var formation = _formations[i];
                if (formation.Host != null && formation.HostLit)
                {
                    _coveredHosts.Add(new CoveredHost(
                        formation.Host, formation.Id, _grid.IndexToWorldPosition(formation.HostSlot)));
                }
            }
        }

        // A balloon on a slot of the template (the planner lets a part plan over one that can trade places) goes,
        // in the same batch, to the nearest slot a member left or an empty slot the template doesn't use. A
        // member's slot always finds one, since each member landing on a balloon leaves a slot or an empty one
        // stands; one on a called slot takes what is left, or stays, and that slot calls no one.
        private void MoveBalloonsOutOfTheWay()
        {
            _vacated.Clear();
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var assignments = _plan.Part(p).Assignments;
                for (var i = 0; i < assignments.Count; i++)
                {
                    var from = assignments[i].Member.SlotIndex.Value;
                    if (!IsTemplateSlot(from))
                    {
                        _vacated.Add(from);
                    }
                }
            }

            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    var slot = new Vector2Int(col, row);
                    if (_grid.IsEmpty(col, row) && !IsTemplateSlot(slot))
                    {
                        _vacated.Add(slot);
                    }
                }
            }

            for (var p = 0; p < _plan.PartCount; p++)
            {
                var assignments = _plan.Part(p).Assignments;
                for (var i = 0; i < assignments.Count; i++)
                {
                    var target = assignments[i].Target;
                    var cleared = SendOutOfTheWay(target);
                    Log.Assert(cleared, "UnbreakableFormations",
                        $"no slot to send the balloon on {target} to, and a member lands there");
                }
            }

            for (var p = 0; p < _plan.PartCount; p++)
            {
                var called = _plan.Part(p).Called;
                for (var i = 0; i < called.Count; i++)
                {
                    SendOutOfTheWay(called[i]);
                }
            }
        }

        // False when a balloon stays on the slot.
        private bool SendOutOfTheWay(Vector2Int slot)
        {
            if (_grid.IsEmpty(slot.x, slot.y) || _grid.At(slot) is IFormationMember)
            {
                return true;
            }

            if (_vacated.Count == 0 || _grid.At(slot) is not IWriteableDynamicSlotActor balloon)
            {
                return false;
            }

            var nearest = 0;
            for (var v = 1; v < _vacated.Count; v++)
            {
                if (HexCoordinates.Distance(_vacated[v], slot) < HexCoordinates.Distance(_vacated[nearest], slot))
                {
                    nearest = v;
                }
            }

            _moves.Add(new SlotMove(balloon, _vacated[nearest]));
            _vacated.RemoveAt(nearest);
            return true;
        }

        // A slot one of the template's members goes to, or one called from the spawner.
        private bool IsTemplateSlot(Vector2Int slot)
        {
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var part = _plan.Part(p);
                if (part.Called.Contains(slot))
                {
                    return true;
                }

                for (var i = 0; i < part.Assignments.Count; i++)
                {
                    if (part.Assignments[i].Target == slot)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The unbreakables the template still lacks: one called from the spawner for each of its empty slots, rising
        // to it from below its column (the owner's choice). It is the part's member from the moment it is on the
        // board. A slot a balloon still holds calls no one, and the part stands without it.
        private void CallUnbreakables()
        {
            for (var p = 0; p < _plan.PartCount && _caller != null; p++)
            {
                var called = _plan.Part(p).Called;
                for (var i = 0; i < called.Count; i++)
                {
                    var slot = called[i];
                    if (!_grid.IsEmpty(slot.x, slot.y))
                    {
                        continue;
                    }

                    var member = _caller.Call(slot);
                    if (member != null)
                    {
                        TakeCalled(_partFormations[p], member);
                    }
                }
            }

            // A part whose every member was called, and none came, stands as nothing: a ring with no member would
            // still ask for a turn on every beat.
            for (var p = 0; p < _partFormations.Count; p++)
            {
                var formation = _partFormations[p];
                if (formation.MemberList.Count == 0)
                {
                    Release(formation);
                    _formations.Remove(formation);
                }
            }
        }

        private void TakeCalled(StandingFormation formation, IWriteableFormationMember member)
        {
            member.SetInFormation(true);
            member.SetWalking(false);
            member.SetFormationId(formation.Id);
            member.SetFormationHeading(HeadingFor(formation.Shape));
            formation.MemberList.Add(member);
            _formationOf[member] = formation;
            _rising.Add(member);
            if (formation.Shape == FormationShape.Snake)
            {
                OrderSnake(formation);
            }
        }

        // A member called from the spawner is still rising to its slot: its formation takes no step or turn till it
        // lands, so the rise and the step never pull it two ways.
        private bool AwaitsACalledMember(StandingFormation formation)
        {
            if (_rising.Count == 0)
            {
                return false;
            }

            var waiting = false;
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (!_rising.Contains(members[i]))
                {
                    continue;
                }

                if (members[i].IsStable.Value)
                {
                    _rising.Remove(members[i]);
                }
                else
                {
                    waiting = true;
                }
            }

            return waiting;
        }

        // A snake forms as a row and sets off along it, east or west at random, led by the member at that end.
        private void LineUpSnake(StandingFormation snake)
        {
            snake.Heading = Random01() < 0.5f ? 0 : 3;
            OrderSnake(snake);
        }

        // Head to tail along the row it heads along.
        private void OrderSnake(StandingFormation snake)
        {
            var members = snake.MemberList;
            members.Sort(ByColumn);
            if (snake.Heading == 0)
            {
                members.Reverse();
            }

            var heading = DirectionHeading(snake.Heading);
            for (var i = 0; i < members.Count; i++)
            {
                members[i].SetFormationHeading(heading);
            }
        }

        // A line runs along its step between neighbouring slots, measured in world space so the diagonals
        // follow the board's real slot spacing. An item cover points up at the item it shields.
        private Vector2 HeadingFor(FormationShape shape)
        {
            Vector2Int to;
            switch (shape)
            {
                case FormationShape.Horizontal:
                    to = new Vector2Int(1, 0);
                    break;
                case FormationShape.DiagonalDownRight:
                    to = HexCoordinates.DiagonalDown(Vector2Int.zero, true);
                    break;
                case FormationShape.DiagonalDownLeft:
                    to = HexCoordinates.DiagonalDown(Vector2Int.zero, false);
                    break;
                default:
                    return Vector2.up;
            }

            Vector2 step = _grid.IndexToWorldPosition(to) - _grid.IndexToWorldPosition(Vector2Int.zero);
            return step.sqrMagnitude > 0f ? step.normalized : Vector2.right;
        }

        // A step in direction, in world space, so the glitter drifts the way the snake walks.
        private Vector2 DirectionHeading(int direction)
        {
            // The grid's spacing is the same everywhere, so any slot measures it; this one has all six neighbours
            // on a board of 3 by 3 or more, though the world maths doesn't need them on the board.
            var from = new Vector2Int(2, 2);
            Vector2 step = _grid.IndexToWorldPosition(HexCoordinates.Step(from, direction)) - _grid.IndexToWorldPosition(from);
            return step.sqrMagnitude > 0f ? step.normalized : Vector2.right;
        }

        private static bool KeepFormations()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            return BalloonParty.Cheats.CheatState.KeepFormations;
#else
            return false;
#endif
        }

        private static FormationShapes CheatShapes()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            return BalloonParty.Cheats.CheatState.FormationShapes;
#else
            return FormationShapes.None;
#endif
        }

        private int PickIndex(int count)
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            if (BalloonParty.Cheats.CheatState.CheapestFormationSpot)
            {
                return 0;
            }
#endif

            return Mathf.Min((int)(Random01() * count), count - 1);
        }

        // A member popped (or otherwise taken off the board) leaves its formation; the rest stand, and a formation
        // left with none is let go.
        private void OnGridChanged(SlotGridChangedEvent change)
        {
            // Before the arranging guard, so a covered balloon that goes while the service is moving its own members
            // is let go all the same.
            DropHostsThatLeft();
            if (_arranging)
            {
                return;
            }

            // Something moved, so a tough that had nowhere to fall in may have somewhere now.
            _gatherBlocked = false;
            if (change.ChangeType != SlotGridChangeType.Removed || _formations.Count == 0)
            {
                return;
            }

            var lost = false;
            for (var f = _formations.Count - 1; f >= 0; f--)
            {
                var formation = _formations[f];
                var members = formation.MemberList;
                for (var i = members.Count - 1; i >= 0; i--)
                {
                    var member = members[i];
                    var slot = member.SlotIndex.Value;
                    if (!_grid.InBounds(slot) || _grid.At(slot) != member)
                    {
                        member.SetInFormation(false);
                        _formationOf.Remove(member);
                        _rising.Remove(member);
                        members.RemoveAt(i);
                        lost = true;
                    }
                }

                // The rest stand, blue, till the next reshape takes them into a template they have the numbers for,
                // as the tough snake, the toughs' one body, walks on with whoever is left.
                if (members.Count == 0)
                {
                    Release(formation);
                    _formations.RemoveAt(f);
                }
            }

            if (lost)
            {
                RebuildMemberList();
            }
        }

        private StandingFormation TakeSpareFormation()
        {
            StandingFormation formation;
            if (_spareFormations.Count == 0)
            {
                formation = new StandingFormation();
            }
            else
            {
                var last = _spareFormations.Count - 1;
                formation = _spareFormations[last];
                _spareFormations.RemoveAt(last);
            }

            formation.Id = ++_lastFormationId;
            return formation;
        }

        // Frees the formation's members and keeps the formation object for the next one; the caller takes it
        // out of the list.
        private void Release(StandingFormation formation)
        {
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                members[i].SetInFormation(false);
                _formationOf.Remove(members[i]);
                _rising.Remove(members[i]);
            }

            LetHostGo(formation);
            formation.Reset();
            _spareFormations.Add(formation);
        }

        private void ReleaseAll()
        {
            if (_formations.Count == 0)
            {
                return;
            }

            for (var i = 0; i < _formations.Count; i++)
            {
                Release(_formations[i]);
            }

            _formations.Clear();
            RebuildMemberList();
        }

        private void RebuildMemberList()
        {
            _members.Clear();
            for (var f = 0; f < _formations.Count; f++)
            {
                _members.AddRange(_formations[f].MemberList);
            }
        }
    }
}
