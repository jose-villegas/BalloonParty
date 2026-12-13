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

        /// <summary>The slot a ring or spinner turns about; null for any other shape.</summary>
        internal Vector2Int? TurnCentre { get; set; }

        /// <summary>The slot of the balloon a cover stands round; null for any other shape.</summary>
        internal Vector2Int? CoveredHost { get; set; }
    }
}
