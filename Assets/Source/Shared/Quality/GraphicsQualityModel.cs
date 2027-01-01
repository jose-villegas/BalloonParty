using System;
using BalloonParty.Configuration;
using BalloonParty.Shared.Diagnostics;
using UniRx;

namespace BalloonParty.Shared.Quality
{
    /// <summary>
    ///     The quality the game draws at (Model). The device is read once, at launch, for the quality Auto gives it,
    ///     kept under any ceiling <see cref="GraphicsQualityWatcher" /> has found in play; the player's choice is read from <see cref="IGraphicsQualityStore" /> and written back on every change.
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
        private GraphicsQuality _detected;
        private bool _stepOnTrial;

        public IReadOnlyReactiveProperty<GraphicsQuality> Current => _current;
        public IGraphicsQualityTier Tier => _settings.TierFor(_current.Value);
        public GraphicsQuality Detected => _detected;
        public GraphicsQualityChoice Choice => _choice;

        public GraphicsQualityModel(IGraphicsQualitySettings settings, IGraphicsQualityStore store, DeviceProfile device)
        {
            _settings = settings;
            _store = store;
            var picked = GraphicsQualityDetection.Pick(device, settings);
            var ceiling = store.ReadAutoCeiling();
            _detected = ceiling.HasValue && ceiling.Value < picked ? ceiling.Value : picked;
            _choice = store.Read();
            _current = new ReactiveProperty<GraphicsQuality>(Resolve(_choice));
            Log.Info(LogTag, $"{device}: picked {picked}, ceiling {ceiling?.ToString() ?? "none"}, so Auto is " +
                             $"{_detected}; drawing at {_current.Value} ({_choice})");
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

        public bool StepDownAuto()
        {
            if (_choice != GraphicsQualityChoice.Auto || _detected == GraphicsQuality.Low)
            {
                return false;
            }

            var from = _detected;
            _detected = from - 1;
            _stepOnTrial = true;
            _current.Value = _detected;
            Log.Warn(LogTag, $"Auto stepped down from {from} to {_detected}, on trial: play was too slow to hold it");
            return true;
        }

        public void KeepAutoStep()
        {
            if (!_stepOnTrial)
            {
                return;
            }

            _stepOnTrial = false;

            // Flushed now: a phone this slow is the one most likely to be killed before the menu next saves.
            _store.WriteAutoCeiling(_detected);
            _store.Flush();
            Log.Warn(LogTag, $"Auto keeps {_detected}: play got faster");
        }

        public void UndoAutoStep()
        {
            if (!_stepOnTrial)
            {
                return;
            }

            _stepOnTrial = false;
            _detected += 1;
            _current.Value = Resolve(_choice);
            Log.Warn(LogTag, $"Auto is back at {_detected}: the lower quality was no faster");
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
