using System;
using BalloonParty.Balloon.Formation;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>
    ///     One formation of a <see cref="FormationTemplate" />: a shape and how long it is. A tube's length is the
    ///     length of each of its two lines, so it takes twice that many members; every other shape takes its length.
    /// </summary>
    [Serializable]
    public struct FormationPart
    {
        [SerializeField] private FormationShape _shape;

        [Tooltip("Members, or for a tube the length of each of its two lines, or for a cross the length of each " +
                 "of its two diagonals (odd: they share their middle).")]
        [SerializeField] [Min(1)] private int _length;

        [Tooltip("A tube that starts where the tube part before it ends, its lines continuing that one's: the " +
                 "two make one longer tube, bending where a level one meets a slanted one.")]
        [SerializeField] private bool _joined;

        internal FormationShape Shape => _shape;
        internal int Length => _length;
        internal bool Joined => _joined;
        internal bool IsTube => _shape is FormationShape.Tube or FormationShape.SlantedTube;
        internal int Members => _shape switch
        {
            FormationShape.Tube or FormationShape.SlantedTube => _length * 2,
            FormationShape.Cross => (_length * 2) - 1,
            _ => _length,
        };

        internal FormationPart(FormationShape shape, int length, bool joined = false)
        {
            _shape = shape;
            _length = length;
            _joined = joined;
        }
    }
}
