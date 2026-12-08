using System;
using BalloonParty.Shared.Diagnostics;
using UniRx;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace BalloonParty.Shared.Quality
{
    /// <summary>
    ///     Lays the graphics quality on the renderer as it changes: the pipeline's render scale and the frame-rate
    ///     cap. The effects that size or pace themselves by the quality read <see cref="IGraphicsQuality.Tier" />
    ///     themselves. On leaving, the render scale goes back to the asset's own, which in the Editor is a file on disk.
    /// </summary>
    internal sealed class GraphicsQualityController : IStartable, IDisposable
    {
        private readonly IGraphicsQuality _quality;
        private readonly CompositeDisposable _subscriptions = new();

        // The asset's own render scale, read the first time this runs in the app's life: in the Editor the asset
        // outlives a Play session, so a session that ended without Dispose would otherwise have its scaled value
        // read back as the authored one, and the next session scale it again.
        private static float _authoredScale = -1f;

        private UniversalRenderPipelineAsset _pipeline;

        public GraphicsQualityController(IGraphicsQuality quality)
        {
            _quality = quality;
        }

        public void Start()
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline != null && _authoredScale < 0f)
            {
                _authoredScale = _pipeline.renderScale;
            }

            _quality.Current.Subscribe(_ => Apply()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            if (_pipeline != null && _authoredScale >= 0f)
            {
                _pipeline.renderScale = _authoredScale;
            }

            FrameRateSettings.Cap(0);
        }

        private void Apply()
        {
            var tier = _quality.Tier;
            if (_pipeline != null && _authoredScale >= 0f)
            {
                _pipeline.renderScale = _authoredScale * tier.RenderScale;
            }

            FrameRateSettings.Cap(tier.MaxFrameRate);
        }
    }
}
