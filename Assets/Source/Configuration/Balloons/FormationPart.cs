using System;
using BalloonParty.Balloon.Formation;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>
    ///     One formation of a <see cref="FormationTemplate" />: a shape and how long it is. A tube's length is the
    ///     length of each of its two lines, so it takes twice that many members; a cross's is that of
    ///     each of its two lines, which share their middle; every other shape takes its length.
    /// </summary>
    [Serializable]
    public struct FormationPart
    {
        // A tube joined to one of the other shape (level and slanted) bends, and its two lines leave a gap of two
        // slots at the outer corner: it takes two more members to close it.
        internal const int BendMembers = 2;

        [SerializeField] private FormationShape _shape;

        [Tooltip("Members, or for a tube the length of each of its two lines, or for a cross the length of each " +
                 "of its two lines (odd: they share their middle; a spinning cross 3 or 5).")]
        [SerializeField] [Min(1)] private int _length;

        [Tooltip("A tube that starts where the tube part before it ends, its lines continuing that one's: the " +
                 "two make one longer tube. A level and a slanted tube bend where they meet, the bend taking " +
                 "two more members to close its outer corner.")]
        [SerializeField] private bool _joined;

        [Tooltip("A hinge's steps of 60° one way before it swings back as many: 1 to 5. 6 takes it all the way " +
                 "round, and on round, one way.")]
        [SerializeField] [Range(1, 6)] private int _swing;

        internal FormationShape Shape => _shape;
        internal int Length => _length;
        internal bool Joined => _joined;
        internal int Swing => Mathf.Clamp(_swing, 1, HexCoordinates.Directions);
        internal bool IsTube => _shape is FormationShape.Tube or FormationShape.SlantedTube;

        /// <summary>Whether it walks or turns while it stands, rather than holding still till the next reshape.</summary>
        internal bool Moves => _shape is FormationShape.Snake or FormationShape.Ring or FormationShape.Spinner
            or FormationShape.Hinge or FormationShape.SpinningCross;
        internal int Members => _shape switch
        {
            FormationShape.Tube or FormationShape.SlantedTube => _length * 2,
            FormationShape.Cross or FormationShape.SpinningCross => (_length * 2) - 1,
            _ => _length,
        };

        internal FormationPart(FormationShape shape, int length, bool joined = false, int swing = 1)
        {
            _shape = shape;
            _length = length;
            _joined = joined;
            _swing = swing;
        }
    }
}
