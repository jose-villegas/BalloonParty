using System.Collections.Generic;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     What the parts of a template planned so far hold, for the parts after them: the slots their members will
    ///     stand on, the slots they keep clear (a turning part's sweep, a tube's middle line, a cover's host), the
    ///     slots their unbreakables leave, and, when the last part is a tube, its shape and middle line, for a tube
    ///     joined to it.
    /// </summary>
    internal sealed class TemplateLayout
    {
        internal readonly List<Vector2Int> Taken = new();
        internal readonly List<Vector2Int> Kept = new();
        internal readonly List<Vector2Int> Left = new();
        internal readonly List<Vector2Int> TubeMiddle = new();

        /// <summary>Whether the last part planned is a tube, which the next part may join.</summary>
        internal bool LastIsTube { get; private set; }

        /// <summary>The direction the last tube runs in (<see cref="FormationTube.Direction" />).</summary>
        internal int LastTubeDirection { get; private set; }

        internal void Clear()
        {
            Taken.Clear();
            Kept.Clear();
            Left.Clear();
            TubeMiddle.Clear();
            LastIsTube = false;
        }

        /// <summary>Whether a later part may not stand on <paramref name="slot" />.</summary>
        internal bool Holds(Vector2Int slot)
        {
            return Taken.Contains(slot) || Kept.Contains(slot);
        }

        /// <summary>Keeps every slot within <paramref name="radius" /> steps of <paramref name="centre" /> clear.</summary>
        internal void KeepDisc(SlotGrid grid, Vector2Int centre, int radius)
        {
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    var slot = new Vector2Int(col, row);
                    if (HexCoordinates.Distance(slot, centre) <= radius)
                    {
                        Kept.Add(slot);
                    }
                }
            }
        }

        /// <summary>Records a tube's shape and its middle line as the last part.</summary>
        internal void SetTube(int direction, IReadOnlyList<Vector2Int> middle)
        {
            LastTubeDirection = direction;
            TubeMiddle.Clear();
            TubeMiddle.AddRange(middle);
            LastIsTube = true;
        }

        /// <summary>The last part planned is not a tube: nothing after it may join one.</summary>
        internal void EndTube()
        {
            TubeMiddle.Clear();
            LastIsTube = false;
        }
    }
}
