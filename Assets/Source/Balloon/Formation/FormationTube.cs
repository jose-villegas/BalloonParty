using System.Collections.Generic;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     A tube's geometry: two parallel lines of the same length with one free line between them, a tunnel a ball
    ///     can run through. A tube runs along a direction (<see cref="HexCoordinates.Step" />): east for a level
    ///     tube, south-east or south-west for a slanted one. Its first line starts at the anchor; each slot of the
    ///     second is two steps across from the first's, turning one and then two sixths clockwise, and the middle
    ///     line is the slot the first step lands on. The middle runs one slot past the first line's start, so it
    ///     holds both mouths. Pure: it lays out slots and moves nothing.
    /// </summary>
    internal static class FormationTube
    {
        /// <summary>The longest spinning tube: one of 5 has room to turn all the way round in very few places.</summary>
        internal const int MostSpinningLength = 4;

        /// <summary>How far from the slot it turns about a spinning tube's walls stand, at most.</summary>
        internal const int SpinReach = 2;

        /// <summary>
        ///     The anchor of a tube of <paramref name="length" /> running along <paramref name="direction" /> whose
        ///     middle line turns about <paramref name="centre" />: the middle slot of that line, or of the two in the
        ///     middle the one further along.
        /// </summary>
        internal static Vector2Int AnchorAbout(Vector2Int centre, int direction, int length)
        {
            // The middle line runs one step clockwise of the first line (AddMiddle): back across to it, then back
            // along it to its start.
            var anchor = HexCoordinates.Step(centre, HexCoordinates.Opposite(direction + 1));
            for (var i = 1; i < (length + 1) / 2; i++)
            {
                anchor = HexCoordinates.Step(anchor, HexCoordinates.Opposite(direction));
            }

            return anchor;
        }

        /// <summary>
        ///     Whether a spinning tube of <paramref name="length" /> can turn all the way round
        ///     <paramref name="centre" />: at every turn its walls are on the board and no deeper than
        ///     <paramref name="lastRow" />, and when it lies level, no deeper than <paramref name="lastFlatRow" />,
        ///     the deepest a line across the board may lie. <paramref name="scratch" /> is overwritten.
        /// </summary>
        internal static bool TurnsAbout(
            SlotGrid grid, Vector2Int centre, int length, int lastRow, int lastFlatRow, List<Vector2Int> scratch)
        {
            scratch.Clear();
            AddSlots(AnchorAbout(centre, 0, length), 0, length, scratch);
            for (var turn = 0; turn < HexCoordinates.Directions; turn++)
            {
                var deepest = turn % FormationSpinner.Axes == 0 ? lastFlatRow : lastRow;
                for (var i = 0; i < scratch.Count; i++)
                {
                    var slot = HexCoordinates.Rotate(scratch[i], centre, turn);
                    if (!grid.InBounds(slot) || slot.y > deepest)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>How many ways <paramref name="shape" /> can run: one for a level tube, two for a slanted one.</summary>
        internal static int Variants(FormationShape shape)
        {
            return shape == FormationShape.Tube ? 1 : 2;
        }

        /// <summary>The direction a tube of <paramref name="shape" /> runs in for <paramref name="variant" />.</summary>
        internal static int Direction(FormationShape shape, int variant)
        {
            return shape == FormationShape.Tube ? 0 : 1 + variant;
        }

        /// <summary>The slot across the tube from <paramref name="slot" /> on its first line: the second line's.</summary>
        internal static Vector2Int Across(Vector2Int slot, int direction)
        {
            return HexCoordinates.Step(HexCoordinates.Step(slot, direction + 1), direction + 2);
        }

        /// <summary>Adds the first line's slots, then the second's, in order from the anchor.</summary>
        internal static void AddSlots(Vector2Int anchor, int direction, int length, List<Vector2Int> slots)
        {
            var slot = anchor;
            for (var i = 0; i < length; i++)
            {
                slots.Add(slot);
                slot = HexCoordinates.Step(slot, direction);
            }

            for (var i = 0; i < length; i++)
            {
                slots.Add(Across(slots[i], direction));
            }
        }

        /// <summary>Adds the middle line's slots, from the one before the anchor's mouth to the far one.</summary>
        internal static void AddMiddle(Vector2Int anchor, int direction, int length, List<Vector2Int> middle)
        {
            var slot = HexCoordinates.Step(anchor, direction + 3);
            for (var i = 0; i <= length; i++)
            {
                middle.Add(HexCoordinates.Step(slot, direction + 1));
                slot = HexCoordinates.Step(slot, direction);
            }
        }
    }
}
