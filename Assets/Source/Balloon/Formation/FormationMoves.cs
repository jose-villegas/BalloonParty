using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     What every formation that moves its members as one batch (<see cref="SlotMove" />) asks of the board: a
    ///     turn (<see cref="FormationSpinner" />) or a slide (<see cref="FormationSlider" />). Pure.
    /// </summary>
    internal static class FormationMoves
    {
        /// <summary>Whether one of <paramref name="members" /> stands on <paramref name="slot" />.</summary>
        internal static bool StandsOn(IReadOnlyList<IWriteableFormationMember> members, Vector2Int slot)
        {
            for (var i = 0; i < members.Count; i++)
            {
                if (members[i].SlotIndex.Value == slot)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     Whether <paramref name="moves" /> would close <paramref name="wall" />: the movers off the slots they
        ///     leave and onto those they move into, then back. Null checks nothing.
        /// </summary>
        internal static bool ClosesWall(ShotWall wall, IReadOnlyList<SlotMove> moves)
        {
            if (wall == null)
            {
                return false;
            }

            Shift(wall, moves, true);
            var closes = wall.Spans();
            Shift(wall, moves, false);
            return closes;
        }

        private static void Shift(ShotWall wall, IReadOnlyList<SlotMove> moves, bool moved)
        {
            // Every slot emptied before any is filled: one mover's target can be another's slot.
            for (var i = 0; i < moves.Count; i++)
            {
                wall.Set(moved ? moves[i].Actor.SlotIndex.Value : moves[i].Target, false);
            }

            for (var i = 0; i < moves.Count; i++)
            {
                wall.Set(moved ? moves[i].Target : moves[i].Actor.SlotIndex.Value, true);
            }
        }
    }
}
