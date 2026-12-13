using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Keeps the toughs' one snake (<see cref="IUnbreakableFormationSettings.ToughSnakes" />): starts it from the
    ///     biggest group of touching toughs, takes every free tough in at its tail (<see cref="SnakeBody" />), closes
    ///     the gaps a popped member leaves, and steps it on its own clock. Owned by
    ///     <see cref="UnbreakableFormationService" />, which guards its moves.
    /// </summary>
    internal sealed class ToughSnakeKeeper
    {
        private readonly SlotGrid _grid;
        private readonly IUnbreakableFormationSettings _settings;
        private readonly FormationRoster _roster;
        private readonly SnakeStepper _stepper;
        private readonly Func<float> _random01;
        private readonly List<SlotMove> _moves = new();
        private readonly List<Vector2Int> _line = new();
        private readonly List<Vector2Int> _headLine = new();
        private readonly List<Vector2Int> _groupFill = new();
        private readonly List<Vector2Int> _leftSlots = new();
        private readonly List<IWriteableFormationMember> _freeToughs = new();
        private readonly List<IWriteableFormationMember> _gathered = new();

        // Set when free toughs had nowhere to fall in; cleared by the next change on the board.
        private bool _gatherBlocked;
        // Per slot (row * Columns + col), the size of the group of touching toughs it belongs to; 0 for none.
        private int[] _toughGroups;

        internal ToughSnakeKeeper(
            SlotGrid grid, IUnbreakableFormationSettings settings, FormationRoster roster, SnakeStepper stepper,
            Func<float> random01)
        {
            _grid = grid;
            _settings = settings;
            _roster = roster;
            _stepper = stepper;
            _random01 = random01;
        }

        // See UnbreakableFormationService.ToughsDueToGather.
        internal bool DueToGather()
        {
            var snake = _roster.ToughSnake();
            return snake == null ? FindToughHead() != null : !_gatherBlocked && (HasFreeTough() || GapAt(snake) > 0);
        }

        internal void Unblock()
        {
            _gatherBlocked = false;
        }

        internal void Step(Action<IReadOnlyList<SlotMove>> relocate, bool afterArranging)
        {
            var snake = _roster.ToughSnake();
            if (snake == null)
            {
                return;
            }

            if (snake.MemberList.Count > 0 && !(afterArranging && snake.ArrangedOnPass == _roster.ArrangePass))
            {
                _stepper.Walk(snake, _stepper.LastSnakeRow(), relocate);
            }

            GatherToughs(relocate);
        }

        // The board's toughs are one body. They form up the moment they are on the board, still gliding in, so the
        // initial fill's run is the snake as it rises and the balancer, which leaves a formation's members be, never
        // pulls it apart: with no snake and ToughSnakeMinMembers toughs on the board, the deepest within the rows a snake
        // walks starts it where it stands, and every free tough falls in behind the tail at once.
        // reformed: the snake was just started over from the bigger group, so it isn't started over again.
        internal void GatherToughs(Action<IReadOnlyList<SlotMove>> relocate, bool reformed = false)
        {
            var snake = _roster.ToughSnake() ?? StartToughSnake();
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
                        && !_stepper.AwaitsDischarge((IWriteableFormationMember)_grid.At(new Vector2Int(col, row))))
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
                && FindToughHead() is { } better && !_roster.InFormation(better))
            {
                _roster.Disband(snake);
                _roster.RebuildMemberList();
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
            var heading = _stepper.DirectionHeading(snake.Heading);
            for (var i = 0; i < _gathered.Count; i++)
            {
                var tough = _gathered[i];
                tough.SetInFormation(true);
                tough.SetWalking(walking);
                tough.SetFormationHeading(heading);
                members.Add(tough);
                _roster.Enlist(tough, snake);
                tough.SetFormationId(snake.Id);
            }

            _roster.RebuildMemberList();
            relocate(_moves);
        }

        // The line on from the tail, or, where the tail is boxed in and the head has more room, on from the head: the
        // snake turns round, as it does walking into a dead end, so the toughs fall in at whichever end takes more.
        private void ExtendLine(StandingFormation snake)
        {
            var members = snake.MemberList;
            var lastRow = _stepper.LastSnakeRow();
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
            var lastRow = _stepper.LastSnakeRow();
            // Each pass closes the first gap, so there are never more passes than members.
            for (var pass = 0; pass < members.Count; pass++)
            {
                var gap = GapAt(snake);
                if (gap == 0)
                {
                    return;
                }

                // The members behind a plowed one wait for its discharge; its pop closes the gap's other end.
                if (_stepper.FreeFromTail(members) < members.Count - gap)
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

            var snake = _roster.TakeSpareFormation();
            snake.Armoured = true;
            snake.Shape = FormationShape.Snake;
            snake.ArrangedOnPass = _roster.ArrangePass;
            snake.Heading = StartHeading(head.SlotIndex.Value);
            snake.MemberList.Add(head);
            _roster.Enlist(head, snake);
            head.SetFormationId(snake.Id);
            head.SetInFormation(true);
            head.SetWalking(false);
            head.SetFormationHeading(_stepper.DirectionHeading(snake.Heading));
            _roster.Add(snake);
            _roster.RebuildMemberList();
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
            var east = roomWest != roomEast ? roomWest > roomEast : _random01() < 0.5f;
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
            var lastRow = _stepper.LastSnakeRow();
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
    }
}
