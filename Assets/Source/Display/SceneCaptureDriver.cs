using BalloonParty.Shared.Cadence;
using BalloonParty.Shared.Quality;
using BalloonParty.Shared.SceneLight;
using VContainer.Unity;

namespace BalloonParty.Display
{
    /// <summary>
    ///     Sets what the scene capture and the bounce light take from the game: the graphics quality's resolution and
    ///     refresh, the time of day's shadow strength, and the profiling switch that stops the capture. Late, so they
    ///     have this frame's values when they run.
    /// </summary>
    internal sealed class SceneCaptureDriver : ILateTickable, ICadencedEffect
    {
        private readonly SceneCaptureService _capture;
        private readonly ScreenSpaceLightService _bounceLight;
        private readonly IGraphicsQuality _quality;
        private readonly ISceneLightRuntime _light;

        int ICadencedEffect.BlitWeight => 3;

        internal SceneCaptureDriver(
            SceneCaptureService capture, ScreenSpaceLightService bounceLight, IGraphicsQuality quality,
            ISceneLightRuntime light)
        {
            _capture = capture;
            _bounceLight = bounceLight;
            _quality = quality;
            _light = light;
            Push();
        }

        void ILateTickable.LateTick()
        {
            Push();
        }

        void ICadencedEffect.ApplyPhaseOffset(float offset01)
        {
            _capture.SetRenderPhase(offset01);
        }

        private void Push()
        {
            var tier = _quality.Tier;
            _capture.ResolutionScale = tier.ScreenBufferScale;
            _capture.RefreshScale = tier.RefreshScale;
            _bounceLight.ShadowStrengthScale = _light.ShadowStrengthScale;
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            _capture.Paused = (BalloonParty.Cheats.CheatState.PerfOff & BalloonParty.Cheats.PerfOff.Capture) != 0;
#endif
        }
    }
}
