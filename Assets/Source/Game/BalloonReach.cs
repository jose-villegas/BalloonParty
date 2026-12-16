using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The room a drifting launch balloon takes up around its body's centre, and from that where the centre may
    ///     be on a screen. Alone it has the whole screen. Several balloons share it stacked one above another
    ///     (<see cref="RoomInStack" />): everything of each, down to the bottom of its ribbon, stays a gap above
    ///     everything of the one below wherever each is in its room. A ribbon streams further sideways than a phone
    ///     is wide enough to keep two apart, but hangs no lower than at rest, so apart in height is the one
    ///     arrangement in which neither can cover the other's. A balloon drawn over the one above it keeps its shadow
    ///     under the gap too, so it never darkens that one's ribbon. Balloons may also stand side by side in one row of
    ///     the stack (<see cref="Widest" />), each keeping to its share of the width (<see cref="Column" />,
    ///     <see cref="AcrossColumn" />), its ribbon given that share's room to stream in.
    /// </summary>
    internal readonly struct BalloonReach
    {
        /// <summary>The body's radius.</summary>
        internal readonly float Radius;

        /// <summary>From the centre up to the top of the body at the top of its bob.</summary>
        internal readonly float Up;

        /// <summary>From the centre down to the bottom of the ribbon hanging below it, at the bottom of its bob.</summary>
        internal readonly float Down;

        /// <summary>From the centre to as far as its shadow darkens what is under it, whichever way the light shifts it.</summary>
        internal readonly float Shadow;

        internal BalloonReach(float radius, float up, float down, float shadow)
        {
            Radius = radius;
            Up = up;
            Down = down;
            Shadow = shadow;
        }

        /// <summary>Where the centre may be with the screen to itself, <paramref name="clearance" /> from its edges.</summary>
        internal Rect RoomAlone(Rect area, float clearance)
        {
            var side = Radius + clearance;
            return Rect.MinMaxRect(
                area.xMin + side, area.yMin + Down + clearance, area.xMax - side, area.yMax - Up - clearance);
        }

        /// <summary>
        ///     Where the centre of the balloon at <paramref name="index" /> may be, in a <paramref name="stack" />
        ///     listed top to bottom. <paramref name="drawnOverAbove" /> says for each whether it is drawn over the one
        ///     above it, whose ribbon its shadow would then darken: that shadow counts as part of it toward the gap.
        ///     The height left once every balloon, the gaps and the edges have theirs is split evenly as each one's
        ///     travel up and down; on a screen too short for the stack none is left, and the stack overflows the
        ///     edges evenly.
        /// </summary>
        internal static Rect RoomInStack(
            IReadOnlyList<BalloonReach> stack, IReadOnlyList<bool> drawnOverAbove, int index, Rect area,
            float clearance, float gap)
        {
            var spare = Spare(stack, drawnOverAbove, area, clearance, gap);
            var travel = Mathf.Max(0f, spare) / stack.Count;
            var top = area.yMax - clearance - Mathf.Min(0f, spare) * 0.5f;
            for (var i = 0; ; i++)
            {
                var yMax = top - TopOf(stack, drawnOverAbove, i);
                var yMin = yMax - travel;
                if (i == index)
                {
                    var room = stack[i].RoomAlone(area, clearance);
                    room.yMin = yMin;
                    room.yMax = yMax;
                    return room;
                }

                top = yMin - stack[i].Down - gap;
            }
        }

        /// <summary>
        ///     The height a <paramref name="stack" /> leaves of the screen once every balloon, the gaps and the edges have
        ///     theirs; below zero when the screen is too short for it.
        /// </summary>
        internal static float Spare(
            IReadOnlyList<BalloonReach> stack, IReadOnlyList<bool> drawnOverAbove, Rect area, float clearance, float gap)
        {
            var taken = 2f * clearance + gap * (stack.Count - 1);
            for (var i = 0; i < stack.Count; i++)
            {
                taken += TopOf(stack, drawnOverAbove, i) + stack[i].Down;
            }

            return area.height - taken;
        }

        /// <summary>The room balloons side by side in one row take up: as far up, down and out as the furthest of them.</summary>
        internal static BalloonReach Widest(IReadOnlyList<BalloonReach> row)
        {
            var widest = row[0];
            for (var i = 1; i < row.Count; i++)
            {
                var reach = row[i];
                widest = new BalloonReach(Mathf.Max(widest.Radius, reach.Radius), Mathf.Max(widest.Up, reach.Up),
                    Mathf.Max(widest.Down, reach.Down), Mathf.Max(widest.Shadow, reach.Shadow));
            }

            return widest;
        }

        /// <summary>The share of <paramref name="area" />'s width of the <paramref name="column" />-th of so many, from the left.</summary>
        internal static Rect Column(Rect area, int column, int columns)
        {
            var width = area.width / Mathf.Max(1, columns);
            return new Rect(area.xMin + width * column, area.yMin, width, area.height);
        }

        /// <summary>
        ///     <paramref name="room" />, the height a row of the stack leaves its balloons, kept across to
        ///     <paramref name="column" />: the body <paramref name="clearance" /> from the screen's edge, and its shadow
        ///     (or body, if that reaches further) clearance from a neighbour's column, so it never darkens the
        ///     neighbour's ribbon whichever is drawn over the other.
        /// </summary>
        internal Rect AcrossColumn(Rect room, Rect column, Rect area, float clearance)
        {
            var inner = Mathf.Max(Radius, Shadow);
            var left = column.xMin > area.xMin + 0.01f ? inner : Radius;
            var right = column.xMax < area.xMax - 0.01f ? inner : Radius;
            room.xMin = column.xMin + left + clearance;
            room.xMax = column.xMax - right - clearance;
            return room;
        }

        /// <summary>
        ///     How far to the side of something hanging above it the body's centre must keep for the body to stay
        ///     <paramref name="clearance" /> clear of it, its lowest point <paramref name="above" /> over the centre:
        ///     less the higher it ends, as the body is round.
        /// </summary>
        internal float Aside(float above, float clearance)
        {
            var kept = Radius + clearance;
            var height = Mathf.Clamp(above, 0f, kept);
            return Mathf.Sqrt(kept * kept - height * height);
        }

        // How far a balloon in the stack reaches above its centre: up to the top of its body, or as far as its shadow
        // if it is drawn over the balloon above. The top balloon has nothing above it to darken.
        private static float TopOf(IReadOnlyList<BalloonReach> stack, IReadOnlyList<bool> drawnOverAbove, int index)
        {
            var reach = stack[index];
            return index > 0 && drawnOverAbove[index] ? Mathf.Max(reach.Up, reach.Shadow) : reach.Up;
        }
    }
}
