using System;
using UnityEngine;

namespace BalloonParty.Configuration
{
    [Serializable]
    internal sealed class GraphicsQualityTierSettings : IGraphicsQualityTier
    {
        [Range(0.5f, 1f)]
        [SerializeField] private float _renderScale = 1f;

        [Tooltip("0 asks for the display's own rate.")]
        [Min(0)]
        [SerializeField] private int _maxFrameRate;

        [Range(0.25f, 1f)]
        [SerializeField] private float _screenBufferScale = 1f;

        [Range(1f, 4f)]
        [SerializeField] private float _refreshScale = 1f;

        [Range(0f, 1f)]
        [SerializeField] private float _speckShare = 1f;

        public float RenderScale => Mathf.Clamp(_renderScale, 0.5f, 1f);
        public int MaxFrameRate => Mathf.Max(0, _maxFrameRate);
        public float ScreenBufferScale => Mathf.Clamp(_screenBufferScale, 0.25f, 1f);
        public float RefreshScale => Mathf.Max(1f, _refreshScale);
        public float SpeckShare => Mathf.Clamp01(_speckShare);

        public GraphicsQualityTierSettings()
        {
        }

        internal GraphicsQualityTierSettings(float renderScale, int maxFrameRate, float screenBufferScale,
            float refreshScale, float speckShare)
        {
            _renderScale = renderScale;
            _maxFrameRate = maxFrameRate;
            _screenBufferScale = screenBufferScale;
            _refreshScale = refreshScale;
            _speckShare = speckShare;
        }
    }
}
