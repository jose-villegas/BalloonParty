using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Grid;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Turns a ring, a spinner or a spinning cross once about its centre (<see cref="FormationRing" />,
    ///     <see cref="FormationSpinner" />), or a hinge about its pivot, back and forth across its arc
    ///     (<see cref="FormationHinge" />), and turns every one of them but the hinges the other way on the
    ///     board's turn-back beat. Owned by <see cref="UnbreakableFormationService" />.
    /// </summary>
    internal sealed class FormationTurner
    {
        private readonly SlotGrid _grid;
        private readonly IUnbreakableFormationSettings _settings;
        private readonly FormationRoster _roster;
        private readonly SnakeStepper _stepper;
        private readonly List<SlotMove> _moves = new();

        internal FormationTurner(
            SlotGrid grid, IUnbreakableFormationSettings settings, FormationRoster roster, SnakeStepper stepper)
        {
            _grid = grid;
            _settings = settings;
            _roster = roster;
            _stepper = stepper;
        }

        // The shapes that turn about a centre on the beat.
        internal static bool TurnsOnBeat(FormationShape shape)
        {
            return shape is FormationShape.Ring or FormationShape.Spinner or FormationShape.Hinge
                or FormationShape.SpinningCross;
        }

        internal void Turn(StandingFormation formation, Action<IReadOnlyList<SlotMove>> relocate)
        {
            // A member a lance plowed holds its slot until the discharge shatters it, and the formation turns as one.
            if (_stepper.AwaitsDischarge(formation))
            {
                return;
            }

            // A hinge at the end of its arc swings back.
            if (AtArcEnd(formation, formation.Clockwise))
            {
                formation.Clockwise = !formation.Clockwise;
            }

            if (!TryTurn(formation, formation.Clockwise))
            {
                // Something it can't pass stands in its way: it turns back, as a snake boxed in does. A hinge only
                // within its arc.
                if (AtArcEnd(formation, !formation.Clockwise) || !TryTurn(formation, !formation.Clockwise))
                {
                    return;
                }

                formation.Clockwise = !formation.Clockwise;
            }

            if (formation.Shape == FormationShape.Hinge)
            {
                formation.SwingAt += formation.Clockwise ? 1 : -1;
            }

            // Each member heads along its own arc round the centre. The one a spinner turns about goes nowhere: it
            // is not walking, and keeps the heading it has.
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (FormationSpinner.TryLocate(
                        formation.TurnCentre, members[i].SlotIndex.Value, ReachOf(formation), out var around, out _))
                {
                    members[i].SetWalking(true);
                    members[i].SetFormationHeading(
                        _stepper.DirectionHeading(FormationRing.Tangent(around, formation.Clockwise)));
                }
            }

            relocate(_moves);
        }

        // Turning back has a beat of its own, one for the whole board: every TurnReverseEveryCycles cycles, every
        // ring, spinner and spinning cross standing turns the other way, together. A hinge swings back at the ends of its arc
        // instead, unless it turns all the way round.
        internal void TurnBackOnTheBeat(int cycles)
        {
            var every = _settings.TurnReverseEveryCycles;
            if (every <= 0 || cycles % every != 0)
            {
                return;
            }

            var formations = _roster.Formations;
            for (var i = 0; i < formations.Count; i++)
            {
                if (TurnsOnBeat(formations[i].Shape) && !SwingsInAnArc(formations[i]))
                {
                    formations[i].Clockwise = !formations[i].Clockwise;
                }
            }
        }

        // The wall is loaded for each try: a ring's try does not leave it exactly as it found it (a free
        // unbreakable in the slot the arc would turn into is cleared off it), and the second try must not read that.
        private bool TryTurn(StandingFormation formation, bool clockwise)
        {
            return formation.Shape == FormationShape.Ring
                ? FormationRing.TryTurn(
                    _grid, formation.TurnCentre, formation.MemberList, clockwise, _stepper.LoadWall(), _moves)
                : FormationSpinner.TryTurn(
                    _grid, formation.TurnCentre, formation.MemberList, clockwise, _stepper.LoadWall(), _moves,
                    ReachOf(formation));
        }

        private static int ReachOf(StandingFormation formation)
        {
            return formation.Shape == FormationShape.Hinge ? FormationHinge.Reach : FormationSpinner.Reach;
        }

        private static bool SwingsInAnArc(StandingFormation formation)
        {
            return formation.Shape == FormationShape.Hinge && !FormationHinge.TurnsRound(formation.Swing);
        }

        // Whether a turn that way would take a hinge past either end of the arc it was planned to sweep.
        private static bool AtArcEnd(StandingFormation formation, bool clockwise)
        {
            return SwingsInAnArc(formation)
                   && (clockwise ? formation.SwingAt >= formation.Swing : formation.SwingAt <= 0);
        }
    }
}
