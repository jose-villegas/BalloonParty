using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Actor;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>One standing formation: its members and its shape.</summary>
    internal sealed class StandingFormation
    {
        internal readonly List<IWriteableFormationMember> MemberList = new();

        internal IReadOnlyList<IWriteableFormationMember> Members => MemberList;
        internal FormationShape Shape { get; set; }

        /// <summary>
        ///     Which formation this is, unlike any other standing with it; each member carries it
        ///     (<see cref="IFormationMember.FormationId" />). A new one each time the object is taken up again.
        /// </summary>
        internal int Id { get; set; }

        /// <summary>
        ///     A snake's walking direction (<see cref="Slots.Grid.HexCoordinates.Step" />); its members run head
        ///     first. A slider's direction from the start of its travel to the end.
        /// </summary>
        internal int Heading { get; set; }

        /// <summary>The cycle's arrangement that last formed or re-planned it.</summary>
        internal int ArrangedOnPass { get; set; }

        /// <summary>
        ///     The snake of toughs (<see cref="IArmouredFormationMember" />), one at most: it takes every other tough
        ///     in at its tail, walks through the balloons in its way, keeping its order, until its last member pops,
        ///     and never changes shape or takes part in a template.
        /// </summary>
        internal bool Armoured { get; set; }

        /// <summary>
        ///     The balloon an item cover stands round, or a ring's centre balloon, held on <see cref="HostSlot" /> for
        ///     as long as it is the host (<see cref="IWriteableCoverHost" />); null for any other shape, and once that
        ///     balloon has popped or been taken off the board (the formation then stands round nothing until it
        ///     changes).
        /// </summary>
        internal IWriteableSlotActor Host { get; set; }

        /// <summary>Where <see cref="Host" /> stood when the formation was planned.</summary>
        internal Vector2Int HostSlot { get; set; }

        /// <summary>
        ///     Whether <see cref="Host" /> gets a ring of light of its own (<see cref="ICoveredHosts" />): a cover's
        ///     does, so its outline closes over the balloon; a ring's centre does not.
        /// </summary>
        internal bool HostLit { get; set; }

        /// <summary>
        ///     The slot a ring, a spinner, a spinning cross or a hinge turns about: a ring's members hold neighbours of
        ///     it, the middle member of a spinner or a cross stands on it, and a hinge's pivot.
        /// </summary>
        internal Vector2Int TurnCentre { get; set; }

        /// <summary>
        ///     The way a formation that turns on the beat is turning; for a slider, whether it is sliding along its
        ///     <see cref="Heading" /> rather than back.
        /// </summary>
        internal bool Clockwise { get; set; }

        /// <summary>
        ///     A hinge's steps one way before it swings back (<see cref="FormationHinge.TurnsRound" />: all the way
        ///     round instead), or a slider's slots before it slides back.
        /// </summary>
        internal int Swing { get; set; }

        /// <summary>
        ///     How many steps clockwise of its arc's start a hinge stands, or a slider along its travel, 0 to
        ///     <see cref="Swing" />.
        /// </summary>
        internal int SwingAt { get; set; }

        internal void Reset()
        {
            MemberList.Clear();
            Host = null;
            HostLit = false;
            Armoured = false;
            Heading = 0;
            ArrangedOnPass = 0;
            Clockwise = false;
            Swing = 0;
            SwingAt = 0;
        }
    }
}
