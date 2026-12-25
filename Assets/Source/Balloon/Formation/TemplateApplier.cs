using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Level;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     The board's reshape: picks a template from the catalog (<see cref="TemplateSelector" />), hands its parts
    ///     the standing formations in order, moves every unbreakable into its slot and the balloons out of the way
    ///     in one batch, and calls the unbreakables the template lacks (<see cref="IUnbreakableCaller" />). Owned by
    ///     <see cref="UnbreakableFormationService" />, which guards its moves.
    /// </summary>
    internal sealed class TemplateApplier
    {
        // West to east, so a snake heading east reverses to lead with its eastmost member.
        private static readonly Comparison<IWriteableFormationMember> ByColumn = (a, b) =>
            a.SlotIndex.Value.x - b.SlotIndex.Value.x;

        private readonly SlotGrid _grid;
        private readonly IUnbreakableFormationSettings _settings;
        private readonly IActiveLevelParameters _level;
        private readonly ILevelProgress _progress;
        private readonly IUnbreakableCaller _caller;
        private readonly FormationRoster _roster;
        private readonly CoverHolds _covers;
        private readonly SnakeStepper _stepper;
        private readonly Func<float> _random01;
        private readonly Func<int, int> _pickIndex;
        private readonly List<IWriteableFormationMember> _candidates = new();
        private readonly List<SlotMove> _moves = new();
        private readonly List<Vector2Int> _vacated = new();
        private readonly TemplateSelector _selector = new();
        private readonly TemplatePlan _plan = new();
        private readonly List<StandingFormation> _retiring = new();
        private readonly List<StandingFormation> _partFormations = new();
        private readonly TubeWalls _walls = new();
        private readonly List<FormationTemplate> _cheatCatalog = new();

        // The template the formations stand in now; null before the run's first.
        private FormationTemplate _standing;

        // Reshapes in a row that left the board no bigger: each favours the templates that grow it a little more.
        private int _reshapesWithoutGrowth;

        // The level a template that moves was last picked on: until one is on the current level, the pick leans
        // toward them.
        private int _movedOnLevel = int.MinValue;

        internal TemplateApplier(
            SlotGrid grid, IUnbreakableFormationSettings settings, IActiveLevelParameters level,
            ILevelProgress progress, IUnbreakableCaller caller, FormationRoster roster, SnakeStepper stepper, Func<float> random01)
        {
            _grid = grid;
            _settings = settings;
            _level = level;
            _progress = progress;
            _caller = caller;
            _roster = roster;
            _covers = roster.Covers;
            _stepper = stepper;
            _random01 = random01;
            _pickIndex = PickIndex;
        }

        // Every ReshapeEveryCycles of the run's cycles, from the first. With the cheat, the unbreakables put down
        // form on the next cycle, and stand while none is free.
        internal bool ReshapeDue(int cycles)
        {
            return KeepFormations()
                ? HasFreeUnbreakable()
                : (cycles - 1) % Mathf.Max(1, _settings.ReshapeEveryCycles) == 0;
        }

        // Every unbreakable on the board goes into the template picked, and the formations standing now become its
        // parts. With one awaiting a lance's discharge, which holds its slot till then, the board waits for the next
        // reshape; with no template that fits, every formation holds till then.
        internal void Reshape(Action<IReadOnlyList<SlotMove>> relocate)
        {
            if (!CollectUnbreakables())
            {
                return;
            }

            // The covers' balloons are free while the template is planned, so a line may trade one out; a cover
            // planned again, round it or another, holds whichever it chose.
            _covers.LetHostsGo();
            var query = Query();
            if (!_selector.TryPick(
                    _grid, Catalog(), query, _candidates, _settings, _pickIndex, _random01, _plan, _roster.Formations))
            {
                _covers.HoldHostsAgain();
                CountWithoutGrowth(query);
                return;
            }

            // Grown means the template asked for more than the board held, whether or not every call is answered.
            if (_plan.Template.Total > _candidates.Count)
            {
                _reshapesWithoutGrowth = 0;
            }
            else
            {
                CountWithoutGrowth(query);
            }

            if (_plan.Template.Moves)
            {
                _movedOnLevel = LevelNumber();
            }

            ApplyTemplate(relocate);
        }

        internal void ResetRun()
        {
            _standing = null;
            _reshapesWithoutGrowth = 0;
            _movedOnLevel = int.MinValue;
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

        // Only a reshape that could have grown the board counts: one that may call, with unbreakables to grow from.
        // An extra-colour level calls none, and an empty board or one before the catalog's first level has nothing
        // to hold, so neither stores up a pull for the next ordinary reshape to spend at once.
        private void CountWithoutGrowth(TemplateQuery query)
        {
            if (query.MaxCalls > 0 && _candidates.Count > 0)
            {
                _reshapesWithoutGrowth++;
            }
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

                    if (_stepper.AwaitsDischarge(member))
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
                        && !_roster.InFormation(member))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The level's scheduled scenario and number, and how many may be called: none on a level with no threats
        // (an extra-colour level), which re-forms what stands, nor for the cheat's boards, and a line's width
        // otherwise. A board the cheat's shapes are set for takes its templates whatever the level. And whether a
        // template that moves has been picked on this level yet.
        private TemplateQuery Query()
        {
            var current = _level?.Current;
            var scenario = current?.ScheduledScenario ?? ScenarioKind.Sky;
            var maxCalls = KeepFormations() || (current?.IsExtraColorLevel ?? false) ? 0 : _grid.Columns;
            var level = CheatShapes() != FormationShapes.None ? int.MaxValue : LevelNumber();
            var completion = _progress == null ? 0f : LevelCompletion.Of(_progress, current?.AllowedColors);
            return new TemplateQuery(scenario, level, maxCalls, _standing, _reshapesWithoutGrowth, completion,
                _movedOnLevel == LevelNumber());
        }

        private int LevelNumber()
        {
            return _level?.Level ?? 0;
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

        private int PickIndex(int count)
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            if (BalloonParty.Cheats.CheatState.CheapestFormationSpot)
            {
                return 0;
            }
#endif

            return Mathf.Min((int)(_random01() * count), count - 1);
        }

        // The template's parts take over the formations standing now, each keeping its id: a dealt snake the one it
        // goes on as, the others the rest in order. A part past them takes up a new one, and a formation past the
        // parts is let go, its members all given to the parts. A member that stays in a formation never dips out of
        // it. Every part's moves, and the balloons sent out of their way, go to the balancer as one batch: a part may
        // stand where another part's member leaves.
        private void ApplyTemplate(Action<IReadOnlyList<SlotMove>> relocate)
        {
            // A called member in a formation that never steps or turns is only let go of here, once it has landed.
            _roster.ForgetLanded();
            _retiring.Clear();
            _roster.TakeApartUnbreakables(_retiring);
            _partFormations.Clear();
            _moves.Clear();
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var predecessor = _plan.Part(p).Predecessor;
                _partFormations.Add(predecessor != null && _retiring.Remove(predecessor) ? predecessor : null);
            }

            for (var p = 0; p < _plan.PartCount; p++)
            {
                var formation = _partFormations[p];
                if (formation == null)
                {
                    formation = _retiring.Count > 0 ? TakeFirstRetiring() : _roster.TakeSpareFormation();
                    _partFormations[p] = formation;
                }

                _roster.Add(formation);
                TakeUp(formation, _plan.Part(p));
            }

            OutlineTheTubes();

            for (var i = 0; i < _retiring.Count; i++)
            {
                _roster.Release(_retiring[i]);
            }

            MoveBalloonsOutOfTheWay();
            relocate(_moves);
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var formation = _partFormations[p];
                if (formation.Shape == FormationShape.Snake && !_plan.Part(p).Heading.HasValue)
                {
                    LineUpSnake(formation);
                }
                else if (FormationTurner.TurnsOnBeat(formation.Shape))
                {
                    StartTurning(formation, _plan.Part(p));
                }
                else if (formation.Shape == FormationShape.Slider)
                {
                    StartSliding(formation, _plan.Part(p));
                }
            }

            _standing = _plan.Template;

            // Within the same arrangement, so nothing (the toughs' line least of all) takes a called slot first.
            CallUnbreakables();
        }

        // Each wall of a tunnel glows as one, along every tube joined into it; the members called later find theirs
        // by their slot (TakeCalled).
        private void OutlineTheTubes()
        {
            _walls.Find(_plan, _partFormations, _roster);
            for (var p = 0; p < _plan.PartCount; p++)
            {
                var assignments = _plan.Part(p).Assignments;
                for (var i = 0; i < assignments.Count; i++)
                {
                    if (_walls.TryGetOutline(assignments[i].Target, out var outline))
                    {
                        assignments[i].Member.SetOutlineId(outline);
                    }
                }
            }
        }

        private StandingFormation TakeFirstRetiring()
        {
            var formation = _retiring[0];
            _retiring.RemoveAt(0);
            return formation;
        }

        private void TakeUp(StandingFormation formation, PartPlan part)
        {
            var shape = part.Part.Shape;
            formation.Shape = shape;

            // A snake going on as itself walks on in the same balance; any other is arranged afresh.
            if (formation != part.Predecessor)
            {
                formation.ArrangedOnPass = _roster.ArrangePass;
            }

            if (part.Heading.HasValue)
            {
                TakeUpDealt(formation, part);
                return;
            }

            // Before any member sets off: the balance that follows this arrangement must already find the cover's
            // balloon held, or it floats up out of an open cover while the members are on their way.
            _covers.HoldHost(formation, shape, shape == FormationShape.Ring ? part.TurnCentre : part.CoveredHost);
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
                _roster.Enlist(member, formation);
                member.SetFormationId(formation.Id);
                if (member.SlotIndex.Value != assignments[i].Target)
                {
                    _moves.Add(new SlotMove(member, assignments[i].Target));
                }
            }
        }

        // A dealt snake takes its members head to tail as dealt, its heading with them. One staying where it stands
        // keeps walking as it was; one coming from another snake glides to its slot, red, and the snake waits for
        // it before its next step.
        private void TakeUpDealt(StandingFormation formation, PartPlan part)
        {
            formation.Heading = part.Heading.GetValueOrDefault();
            var heading = _stepper.DirectionHeading(formation.Heading);
            var assignments = part.Assignments;
            for (var i = 0; i < assignments.Count; i++)
            {
                var member = assignments[i].Member;
                member.SetFormationHeading(heading);
                member.SetInFormation(true);
                formation.MemberList.Add(member);
                _roster.Enlist(member, formation);
                member.SetFormationId(formation.Id);
                if (member.SlotIndex.Value != assignments[i].Target)
                {
                    member.SetWalking(false);
                    _roster.AddArriving(member);
                    _moves.Add(new SlotMove(member, assignments[i].Target));
                }
            }
        }

        // A shape that turns about a centre turns about the slot its part was planned round, either
        // way. A hinge stands at the start of its arc, so it swings clockwise first, unless it turns all the way
        // round.
        private void StartTurning(StandingFormation formation, PartPlan part)
        {
            Log.Assert(part.TurnCentre.HasValue, "UnbreakableFormations", "a turning formation was planned with no centre");
            formation.TurnCentre = part.TurnCentre.GetValueOrDefault();
            formation.Swing = part.Part.Swing;
            formation.SwingAt = 0;
            formation.Clockwise = formation.Shape != FormationShape.Hinge || FormationHinge.TurnsRound(formation.Swing)
                ? _random01() < 0.5f
                : true;
        }

        // A slider stands at the start of its travel, so it slides along its heading first.
        private void StartSliding(StandingFormation formation, PartPlan part)
        {
            Log.Assert(part.SlideDirection.HasValue, "UnbreakableFormations", "a slider was planned with no direction");
            formation.Heading = part.SlideDirection.GetValueOrDefault();
            formation.Swing = part.Part.Swing;
            formation.SwingAt = 0;
            formation.Clockwise = true;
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
                        TakeCalled(_partFormations[p], _plan.Part(p), member);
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
                    _roster.Disband(formation);
                }
            }
        }

        // A dealt snake's called members come on behind its tail in the order they were called; a snake laid out as
        // a row is ordered along it again.
        private void TakeCalled(StandingFormation formation, PartPlan part, IWriteableFormationMember member)
        {
            member.SetInFormation(true);
            member.SetWalking(false);
            member.SetFormationId(formation.Id);
            if (_walls.TryGetOutline(member.SlotIndex.Value, out var outline))
            {
                member.SetOutlineId(outline);
            }

            member.SetFormationHeading(part.Heading.HasValue
                ? _stepper.DirectionHeading(formation.Heading)
                : HeadingFor(formation.Shape));
            formation.MemberList.Add(member);
            _roster.Enlist(member, formation);
            _roster.AddArriving(member);
            if (formation.Shape == FormationShape.Snake && !part.Heading.HasValue)
            {
                OrderSnake(formation);
            }
        }

        // A snake forms as a row and sets off along it, east or west at random, led by the member at that end.
        private void LineUpSnake(StandingFormation snake)
        {
            snake.Heading = _random01() < 0.5f ? 0 : 3;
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

            var heading = _stepper.DirectionHeading(snake.Heading);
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
    }
}
