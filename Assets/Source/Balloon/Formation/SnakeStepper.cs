using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Projectile;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Steps a snake, unbreakable or tough, once along the board (<see cref="SnakeWalk" />), and answers the
    ///     board reads every formation's moves share: a member held for a lance's discharge, the shot wall a move
    ///     must not close, and a direction's heading in world space. Owned by
    ///     <see cref="UnbreakableFormationService" />.
    /// </summary>
    internal sealed class SnakeStepper
    {
        private readonly SlotGrid _grid;
        private readonly IUnbreakableFormationSettings _settings;
        private readonly IProjectileRegistry _projectiles;
        private readonly ShotWall _wall = new();
        private readonly List<SlotMove> _moves = new();
        private readonly List<Vector2Int> _trail = new();

        internal SnakeStepper(SlotGrid grid, IUnbreakableFormationSettings settings, IProjectileRegistry projectiles)
        {
            _grid = grid;
            _settings = settings;
            _projectiles = projectiles;
        }

        internal void Walk(StandingFormation snake, int lastRow, Action<IReadOnlyList<SlotMove>> relocate)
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

        internal int FreeFromTail(IReadOnlyList<IWriteableFormationMember> members)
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
        internal bool AwaitsDischarge(IWriteableFormationMember member)
        {
            return _projectiles != null && member is IBalloonModel balloon && _projectiles.AwaitsDischarge(balloon);
        }

        internal bool AwaitsDischarge(StandingFormation formation)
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
        internal ShotWall LoadWall()
        {
            _wall.Load(_grid);
            return _wall.Spans() ? null : _wall;
        }

        // A snake keeps a horizontal line's rows: never in the bottom HorizontalBottomClearance rows.
        internal int LastSnakeRow()
        {
            return SnakeWalk.LastRow(_grid.Rows, _settings);
        }

        // A step in direction, in world space, so the glitter drifts the way the snake walks.
        internal Vector2 DirectionHeading(int direction)
        {
            // The grid's spacing is the same everywhere, so any slot measures it; this one has all six neighbours
            // on a board of 3 by 3 or more, though the world maths doesn't need them on the board.
            var from = new Vector2Int(2, 2);
            return HeadingBetween(from, HexCoordinates.Step(from, direction));
        }

        // The way from one slot to another, in world space: a member turning or sliding heads straight for the slot
        // it lands on.
        internal Vector2 HeadingBetween(Vector2Int from, Vector2Int to)
        {
            Vector2 step = _grid.IndexToWorldPosition(to) - _grid.IndexToWorldPosition(from);
            return step.sqrMagnitude > 0f ? step.normalized : Vector2.right;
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
    }
}
