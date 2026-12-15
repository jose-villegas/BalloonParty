using UnityEngine;

namespace BalloonParty.Shared
{
    /// <summary>
    ///     The unscaled clock the game's ceremonies run on: real time, whatever slow motion is on, except that it
    ///     stands still while the settings menu is open (<see cref="Hold" />), so a level-up, its camera and a card
    ///     reveal wait for the player to come back. A recording sees it too: while one fixes each frame's length
    ///     (<see cref="Time.captureDeltaTime" />) and takes longer than that to make each frame, game time keeps to the
    ///     recording but <see cref="Time.unscaledTime" /> runs on at real time, so what plays on it would race through
    ///     the recording. Here a recorded frame lasts its fixed length on this clock too; otherwise it is
    ///     <see cref="Time.unscaledTime" />. A frame no one reads the clock on while recording isn't taken off it.
    /// </summary>
    internal static class UnscaledClock
    {
        private static int _frame = -1;

        // How far real time has run ahead of this clock, through the recorded frames read on it and the holds.
        private static float _ahead;
        private static bool _held;
        private static float _heldAt;

        internal static float DeltaTime
        {
            get
            {
                if (_held)
                {
                    return 0f;
                }

                return Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            }
        }

        internal static float Now
        {
            get
            {
                if (_held)
                {
                    return _heldAt;
                }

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

        /// <summary>Stops the clock, or lets it run on from where it stopped. Only the time-scale service calls it.</summary>
        internal static void Hold(bool held)
        {
            if (held == _held)
            {
                return;
            }

            if (held)
            {
                _heldAt = Now;
            }
            else
            {
                _ahead = Time.unscaledTime - _heldAt;
                _frame = Time.frameCount;
            }

            _held = held;
        }
    }
}
