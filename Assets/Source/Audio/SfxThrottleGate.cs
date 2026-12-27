using System;

namespace BalloonParty.Audio
{
    internal sealed class SfxThrottleGate
    {
        private readonly Func<float> _clock;
        private readonly float _windowSeconds;
        private readonly int _maxBurst;
        private readonly float[] _cooldownStart;
        private readonly float[] _windowStart;
        private readonly int[] _burstCount;
        private readonly BoardMix _mix = new();

        public SfxThrottleGate(Func<float> clock, float coalesceWindowSeconds, int maxBurstPerWindow)
        {
            _clock = clock;
            _windowSeconds = coalesceWindowSeconds;
            _maxBurst = maxBurstPerWindow;
            _cooldownStart = new float[SoundIds.Count];
            _windowStart = new float[SoundIds.Count];
            _burstCount = new int[SoundIds.Count];
            Reset();
        }

        public bool TryPass(GameSoundId id, float cooldownSeconds, out int burstIndex, out float gain)
        {
            return TryPass(id, cooldownSeconds, out burstIndex, out gain, out _);
        }

        public bool TryPass(GameSoundId id, float cooldownSeconds, out int burstIndex, out float gain,
            out bool materialOnly, bool background = false)
        {
            materialOnly = false;
            gain = 0f;
            var ordinal = (int)id;
            var now = _clock();
            if (background)
            {
                burstIndex = 0;
                gain = _mix.BackgroundGain(id, now, cooldownSeconds, out materialOnly);
                return gain > 0f;
            }

            if (now - _cooldownStart[ordinal] < cooldownSeconds)
            {
                // Once a group has sounded, every arriving shape keeps it open.
                // An arrival masked by a pop can still be followed by the group's first sound.
                if (id == GameSoundId.ScoreChime)
                {
                    _cooldownStart[ordinal] = now;
                }

                burstIndex = 0;
                return false;
            }

            if (now - _windowStart[ordinal] > _windowSeconds)
            {
                _windowStart[ordinal] = now;
                _burstCount[ordinal] = 0;
            }

            if (_burstCount[ordinal] >= _maxBurst)
            {
                burstIndex = 0;
                return false;
            }

            gain = _mix.Gain(id, now, out materialOnly);
            if (gain <= 0f)
            {
                burstIndex = 0;
                return false;
            }

            burstIndex = _burstCount[ordinal]++;
            _cooldownStart[ordinal] = now;
            return true;
        }

        public void Reset()
        {
            _mix.Reset();
            for (var i = 0; i < _cooldownStart.Length; i++)
            {
                _cooldownStart[i] = float.NegativeInfinity;
                _windowStart[i] = float.NegativeInfinity;
                _burstCount[i] = 0;
            }
        }
    }
}
