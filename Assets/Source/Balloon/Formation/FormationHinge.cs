using System.Collections.Generic;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     A hinge's geometry: a straight line of two to four whose end member, the pivot, holds its slot while the
    ///     rest of the line turns 60° about it on every beat (<see cref="FormationSpinner.TryTurn" /> plans the
    ///     turn, the pivot as its centre). It sweeps an arc: from its start direction, its swing of steps clockwise,
    ///     then back; a swing of <see cref="HexCoordinates.Directions" /> or more goes all the way round instead, one
    ///     way. Pure: it reads the grid and moves nothing.
    /// </summary>
    internal static class FormationHinge
    {
        /// <summary>The shortest hinge: the pivot and one member turning about it.</summary>
        internal const int LeastMembers = 2;

        /// <summary>The longest hinge: the pivot and three members out along the line.</summary>
        internal const int MostMembers = 4;

        /// <summary>How far out from the pivot the longest hinge's free end stands.</summary>
        internal const int Reach = MostMembers - 1;

        /// <summary>Whether a hinge of this swing turns all the way round rather than back and forth.</summary>
        internal static bool TurnsRound(int swing)
        {
            return swing >= HexCoordinates.Directions;
        }

        /// <summary>
        ///     Every slot a hinge of <paramref name="count" /> members sweeps about <paramref name="pivot" />, the
        ///     pivot's own excepted: out to the line's free end along each direction from <paramref name="start" />,
        ///     <paramref name="swing" /> steps clockwise (all six for a hinge that turns round).
        /// </summary>
        internal static void Sweep(Vector2Int pivot, int start, int swing, int count, List<Vector2Int> slots)
        {
            slots.Clear();
            var directions = TurnsRound(swing) ? HexCoordinates.Directions : swing + 1;
            for (var k = 0; k < directions; k++)
            {
                for (var distance = 1; distance < count; distance++)
                {
                    slots.Add(FormationSpinner.Out(pivot, start + k, distance));
                }
            }
        }

        /// <summary>
        ///     Whether a hinge of <paramref name="count" /> about <paramref name="pivot" /> can sweep its arc from
        ///     <paramref name="start" />: the pivot and every slot it sweeps are on the board and no deeper than
        ///     <paramref name="lastRow" />, and where the arc lies flat (east or west) the pivot's row is no deeper
        ///     than <paramref name="lastFlatRow" />, the deepest a line across the board may lie.
        /// </summary>
        internal static bool IsPivot(
            SlotGrid grid, Vector2Int pivot, int start, int swing, int count, int lastRow, int lastFlatRow,
            List<Vector2Int> sweep)
        {
            if (!grid.InBounds(pivot) || pivot.y > lastRow || (LiesFlat(start, swing) && pivot.y > lastFlatRow))
            {
                return false;
            }

            Sweep(pivot, start, swing, count, sweep);
            for (var i = 0; i < sweep.Count; i++)
            {
                if (!grid.InBounds(sweep[i]) || sweep[i].y > lastRow)
                {
                    return false;
                }
            }

            return true;
        }

        // East and west are directions 0 and 3: an arc that passes either has the line flat along its pivot's row.
        private static bool LiesFlat(int start, int swing)
        {
            var directions = TurnsRound(swing) ? HexCoordinates.Directions : swing + 1;
            for (var k = 0; k < directions; k++)
            {
                if (HexCoordinates.Turn(start, k) % FormationSpinner.Axes == 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
