using System.Collections.Generic;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     The walls of a planned template's tubes, each with the id of the outline its rings of light join. A wall
    ///     is a chain of neighbouring slots, and runs on through every tube joined to the first and the corner slots
    ///     where they bend, so a tunnel of several tubes has two walls as a single one does. The tubes stay a
    ///     formation each: only the outline is shared.
    /// </summary>
    internal sealed class TubeWalls
    {
        private readonly Dictionary<Vector2Int, int> _outlines = new();
        private readonly List<Vector2Int> _tunnel = new();
        private readonly List<Vector2Int> _wall = new();

        /// <summary>
        ///     Finds the walls of every tunnel in <paramref name="plan" />, whose parts stand as
        ///     <paramref name="formations" />. A tunnel's first wall takes its first tube's id, and any other a new
        ///     one from <paramref name="roster" />.
        /// </summary>
        internal void Find(TemplatePlan plan, IReadOnlyList<StandingFormation> formations, FormationRoster roster)
        {
            _outlines.Clear();
            for (var p = 0; p < plan.PartCount; p++)
            {
                var part = plan.Part(p);
                if (!part.Part.IsTube && part.Part.Shape != FormationShape.SpinningTube)
                {
                    continue;
                }

                var first = p;
                _tunnel.Clear();
                _tunnel.AddRange(part.Slots);
                while (p + 1 < plan.PartCount && plan.Part(p + 1).Part.Joined)
                {
                    _tunnel.AddRange(plan.Part(++p).Slots);
                }

                var outline = formations[first].Id;
                while (_tunnel.Count > 0)
                {
                    TakeWall(outline);
                    outline = _tunnel.Count > 0 ? roster.TakeId() : outline;
                }
            }
        }

        /// <summary>The outline of the wall <paramref name="slot" /> is in; false for a slot in none.</summary>
        internal bool TryGetOutline(Vector2Int slot, out int outline)
        {
            return _outlines.TryGetValue(slot, out outline);
        }

        // Takes the first slot left of the tunnel, and every one a chain of neighbours links to it.
        private void TakeWall(int outline)
        {
            _wall.Clear();
            _wall.Add(_tunnel[0]);
            _tunnel.RemoveAt(0);
            for (var w = 0; w < _wall.Count; w++)
            {
                _outlines[_wall[w]] = outline;
                for (var i = _tunnel.Count - 1; i >= 0; i--)
                {
                    if (HexCoordinates.Distance(_tunnel[i], _wall[w]) == 1)
                    {
                        _wall.Add(_tunnel[i]);
                        _tunnel.RemoveAt(i);
                    }
                }
            }
        }
    }
}
