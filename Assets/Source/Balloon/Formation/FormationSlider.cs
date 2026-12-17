using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     A slider's geometry: a block of rows of its width, each row one step down a diagonal (its lean,
    ///     south-east or south-west) from the one above, so it stands as a parallelogram. On every beat the whole
    ///     block slides one slot along its slide direction: east or west along its rows, or along one of the
    ///     diagonals; its travel of slots one way, then as many back. Pure: it reads the grid and plans moves, and
    ///     moves nothing.
    /// </summary>
    internal static class FormationSlider
    {
        /// <summary>A variant for each lean (south-east, south-west) and each of the six slide directions.</summary>
        internal const int Variants = 2 * HexCoordinates.Directions;

        private const int SouthEast = 1;
        private const int SouthWest = 2;

        /// <summary>The diagonal each row steps down from the one above it.</summary>
        internal static int Lean(int variant)
        {
            return variant < HexCoordinates.Directions ? SouthEast : SouthWest;
        }

        /// <summary>The direction the slider first slides in, from the start of its travel.</summary>
        internal static int Direction(int variant)
        {
            return variant % HexCoordinates.Directions;
        }

        /// <summary>
        ///     Whether <paramref name="variant" /> is one a slider of this height and axis takes: a slide along its
        ///     rows goes east or west, one along a diagonal any other way, and a single row leans one way only, as
        ///     both leans lay it out the same.
        /// </summary>
        internal static bool Takes(int variant, int height, bool diagonally)
        {
            var level = Direction(variant) % FormationSpinner.Axes == 0;
            return level != diagonally && (height > 1 || Lean(variant) == SouthEast);
        }

        /// <summary>Adds the block's slots row by row, each from its west end, from <paramref name="anchor" />.</summary>
        internal static void AddSlots(Vector2Int anchor, int width, int height, int lean, List<Vector2Int> slots)
        {
            var rowStart = anchor;
            for (var row = 0; row < height; row++)
            {
                var slot = rowStart;
                for (var i = 0; i < width; i++)
                {
                    slots.Add(slot);
                    slot = HexCoordinates.Step(slot, 0);
                }

                rowStart = HexCoordinates.Step(rowStart, lean);
            }
        }

        /// <summary>
        ///     Every slot the block holds at some point of its travel from <paramref name="slots" />, its start,
        ///     <paramref name="travel" /> slots along <paramref name="direction" />, each once.
        /// </summary>
        internal static void Sweep(
            IReadOnlyList<Vector2Int> slots, int direction, int travel, List<Vector2Int> sweep)
        {
            sweep.Clear();
            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                for (var step = 0; step <= travel; step++)
                {
                    if (!sweep.Contains(slot))
                    {
                        sweep.Add(slot);
                    }

                    slot = HexCoordinates.Step(slot, direction);
                }
            }
        }

        /// <summary>
        ///     Plans one slide into <paramref name="moves" />: every member one slot along
        ///     <paramref name="direction" />, and a balloon in a slot the block slides into goes to the slot its
        ///     row's tail leaves. False, with no moves, when a slot it would slide into is off the board or holds
        ///     something it can't trade places with (<see cref="SnakeWalk.IsOpen" />), or when the slide would close
        ///     <paramref name="wall" /> (null checks nothing).
        /// </summary>
        internal static bool TrySlide(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> members, int direction, ShotWall wall,
            List<SlotMove> moves)
        {
            moves.Clear();
            for (var i = 0; i < members.Count; i++)
            {
                var target = HexCoordinates.Step(members[i].SlotIndex.Value, direction);
                if (!grid.InBounds(target)
                    || (!FormationMoves.StandsOn(members, target) && !SnakeWalk.IsOpen(grid, target)))
                {
                    moves.Clear();
                    return false;
                }

                moves.Add(new SlotMove(members[i], target));
            }

            if (FormationMoves.ClosesWall(wall, moves))
            {
                moves.Clear();
                return false;
            }

            var sliding = moves.Count;
            for (var i = 0; i < sliding; i++)
            {
                var taken = moves[i].Target;
                if (FormationMoves.StandsOn(members, taken) || grid.IsEmpty(taken.x, taken.y)
                    || grid.At(taken) is not IWriteableDynamicSlotActor balloon)
                {
                    continue;
                }

                moves.Add(new SlotMove(balloon, TailOf(members, moves[i].Actor.SlotIndex.Value, direction)));
            }

            return true;
        }

        // The last member back from slot against the slide: no member slides into its slot.
        private static Vector2Int TailOf(
            IReadOnlyList<IWriteableFormationMember> members, Vector2Int slot, int direction)
        {
            var behind = HexCoordinates.Step(slot, HexCoordinates.Opposite(direction));
            while (FormationMoves.StandsOn(members, behind))
            {
                slot = behind;
                behind = HexCoordinates.Step(slot, HexCoordinates.Opposite(direction));
            }

            return slot;
        }
    }
}
