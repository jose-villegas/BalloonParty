using System;
using BalloonParty.Audio.Configuration;
using UniRx;
using UnityEngine;

namespace BalloonParty.Audio
{
    /// <summary>
    ///     The player's volumes (Model), read from <see cref="IAudioVolumeStore" /> once and written back on every
    ///     change. A volume never set is full. <see cref="AudioVolumeController" /> lays them on the mixer.
    /// </summary>
    internal sealed class AudioVolumes : IAudioVolumes, IDisposable
    {
        private const float Full = 1f;

        private readonly IAudioVolumeStore _store;
        private readonly ReactiveProperty<float>[] _levels;

        public AudioVolumes(IAudioVolumeStore store)
        {
            _store = store;
            var volumes = (AudioVolume[])Enum.GetValues(typeof(AudioVolume));
            _levels = new ReactiveProperty<float>[volumes.Length];
            foreach (var volume in volumes)
            {
                _levels[(int)volume] = new ReactiveProperty<float>(Mathf.Clamp01(store.Read(volume, Full)));
            }
        }

        public IReadOnlyReactiveProperty<float> Of(AudioVolume volume)
        {
            return _levels[(int)volume];
        }

        public void Set(AudioVolume volume, float level)
        {
            level = Mathf.Clamp01(level);
            _levels[(int)volume].Value = level;
            _store.Write(volume, level);
        }

        public void Save()
        {
            _store.Flush();
        }

        public void Dispose()
        {
            foreach (var level in _levels)
            {
                level.Dispose();
            }
        }
    }
}
