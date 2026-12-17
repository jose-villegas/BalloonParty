using UnityEngine;

namespace BalloonParty.Slots.Grid
{
    /// <summary>Pure coordinate math for the pointy-top, odd-row-shifted hex grid used by <see cref="SlotGrid" />.</summary>
    internal static class HexCoordinates
    {
        /// <summary>The six ways out of a slot, numbered from east clockwise on screen (rows run down).</summary>
        internal const int Directions = 6;

        // Axial steps in direction order: east, south-east, south-west, west, north-west, north-east.
        private static readonly Vector2Int[] AxialSteps =
        {
            new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(0, -1), new(1, -1),
        };

        public static Vector2Int[] HexNeighborIndices(int col, int row)
        {
            var shiftedCol = col + (row % 2 == 0 ? -1 : 1);

            return new[]
            {
                new Vector2Int(col - 1, row),
                new Vector2Int(col + 1, row),
                new Vector2Int(col, row - 1),
                new Vector2Int(shiftedCol, row - 1),
                new Vector2Int(col, row + 1),
                new Vector2Int(shiftedCol, row + 1)
            };
        }

        public static void HexNeighborIndices(int col, int row, Vector2Int[] buffer)
        {
            var shiftedCol = col + (row % 2 == 0 ? -1 : 1);
            buffer[0] = new Vector2Int(col - 1, row);
            buffer[1] = new Vector2Int(col + 1, row);
            buffer[2] = new Vector2Int(col, row - 1);
            buffer[3] = new Vector2Int(shiftedCol, row - 1);
            buffer[4] = new Vector2Int(col, row + 1);
            buffer[5] = new Vector2Int(shiftedCol, row + 1);
        }

        public static Vector3 IndexToWorldPosition(Vector2Int index, Vector2 separation, Vector2 offset)
        {
            var hIndex = (index.x * 2) + (index.y % 2);
            return new Vector3(
                ((hIndex - offset.x) * separation.x) - (separation.x / 2f),
                (-index.y * separation.y) + offset.y,
                0f);
        }

        /// <summary>Steps between two slots along hex neighbours (odd rows shifted right).</summary>
        public static int Distance(Vector2Int a, Vector2Int b)
        {
            // Odd-row offset → axial: odd rows sit half a column right, so their axial q is col - (row - 1) / 2.
            var aq = a.x - ((a.y - (a.y & 1)) / 2);
            var bq = b.x - ((b.y - (b.y & 1)) / 2);
            var dq = aq - bq;
            var dr = a.y - b.y;
            return (Mathf.Abs(dq) + Mathf.Abs(dr) + Mathf.Abs(dq + dr)) / 2;
        }

        /// <summary>
        ///     The neighbour one step from <paramref name="slot" /> in <paramref name="direction" />: 0 east, then
        ///     clockwise on screen in 60° turns. Any whole number wraps round.
        /// </summary>
        public static Vector2Int Step(Vector2Int slot, int direction)
        {
            // No turn: Turn only wraps the direction into 0 to 5.
            var step = AxialSteps[Turn(direction, 0)];
            var q = slot.x - ((slot.y - (slot.y & 1)) / 2) + step.x;
            var r = slot.y + step.y;
            return new Vector2Int(q + ((r - (r & 1)) / 2), r);
        }

        /// <summary>
        ///     <paramref name="slot" /> turned <paramref name="turns" /> 60° steps clockwise on screen about
        ///     <paramref name="centre" />, at the same distance from it: a neighbour east of the centre turns to the
        ///     one south-east. Any slot turns, not only those on the six lines through the centre.
        /// </summary>
        public static Vector2Int Rotate(Vector2Int slot, Vector2Int centre, int turns)
        {
            var cq = centre.x - ((centre.y - (centre.y & 1)) / 2);
            var dq = slot.x - ((slot.y - (slot.y & 1)) / 2) - cq;
            var dr = slot.y - centre.y;
            for (var i = Turn(turns, 0); i > 0; i--)
            {
                var q = -dr;
                dr += dq;
                dq = q;
            }

            var r = centre.y + dr;
            return new Vector2Int(cq + dq + ((r - (r & 1)) / 2), r);
        }

        /// <summary>The direction opposite <paramref name="direction" />, in 0 to 5.</summary>
        public static int Opposite(int direction)
        {
            return Turn(direction, Directions / 2);
        }

        /// <summary><paramref name="direction" /> turned <paramref name="turns" /> 60° steps clockwise, in 0 to 5.</summary>
        public static int Turn(int direction, int turns)
        {
            return (((direction + turns) % Directions) + Directions) % Directions;
        }

        /// <summary>The direction from <paramref name="from" /> to its neighbour <paramref name="to" />, or -1.</summary>
        public static int DirectionBetween(Vector2Int from, Vector2Int to)
        {
            for (var direction = 0; direction < Directions; direction++)
            {
                if (Step(from, direction) == to)
                {
                    return direction;
                }
            }

            return -1;
        }

        /// <summary>The next slot one row down along a diagonal: down-right when <paramref name="right" />, else down-left.</summary>
        public static Vector2Int DiagonalDown(Vector2Int slot, bool right)
        {
            var even = slot.y % 2 == 0;
            var col = right
                ? (even ? slot.x : slot.x + 1)
                : (even ? slot.x - 1 : slot.x);
            return new Vector2Int(col, slot.y + 1);
        }
    }
}
