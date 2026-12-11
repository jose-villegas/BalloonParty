using UnityEngine;

namespace BalloonParty.Shared
{
    /// <summary>
    ///     The unscaled clock as a recording sees it. While a recording fixes each frame's length
    ///     (<see cref="Time.captureDeltaTime" />) and takes longer than that to make each frame, game time keeps to the
    ///     recording but <see cref="Time.unscaledTime" /> runs on at real time, so what plays on it would race through
    ///     the recording. Here a recorded frame lasts its fixed length on this clock too; otherwise it is
    ///     <see cref="Time.unscaledTime" />. A frame no one reads the clock on while recording isn't taken off it.
    /// </summary>
    internal static class UnscaledClock
    {
        private static int _frame = -1;

        // How far real time has run ahead of the recorded frames read on this clock.
        private static float _ahead;

        internal static float DeltaTime => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;

        internal static float Now
        {
            get
            {
                if (_frame != Time.frameCount)
                {
                    _frame = Time.frameCount;
                    if (Time.captureDeltaTime > 0f)
                    {
                        _ahead += Time.unscaledDeltaTime - Time.captureDeltaTime;
                    }
                }

                return Time.unscaledTime - _ahead;
            }
        }
    }
}
