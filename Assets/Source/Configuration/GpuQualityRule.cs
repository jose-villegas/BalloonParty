using System;
using BalloonParty.Shared.Quality;
using UnityEngine;

namespace BalloonParty.Configuration
{
    /// <summary>
    ///     A range of one GPU family's models and the quality they get: "Adreno" 730 to 999 is High. The model is the
    ///     number after the family's name in the GPU's name ("Adreno (TM) 740" is 740, "Mali-G715" under "Mali-G" is 715).
    /// </summary>
    [Serializable]
    internal sealed class GpuQualityRule
    {
        [Tooltip("The start of the family's name as the GPU reports it, matched in any case.")]
        [SerializeField] private string _family;

        [SerializeField] private int _from;
        [SerializeField] private int _to;
        [SerializeField] private GraphicsQuality _quality;

        public string Family => _family;
        public int From => _from;
        public int To => _to;
        public GraphicsQuality Quality => _quality;

        public GpuQualityRule()
        {
        }

        internal GpuQualityRule(string family, int from, int to, GraphicsQuality quality)
        {
            _family = family;
            _from = from;
            _to = to;
            _quality = quality;
        }
    }
}
