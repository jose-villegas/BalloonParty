using System;
using Shared.Haptics;
using UniRx;
using UnityEngine;
using VContainer;
using DeviceHaptics = Shared.Haptics.Haptics;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     The device's haptics at the player's vibration strength (Model), read from <see cref="IVibrationStore" />
    ///     once and written back on every change. A strength never set is full.
    /// </summary>
    internal sealed class GameHaptics : IVibrationSetting, IHapticPlayer, IDisposable
    {
        private const float Full = 1f;

        private readonly IVibrationStore _store;
        private readonly IHapticsSettings _settings;
        private readonly DeviceHaptics _haptics;
        private readonly Func<double> _clock;
        private readonly ReactiveProperty<float> _level;

        private double _lastPreview = double.NegativeInfinity;
        private double _lastContact = double.NegativeInfinity;

        public IReadOnlyReactiveProperty<float> Level => _level;

        public bool Supported => _haptics.Supported;

        [Inject]
        public GameHaptics(IVibrationStore store, IHapticsSettings settings)
            : this(store, settings, new DeviceHaptics(), () => Time.realtimeSinceStartupAsDouble)
        {
        }

        /// <param name="clock">Real seconds, which keep running while the game is paused under the menu.</param>
        internal GameHaptics(IVibrationStore store, IHapticsSettings settings, DeviceHaptics haptics,
            Func<double> clock)
        {
            _store = store;
            _settings = settings;
            _haptics = haptics;
            _clock = clock;
            _level = new ReactiveProperty<float>(Mathf.Clamp01(store.Read(Full)));
            _haptics.Intensity = _level.Value;
        }

        public void Set(float level)
        {
            level = Mathf.Clamp01(level);
            _level.Value = level;
            _haptics.Intensity = level;
            _store.Write(level);
        }

        public void Preview()
        {
            var now = _clock();
            if (now - _lastPreview < _settings.PreviewIntervalSeconds)
            {
                return;
            }

            _lastPreview = now;
            _haptics.Play(_settings.Preview);
        }

        public void Notch()
        {
            _haptics.Play(_settings.SliderNotch);
        }

        public void Save()
        {
            _store.Flush();
        }

        public void Play(in HapticPulse pulse)
        {
            var now = _clock();
            if (pulse.Strength < 0.5f && now - _lastContact < _settings.ContactIntervalSeconds)
            {
                return;
            }

            if (_haptics.Play(pulse))
            {
                _lastContact = now;
            }
        }

        public void Dispose()
        {
            _level.Dispose();
        }
    }
}
