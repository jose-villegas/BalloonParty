using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Grid;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Turns a shape that turns about a centre (<see cref="TurnsOnBeat" />) once about it
    ///     (<see cref="FormationRing" />, <see cref="FormationSpinner" />), or a hinge about its pivot, back and
    ///     forth across its arc (<see cref="FormationHinge" />); slides a slider one slot, back and forth along its
    ///     travel (<see cref="FormationSlider" />); and turns every one of them but the hinges and sliders the other
    ///     way on the board's turn-back beat. Owned by <see cref="UnbreakableFormationService" />.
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
                or FormationShape.SpinningCross or FormationShape.SpinningTube or FormationShape.Propeller
                or FormationShape.Boomerang;
        }

        // The shapes Turn moves on the beat: those that turn, and sliders.
        internal static bool MovesOnBeat(FormationShape shape)
        {
            return TurnsOnBeat(shape) || shape == FormationShape.Slider;
        }

        internal void Turn(StandingFormation formation, Action<IReadOnlyList<SlotMove>> relocate)
        {
            // A member a lance plowed holds its slot until the discharge shatters it, and the formation turns as one.
            if (_stepper.AwaitsDischarge(formation))
            {
                return;
            }

            // A hinge at the end of its arc swings back, and a slider at the end of its travel slides back.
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

            if (SwingsInAnArc(formation))
            {
                formation.SwingAt += formation.Clockwise ? 1 : -1;
            }

            // Each member heads the way it moves, along its own arc round the centre or along the slide. The one a
            // spinner turns about goes nowhere: it is not walking, and keeps the heading it has.
            var members = formation.MemberList;
            for (var i = 0; i < _moves.Count; i++)
            {
                if (_moves[i].Actor is IWriteableFormationMember member && members.Contains(member))
                {
                    member.SetWalking(true);
                    member.SetFormationHeading(_stepper.HeadingBetween(member.SlotIndex.Value, _moves[i].Target));
                }
            }

            relocate(_moves);
        }

        // Turning back has a beat of its own, one for the whole board: every TurnReverseEveryCycles cycles, every
        // formation standing that turns about a centre turns the other way, together. A hinge and a slider go back
        // at the ends of their travel instead, unless the hinge turns all the way round.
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
        // A slider goes along its heading the way a hinge goes clockwise, and back the other.
        private bool TryTurn(StandingFormation formation, bool clockwise)
        {
            return formation.Shape switch
            {
                FormationShape.Ring => FormationRing.TryTurn(
                    _grid, formation.TurnCentre, formation.MemberList, clockwise, _stepper.LoadWall(), _moves),
                FormationShape.Slider => FormationSlider.TrySlide(
                    _grid, formation.MemberList,
                    clockwise ? formation.Heading : HexCoordinates.Opposite(formation.Heading),
                    _stepper.LoadWall(), _moves),
                _ => FormationSpinner.TryTurn(
                    _grid, formation.TurnCentre, formation.MemberList, clockwise, _stepper.LoadWall(), _moves,
                    ReachOf(formation)),
            };
        }

        private static int ReachOf(StandingFormation formation)
        {
            return formation.Shape switch
            {
                FormationShape.Hinge => FormationHinge.Reach,
                FormationShape.SpinningTube => FormationTube.SpinReach,
                _ => FormationSpinner.Reach,
            };
        }

        // A hinge that doesn't turn all the way round, and a slider, go back and forth between the ends of their
        // swing.
        private static bool SwingsInAnArc(StandingFormation formation)
        {
            return (formation.Shape == FormationShape.Hinge && !FormationHinge.TurnsRound(formation.Swing))
                   || formation.Shape == FormationShape.Slider;
        }

        // Whether a turn that way would take a hinge past either end of the arc it was planned to sweep.
        private static bool AtArcEnd(StandingFormation formation, bool clockwise)
        {
            return SwingsInAnArc(formation)
                   && (clockwise ? formation.SwingAt >= formation.Swing : formation.SwingAt <= 0);
        }
    }
}
