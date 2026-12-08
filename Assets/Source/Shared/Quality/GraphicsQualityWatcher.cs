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
    ///     background), are left out, and so is the time after play starts while it settles. The step is kept on the
    ///     device and is never taken back on its own; the player can still pick any quality.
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
        private int _slowWindows;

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
            if (!inPlay || _quality.Choice != GraphicsQualityChoice.Auto)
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
            if (deltaTime > SlowFrameSeconds(targetFps))
            {
                _slowTime += deltaTime;
            }

            if (_windowTime < _settings.WindowSeconds)
            {
                return;
            }

            _slowWindows = _slowTime >= _windowTime * _settings.SlowTimeShare ? _slowWindows + 1 : 0;
            _windowTime = 0f;
            _slowTime = 0f;
            if (_slowWindows < _settings.SlowWindowsToStep)
            {
                return;
            }

            _slowWindows = 0;
            if (_quality.StepDownAuto())
            {
                Resettle();
            }
        }

        // A frame past the floor's length is slow at any target; under a target below the floor (a pinned run), only
        // one that misses it by the factor is.
        internal float SlowFrameSeconds(int targetFps)
        {
            var floorFps = Mathf.Max(1, _settings.SlowBelowFps);
            return targetFps > 0 && targetFps < floorFps ? _settings.MissedTargetFactor / targetFps : 1f / floorFps;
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
            _windowTime = 0f;
            _slowTime = 0f;
        }
    }
}
