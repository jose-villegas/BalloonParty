using BalloonParty.Configuration;
using BalloonParty.Shared.Cadence;
using BalloonParty.Shared.Quality;
using BalloonParty.Shared.SceneLight;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Display
{
    /// <summary>
    ///     Runs the light field for the game. It covers the camera's view at rest rather than its live size, which the
    ///     level-up cinematic zooms: following that would build the field again on every frame of it. A lower graphics
    ///     quality waits longer between its renders.
    /// </summary>
    internal sealed class SceneLightFieldDriver : ITickable, ICadencedEffect
    {
        private readonly SceneLightFieldService _field;
        private readonly IGameDisplayConfiguration _display;
        private readonly IGraphicsQuality _quality;

        int ICadencedEffect.BlitWeight => 2;

        internal SceneLightFieldDriver(
            SceneLightFieldService field, IGameDisplayConfiguration display, IGraphicsQuality quality)
        {
            _field = field;
            _display = display;
            _quality = quality;
            _field.RefreshScale = _quality.Tier.RefreshScale;
        }

        void ITickable.Tick()
        {
            _field.RefreshScale = _quality.Tier.RefreshScale;
            _field.Tick(_display.ViewSize(), Time.deltaTime, Time.unscaledDeltaTime);
        }

        void ICadencedEffect.ApplyPhaseOffset(float offset01)
        {
            _field.SetRenderPhase(offset01);
        }
    }
}
