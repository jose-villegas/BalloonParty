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
