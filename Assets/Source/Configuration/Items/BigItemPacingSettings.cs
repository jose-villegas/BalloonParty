using System;
using UnityEngine;

namespace BalloonParty.Configuration.Items
{
    [Serializable]
    public class BigItemPacingSettings : IBigItemPacingSettings
    {
        [Tooltip("How far into each of the board's cycles the big items land (a cycle is Beats Per Cycle beats of " +
                 "the unbreakables' clock). 0.5 = half a cycle after the formations change shape.")]
        [SerializeField] [Range(0f, 1f)] private float _cycleShare = 0.5f;

        [Tooltip("How many big items land each cycle; the rest wait for the next one. This is the most the board " +
                 "can gain however many Lucky Find cards are held. 0 = no pacing, they land with their wave.")]
        [SerializeField] [Min(0)] private int _perCycle = 3;

        [Tooltip("How many big items may wait for their turn. One rolled while this many wait is lost, so a long " +
                 "burst doesn't go on landing long after it ended.")]
        [SerializeField] [Min(1)] private int _maxWaiting = 3;

        public float CycleShare => _cycleShare;
        public int PerCycle => _perCycle;
        public int MaxWaiting => Mathf.Max(1, _maxWaiting);
    }
}
