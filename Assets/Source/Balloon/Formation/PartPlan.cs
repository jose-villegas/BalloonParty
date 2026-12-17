using System.Collections.Generic;
using BalloonParty.Configuration.Balloons;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     One part of a picked template, planned on the board: its slots in the order its shape lays them out (a
    ///     tube's first line, then its second, each from the anchor's end), the unbreakables that go to them, and the
    ///     slots left for unbreakables called from the spawner.
    /// </summary>
    internal sealed class PartPlan
    {
        internal readonly List<Vector2Int> Slots = new();
        internal readonly List<FormationAssignment> Assignments = new();
        internal readonly List<Vector2Int> Called = new();

        internal FormationPart Part { get; set; }

        /// <summary>
        ///     The slot a turning shape (<see cref="FormationTurner.TurnsOnBeat" />) turns about; null for any other
        ///     shape.
        /// </summary>
        internal Vector2Int? TurnCentre { get; set; }

        /// <summary>The slot of the balloon a cover stands round; null for any other shape.</summary>
        internal Vector2Int? CoveredHost { get; set; }

        /// <summary>The direction a slider first slides in; null for any other shape.</summary>
        internal int? SlideDirection { get; set; }

        /// <summary>
        ///     The snake walking now that this part goes on as (<see cref="SnakeDealer" />), keeping its id; null for a
        ///     part that takes up a formation anew.
        /// </summary>
        internal StandingFormation Predecessor { get; set; }

        /// <summary>
        ///     A dealt snake's heading, its <see cref="Assignments" /> then <see cref="Called" /> head to tail; null when
        ///     the part was laid out, and a snake part lines up afresh.
        /// </summary>
        internal int? Heading { get; set; }
    }
}
