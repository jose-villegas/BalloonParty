using System;
using BalloonParty.Configuration;
using BalloonParty.Shared.Diagnostics;
using UniRx;

namespace BalloonParty.Shared.Quality
{
    /// <summary>
    ///     The quality the game draws at (Model). The device is read once, at launch, for the quality Auto gives it;
    ///     the player's choice is read from <see cref="IGraphicsQualityStore" /> and written back on every change.
    ///     <see cref="GraphicsQualityController" /> lays the quality on the renderer; each effect reads
    ///     <see cref="Tier" /> when it sizes its buffers and follows <see cref="Current" /> to resize them.
    /// </summary>
    internal sealed class GraphicsQualityModel : IGraphicsQualitySelection, IDisposable
    {
        private const string LogTag = "GraphicsQuality";

        private readonly IGraphicsQualitySettings _settings;
        private readonly IGraphicsQualityStore _store;
        private readonly ReactiveProperty<GraphicsQuality> _current;

        private GraphicsQualityChoice _choice;

        public IReadOnlyReactiveProperty<GraphicsQuality> Current => _current;
        public IGraphicsQualityTier Tier => _settings.TierFor(_current.Value);
        public GraphicsQuality Detected { get; }
        public GraphicsQualityChoice Choice => _choice;

        public GraphicsQualityModel(IGraphicsQualitySettings settings, IGraphicsQualityStore store, DeviceProfile device)
        {
            _settings = settings;
            _store = store;
            Detected = GraphicsQualityDetection.Pick(device, settings);
            _choice = store.Read();
            _current = new ReactiveProperty<GraphicsQuality>(Resolve(_choice));
            Log.Info(LogTag, $"{device}: Auto is {Detected}; drawing at {_current.Value} ({_choice})");
        }

        public void Choose(GraphicsQualityChoice choice)
        {
            _choice = choice;
            _store.Write(choice);
            _current.Value = Resolve(choice);
        }

        public void Save()
        {
            _store.Flush();
        }

        public void Dispose()
        {
            _current.Dispose();
        }

        private GraphicsQuality Resolve(GraphicsQualityChoice choice)
        {
            return choice switch
            {
                GraphicsQualityChoice.Low => GraphicsQuality.Low,
                GraphicsQualityChoice.Medium => GraphicsQuality.Medium,
                GraphicsQualityChoice.High => GraphicsQuality.High,
                _ => Detected
            };
        }
    }
}
