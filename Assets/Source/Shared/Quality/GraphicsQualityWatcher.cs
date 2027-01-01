using BalloonParty.Configuration;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Pause;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Shared.Quality
{
    /// <summary>
    ///     Steps Auto down a quality when the phone can't hold the one it was given (Controller). The launch-time pick
    ///     reads only the GPU's name, the memory and the graphics API, so a phone the rules rate too high, or one that
    ///     runs hot, would otherwise keep it. Only play counts: frames in a pause, a cinematic or another screen, and
    ///     hitches past <see cref="IGraphicsQualityWatchSettings.HitchSeconds" /> (a load, a return from the
    ///     background), are left out, and so is the time after play starts while it settles. A step is a trial: unless
    ///     it makes play faster by <see cref="IGraphicsQualityWatchSettings.MinStepGain" />, quality isn't what was slow
    ///     (a frame-rate cap, a wait, the CPU), so it is taken back and no other is tried until the next launch. One that
    ///     helps is kept on the device until the game is updated; the player can still pick any quality.
    /// </summary>
    /// <remarks>
    ///     Off on anything but a phone or tablet, as Auto's pick is: the Editor would otherwise lower its own Auto
    ///     under the profiler. Frames are fed in through <see cref="Advance" />, so tests drive it without
    ///     <c>Time</c>.
    /// </remarks>
    internal sealed class GraphicsQualityWatcher : ITickable
    {
        private readonly IGraphicsQualitySelection _quality;
        private readonly IGraphicsQualityWatchSettings _settings;
        private readonly INavigation _navigation;
        private readonly PauseService _pause;
        private readonly ICinematicState _cinematic;
        private readonly bool _enabled;

        private float _settle;
        private float _windowTime;
        private float _slowTime;
        private int _windowFrames;
        private int _slowWindows;

        // The play the slow windows in a row are made of, for their mean frame.
        private float _streakTime;
        private int _streakFrames;

        // The step on trial: the mean frame it has to beat, and the play seen since.
        private bool _onTrial;
        private bool _gaveUp;
        private float _frameBefore;
        private float _trialTime;
        private int _trialFrames;
        private int _trialWindows;

        public GraphicsQualityWatcher(
            IGraphicsQualitySelection quality,
            IGraphicsQualityWatchSettings settings,
            DeviceProfile device,
            INavigation navigation,
            PauseService pause,
            ICinematicState cinematic)
        {
            _quality = quality;
            _settings = settings;
            _navigation = navigation;
            _pause = pause;
            _cinematic = cinematic;
            _enabled = device.IsMobile;
            _settle = settings.SettleSeconds;
        }

        void ITickable.Tick()
        {
            if (_enabled)
            {
                Advance(Time.unscaledDeltaTime, Application.targetFrameRate, InPlay());
            }
        }

        /// <param name="targetFps">The frame rate the game asks for; 0 or less for none.</param>
        internal void Advance(float deltaTime, int targetFps, bool inPlay)
        {
            if (_onTrial && _quality.Choice != GraphicsQualityChoice.Auto)
            {
                // The player picked a quality before the trial was over, so Auto never learns whether it helped.
                _onTrial = false;
                _quality.UndoAutoStep();
            }

            if (_gaveUp || !inPlay || _quality.Choice != GraphicsQualityChoice.Auto)
            {
                // The streak of slow windows survives a pause or a cinematic; the window under way doesn't.
                Resettle();
                return;
            }

            if (_settle > 0f)
            {
                _settle -= deltaTime;
                return;
            }

            if (deltaTime > _settings.HitchSeconds)
            {
                return;
            }

            _windowTime += deltaTime;
            _windowFrames++;
            if (deltaTime > SlowFrameSeconds(targetFps))
            {
                _slowTime += deltaTime;
            }

            if (_windowTime < _settings.WindowSeconds)
            {
                return;
            }

            CloseWindow();
            if (_onTrial && !EndTrial())
            {
                return;
            }

            if (_slowWindows >= _settings.SlowWindowsToStep)
            {
                StepDown();
            }
        }

        // A frame past the floor's length is slow at any target; under a target below the floor (a pinned run), only
        // one that misses it by the factor is.
        internal float SlowFrameSeconds(int targetFps)
        {
            var floorFps = Mathf.Max(1, _settings.SlowBelowFps);
            return targetFps > 0 && targetFps < floorFps ? _settings.MissedTargetFactor / targetFps : 1f / floorFps;
        }

        private void CloseWindow()
        {
            if (_slowTime >= _windowTime * _settings.SlowTimeShare)
            {
                _slowWindows++;
                _streakTime += _windowTime;
                _streakFrames += _windowFrames;
            }
            else
            {
                ClearStreak();
            }

            if (_onTrial)
            {
                _trialWindows++;
                _trialTime += _windowTime;
                _trialFrames += _windowFrames;
            }

            ClearWindow();
        }

        private void StepDown()
        {
            _frameBefore = _streakTime / _streakFrames;
            ClearStreak();
            if (!_quality.StepDownAuto())
            {
                return;
            }

            _onTrial = true;
            _trialTime = 0f;
            _trialFrames = 0;
            _trialWindows = 0;
            Resettle();
        }

        // Judged over as much play as a step takes, so a quiet moment can't pass for a gain. True when the step was
        // kept: play that is still slow under it is a streak of its own, and may step again.
        private bool EndTrial()
        {
            if (_trialWindows < _settings.SlowWindowsToStep)
            {
                return false;
            }

            _onTrial = false;
            if (_trialTime / _trialFrames <= _frameBefore * (1f - _settings.MinStepGain))
            {
                _quality.KeepAutoStep();
                return true;
            }

            _gaveUp = true;
            ClearStreak();
            _quality.UndoAutoStep();
            return false;
        }

        private bool InPlay()
        {
            return _navigation.Current.Value == NavigationState.Game
                   && !_pause.IsAnyPaused.Value
                   && !_cinematic.IsPlaying;
        }

        private void Resettle()
        {
            _settle = _settings.SettleSeconds;
            ClearWindow();
        }

        private void ClearWindow()
        {
            _windowTime = 0f;
            _slowTime = 0f;
            _windowFrames = 0;
        }

        private void ClearStreak()
        {
            _slowWindows = 0;
            _streakTime = 0f;
            _streakFrames = 0;
        }
    }
}
