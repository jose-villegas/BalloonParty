using System;
using BalloonParty.Balloon.Formation;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>
    ///     One formation of a <see cref="FormationTemplate" />: a shape and how long it is. A tube's length is the
    ///     length of each of its two lines, so it takes twice that many members; a cross's is that of
    ///     each of its two lines, which share their middle; a slider's is its width, and it takes that times its
    ///     height; a propeller's or a boomerang's is each arm's, and it takes its arms and the member they turn
    ///     about; every other shape takes its length.
    /// </summary>
    [Serializable]
    public struct FormationPart
    {
        // A joined tube bends where it meets the one before it (a straight run is one longer tube), and its two
        // lines leave a gap of two slots at the outer corner: it takes two more members to close it.
        internal const int BendMembers = 2;

        [SerializeField] private FormationShape _shape;

        [Tooltip("Members, or for a tube the length of each of its two lines, or for a cross the length of each " +
                 "of its two lines (odd: they share their middle; a spinning cross 3 or 5), or for a propeller " +
                 "or a boomerang the length of each arm (1 or 2).")]
        [SerializeField] [Min(1)] private int _length;

        [Tooltip("A tube that starts where the tube part before it ends, its lines continuing that one's: the " +
                 "two make one longer tunnel. It bends 60° where they meet, level into slanted or one slant " +
                 "into the other, the bend taking two more members to close its outer corner.")]
        [SerializeField] private bool _joined;

        [Tooltip("A hinge's steps of 60° one way before it swings back as many: 1 to 5. 6 takes it all the way " +
                 "round, and on round, one way. A slider's slots it travels one way before it slides back.")]
        [SerializeField] [Range(1, 6)] private int _swing;

        [Tooltip("A slider's rows, each one step down a diagonal from the one above it.")]
        [SerializeField] [Min(1)] private int _height;

        [Tooltip("A slider that slides up and down a diagonal, rather than left and right along its rows.")]
        [SerializeField] private bool _slidesDiagonally;

        internal FormationShape Shape => _shape;
        internal int Length => _length;
        internal bool Joined => _joined;
        internal int Swing => Mathf.Clamp(_swing, 1, HexCoordinates.Directions);
        internal int Height => Mathf.Max(1, _height);
        internal bool SlidesDiagonally => _slidesDiagonally;

        /// <summary>Whether a later tube part may join it: a tube that stands still.</summary>
        internal bool IsTube => _shape is FormationShape.Tube or FormationShape.SlantedTube;

        /// <summary>Whether it walks, turns or slides while it stands, rather than holding still till the next reshape.</summary>
        internal bool Moves => _shape is FormationShape.Snake or FormationShape.Ring or FormationShape.Spinner
            or FormationShape.Hinge or FormationShape.SpinningCross or FormationShape.SpinningTube
            or FormationShape.Slider or FormationShape.Propeller or FormationShape.Boomerang;
        internal int Members => _shape switch
        {
            FormationShape.Tube or FormationShape.SlantedTube or FormationShape.SpinningTube => _length * 2,
            FormationShape.Cross or FormationShape.SpinningCross => (_length * 2) - 1,
            FormationShape.Slider => _length * Height,
            FormationShape.Propeller => (_length * 3) + 1,
            FormationShape.Boomerang => (_length * 2) + 1,
            _ => _length,
        };

        internal FormationPart(
            FormationShape shape, int length, bool joined = false, int swing = 1, int height = 1,
            bool slidesDiagonally = false)
        {
            _shape = shape;
            _length = length;
            _joined = joined;
            _swing = swing;
            _height = height;
            _slidesDiagonally = slidesDiagonally;
        }
    }
}
