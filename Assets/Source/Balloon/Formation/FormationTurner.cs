using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Grid;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Turns a ring or a spinner once about its centre (<see cref="FormationRing" />,
    ///     <see cref="FormationSpinner" />), and turns every one standing the other way on the board's turn-back
    ///     beat. Owned by <see cref="UnbreakableFormationService" />.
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
            return shape is FormationShape.Ring or FormationShape.Spinner;
        }

        internal void Turn(StandingFormation formation, Action<IReadOnlyList<SlotMove>> relocate)
        {
            // A member a lance plowed holds its slot until the discharge shatters it, and the formation turns as one.
            if (_stepper.AwaitsDischarge(formation))
            {
                return;
            }

            if (!TryTurn(formation, formation.Clockwise))
            {
                // Something it can't pass stands in its way: it turns back, as a snake boxed in does.
                if (!TryTurn(formation, !formation.Clockwise))
                {
                    return;
                }

                formation.Clockwise = !formation.Clockwise;
            }

            // Each member heads along its own arc round the centre. The one a spinner turns about goes nowhere: it
            // is not walking, and keeps the heading it has.
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (FormationSpinner.TryLocate(
                        formation.TurnCentre, members[i].SlotIndex.Value, FormationSpinner.Reach, out var around, out _))
                {
                    members[i].SetWalking(true);
                    members[i].SetFormationHeading(
                        _stepper.DirectionHeading(FormationRing.Tangent(around, formation.Clockwise)));
                }
            }

            relocate(_moves);
        }

        // Turning back has a beat of its own, one for the whole board: every TurnReverseEveryCycles cycles, every
        // ring and every spinner standing turns the other way, together.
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
                if (TurnsOnBeat(formations[i].Shape))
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
                    _grid, formation.TurnCentre, formation.MemberList, clockwise, _stepper.LoadWall(), _moves);
        }
    }
}
