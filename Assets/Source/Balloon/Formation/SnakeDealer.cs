using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Deals a snakes-only template (the meadow's) out of the snakes walking on the board (@ref
    ///     plan_formation_catalog, section 7). The longest snakes go on as the longest parts, keeping their members,
    ///     order and heading. A snake longer than its part leaves its tail behind, turned round, as the makings of
    ///     another; a snake shorter than its part gains members on from its tail, first those left over, then ones
    ///     called from the spawner. A part no snake is left for is laid out as a row and called whole. Pure: it reads
    ///     the board and plans, and moves nothing.
    /// </summary>
    internal sealed class SnakeDealer
    {
        // Straight on, then 60° right and left, then 120° right and left: a tail bends as little as it can.
        private static readonly int[] Turns = { 0, 1, -1, 2, -2 };
        private static readonly IReadOnlyList<IWriteableFormationMember> NoMembers =
            Array.Empty<IWriteableFormationMember>();

        private readonly FormationPlanner _planner;
        private readonly List<StandingFormation> _snakes = new();
        private readonly List<int> _partOrder = new();
        private readonly List<Segment> _segments = new();
        private readonly List<Segment> _spareSegments = new();
        private readonly List<Vector2Int> _line = new();
        private readonly ShotWall _wall = new();
        private readonly Comparison<StandingFormation> _longestSnakeFirst;
        private readonly Comparison<int> _longestPartFirst;
        private TemplatePlan _sorting;

        internal SnakeDealer(FormationPlanner planner)
        {
            _planner = planner;
            _longestSnakeFirst = LongestSnakeFirst;
            _longestPartFirst = LongestPartFirst;
        }

        /// <summary>Whether every part of <paramref name="template" /> is a snake, so it is dealt rather than laid out.</summary>
        internal static bool DealsOnly(FormationTemplate template)
        {
            var parts = template.Parts;
            for (var i = 0; i < parts.Count; i++)
            {
                if (parts[i].Shape != FormationShape.Snake)
                {
                    return false;
                }
            }

            return parts.Count > 0;
        }

        /// <summary>
        ///     Fills <paramref name="plan" /> with <paramref name="template" /> dealt from <paramref name="standing" />'s
        ///     snakes and the rest of <paramref name="unbreakables" />, each part's members head to tail, then its
        ///     called slots in the order they line on. False when a part finds no room on from its tail, or no row to
        ///     stand in.
        /// </summary>
        internal bool TryDeal(
            SlotGrid grid, FormationTemplate template, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IReadOnlyList<StandingFormation> standing, IUnbreakableFormationSettings settings,
            TemplateLayout layout, Func<int, int> pickIndex, Func<float> random01, TemplatePlan plan)
        {
            plan.Begin(template);
            layout.Clear();
            ReturnSegments();
            var parts = template.Parts;
            _partOrder.Clear();
            for (var p = 0; p < parts.Count; p++)
            {
                plan.Add(parts[p]);
                _partOrder.Add(p);
            }

            _sorting = plan;
            _partOrder.Sort(_longestPartFirst);
            CollectSnakes(standing);
            CollectLoose(unbreakables, random01);

            StartParts(plan, layout);
            var lastRow = SnakeWalk.LastRow(grid.Rows, settings);
            for (var k = 0; k < _partOrder.Count; k++)
            {
                var part = plan.Part(_partOrder[k]);
                if (part.Assignments.Count > 0 && !TryGrowTail(grid, part, lastRow, layout))
                {
                    return false;
                }
            }

            if (_segments.Count > 0 || ClosesWall(grid, plan))
            {
                return false;
            }

            return TryLayOutTheRest(grid, settings, layout, pickIndex, plan);
        }

        // The longest snakes go on as the longest parts; a part past them starts from the longest leftover, and a
        // snake past the parts goes whole to the tails of the others.
        private void StartParts(TemplatePlan plan, TemplateLayout layout)
        {
            for (var k = 0; k < _partOrder.Count; k++)
            {
                var part = plan.Part(_partOrder[k]);
                if (k < _snakes.Count)
                {
                    var snake = _snakes[k];
                    part.Predecessor = snake;
                    part.Heading = snake.Heading;
                    Keep(part, snake.MemberList, 0, snake.Heading, layout);
                }
                else if (_segments.Count > 0)
                {
                    var segment = TakeLongestSegment();
                    part.Heading = segment.Heading;
                    Keep(part, segment.Members, 0, segment.Heading, layout);
                    ReturnSegment(segment);
                }
            }

            for (var k = _partOrder.Count; k < _snakes.Count; k++)
            {
                AddSegment(_snakes[k].MemberList, 0, _snakes[k].Heading, reversed: false);
            }
        }

        // A part no snake was left for: a row, called whole, as the planner lays one out.
        private bool TryLayOutTheRest(
            SlotGrid grid, IUnbreakableFormationSettings settings, TemplateLayout layout, Func<int, int> pickIndex,
            TemplatePlan plan)
        {
            for (var k = 0; k < _partOrder.Count; k++)
            {
                var part = plan.Part(_partOrder[k]);
                if (part.Assignments.Count > 0)
                {
                    continue;
                }

                if (!_planner.TryPlanPart(
                        grid, part.Part, NoMembers, layout, settings, pickIndex, part.Assignments, part.Called))
                {
                    return false;
                }

                part.Slots.AddRange(_planner.LastSlots);
            }

            return true;
        }

        // As the planner asks of a part laid out: the members' glides and the called slots must not close a wall of
        // unbreakables across the board that wasn't there already.
        private bool ClosesWall(SlotGrid grid, TemplatePlan plan)
        {
            _wall.Load(grid);
            if (_wall.Spans())
            {
                return false;
            }

            for (var p = 0; p < plan.PartCount; p++)
            {
                var assignments = plan.Part(p).Assignments;
                for (var i = 0; i < assignments.Count; i++)
                {
                    _wall.Set(assignments[i].Member.SlotIndex.Value, false);
                }
            }

            for (var p = 0; p < plan.PartCount; p++)
            {
                var part = plan.Part(p);
                for (var i = 0; i < part.Assignments.Count; i++)
                {
                    _wall.Set(part.Assignments[i].Target, true);
                }

                for (var i = 0; i < part.Called.Count; i++)
                {
                    _wall.Set(part.Called[i], true);
                }
            }

            return _wall.Spans();
        }

        // The snakes walking now, longest first; a tie keeps the board's order.
        private void CollectSnakes(IReadOnlyList<StandingFormation> standing)
        {
            _snakes.Clear();
            for (var i = 0; standing != null && i < standing.Count; i++)
            {
                var formation = standing[i];
                if (!formation.Armoured && formation.Shape == FormationShape.Snake && formation.MemberList.Count > 0)
                {
                    _snakes.Add(formation);
                }
            }

            // List.Sort isn't stable: the index breaks a tie.
            _snakes.Sort(_longestSnakeFirst);
        }

        // An unbreakable in no snake stands alone, heading east or west.
        private void CollectLoose(IReadOnlyList<IWriteableFormationMember> unbreakables, Func<float> random01)
        {
            for (var i = 0; i < unbreakables.Count; i++)
            {
                var member = unbreakables[i];
                if (!InASnake(member))
                {
                    var segment = RentSegment();
                    segment.Members.Add(member);
                    segment.Heading = random01() < 0.5f ? 0 : 3;
                    _segments.Add(segment);
                }
            }
        }

        private bool InASnake(IWriteableFormationMember member)
        {
            for (var i = 0; i < _snakes.Count; i++)
            {
                if (_snakes[i].MemberList.Contains(member))
                {
                    return true;
                }
            }

            return false;
        }

        // The part keeps the first of members where they stand, as many as it takes; the rest are left behind as a
        // snake of their own, turned round so the end that was the tail leads away.
        private void Keep(
            PartPlan part, IReadOnlyList<IWriteableFormationMember> members, int from, int heading,
            TemplateLayout layout)
        {
            var keep = Mathf.Min(part.Part.Members, members.Count - from);
            for (var i = from; i < from + keep; i++)
            {
                var slot = members[i].SlotIndex.Value;
                part.Assignments.Add(new FormationAssignment(members[i], slot));
                part.Slots.Add(slot);
                layout.Taken.Add(slot);
            }

            if (from + keep < members.Count)
            {
                AddSegment(members, from + keep, heading, reversed: true);
            }
        }

        // The members past the part's tail come on from it, slot by slot: those left over first, from the shortest
        // leftover, then ones called from the spawner.
        private bool TryGrowTail(SlotGrid grid, PartPlan part, int lastRow, TemplateLayout layout)
        {
            var need = part.Part.Members - part.Assignments.Count;
            if (need <= 0)
            {
                return true;
            }

            // Away from the member before the tail; past a gap a popped member left, or for a snake of one, back
            // the way it heads.
            var count = part.Assignments.Count;
            var tail = part.Assignments[count - 1].Target;
            var away = count > 1
                ? HexCoordinates.DirectionBetween(part.Assignments[count - 2].Target, tail)
                : -1;
            if (away < 0)
            {
                away = HexCoordinates.Turn(part.Heading ?? 0, 3);
            }

            ExtendTail(grid, tail, away, lastRow, need, layout);
            if (_line.Count < need)
            {
                return false;
            }

            for (var i = 0; i < _line.Count; i++)
            {
                var slot = _line[i];
                part.Slots.Add(slot);
                layout.Taken.Add(slot);
                var joiner = TakeFromShortestSegment();
                if (joiner != null)
                {
                    part.Assignments.Add(new FormationAssignment(joiner, slot));
                }
                else
                {
                    part.Called.Add(slot);
                }
            }

            return true;
        }

        // A line on from tail, away from the body, through empty slots and balloons a snake walks through; never
        // onto a slot another part holds or below the rows a snake walks.
        private void ExtendTail(
            SlotGrid grid, Vector2Int tail, int direction, int lastRow, int count, TemplateLayout layout)
        {
            _line.Clear();
            var end = tail;
            while (_line.Count < count)
            {
                var found = false;
                for (var i = 0; i < Turns.Length && !found; i++)
                {
                    var turned = HexCoordinates.Turn(direction, Turns[i]);
                    var next = HexCoordinates.Step(end, turned);
                    if (!grid.InBounds(next) || next.y > lastRow || _line.Contains(next) || layout.Holds(next)
                        || !(grid.IsEmpty(next.x, next.y) || SnakeWalk.CanPassThrough(grid.At(next))))
                    {
                        continue;
                    }

                    _line.Add(next);
                    end = next;
                    direction = turned;
                    found = true;
                }

                if (!found)
                {
                    return;
                }
            }
        }

        private IWriteableFormationMember TakeFromShortestSegment()
        {
            Segment shortest = null;
            for (var i = 0; i < _segments.Count; i++)
            {
                if (shortest == null || _segments[i].Members.Count < shortest.Members.Count)
                {
                    shortest = _segments[i];
                }
            }

            if (shortest == null)
            {
                return null;
            }

            var member = shortest.Members[0];
            shortest.Members.RemoveAt(0);
            if (shortest.Members.Count == 0)
            {
                _segments.Remove(shortest);
                ReturnSegment(shortest);
            }

            return member;
        }

        private Segment TakeLongestSegment()
        {
            var longest = 0;
            for (var i = 1; i < _segments.Count; i++)
            {
                if (_segments[i].Members.Count > _segments[longest].Members.Count)
                {
                    longest = i;
                }
            }

            var segment = _segments[longest];
            _segments.RemoveAt(longest);
            return segment;
        }

        // Reversed, the end that was furthest from the part kept leads, heading away from it: from its neighbour in
        // the line, or for one member, from the member it was cut from.
        private void AddSegment(
            IReadOnlyList<IWriteableFormationMember> members, int from, int heading, bool reversed)
        {
            var segment = RentSegment();
            for (var i = from; i < members.Count; i++)
            {
                segment.Members.Add(members[i]);
            }

            if (reversed)
            {
                segment.Members.Reverse();
                var behind = segment.Members.Count > 1 ? segment.Members[1] : from > 0 ? members[from - 1] : null;
                var away = behind != null
                    ? HexCoordinates.DirectionBetween(behind.SlotIndex.Value, segment.Members[0].SlotIndex.Value)
                    : -1;
                heading = away >= 0 ? away : HexCoordinates.Turn(heading, 3);
            }

            segment.Heading = heading;
            _segments.Add(segment);
        }

        private Segment RentSegment()
        {
            Segment segment;
            if (_spareSegments.Count > 0)
            {
                segment = _spareSegments[_spareSegments.Count - 1];
                _spareSegments.RemoveAt(_spareSegments.Count - 1);
            }
            else
            {
                segment = new Segment();
            }

            segment.Members.Clear();
            segment.Heading = 0;
            return segment;
        }

        private void ReturnSegment(Segment segment)
        {
            _spareSegments.Add(segment);
        }

        private void ReturnSegments()
        {
            for (var i = 0; i < _segments.Count; i++)
            {
                ReturnSegment(_segments[i]);
            }

            _segments.Clear();
        }

        private int LongestSnakeFirst(StandingFormation a, StandingFormation b)
        {
            var byLength = b.MemberList.Count.CompareTo(a.MemberList.Count);
            return byLength != 0 ? byLength : a.Id.CompareTo(b.Id);
        }

        private int LongestPartFirst(int a, int b)
        {
            var byLength = _sorting.Part(b).Part.Members.CompareTo(_sorting.Part(a).Part.Members);
            return byLength != 0 ? byLength : a.CompareTo(b);
        }

        // Members that stand together in a line head to tail, not yet a part's: a snake's tail left behind, a snake
        // past the template's parts, or an unbreakable in no snake.
        private sealed class Segment
        {
            internal readonly List<IWriteableFormationMember> Members = new();
            internal int Heading;
        }
    }
}
