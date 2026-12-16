using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Effects;
using BalloonParty.Shared.Diagnostics;
using UnityEngine;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>
    ///     Owns the scene-light FIELD — a small screen/world-space RT (the disturbance-field
    ///     architecture applied to light, see @ref plan_lighting "Milestone 3"). The field is purely
    ///     LOCAL: it carries only what registered lights stamp (R = local boost, GB = local direction
    ///     weight, A = tag). The ambient (direction/colour/intensity) is owned and pushed by
    ///     <see cref="TimeOfDayService"/>; consumers combine that local + ambient in-shader. A render runs a
    ///     three-pass ping-pong pipeline: <b>fill</b> to the empty rest state, <b>accumulate</b> every
    ///     registered light's cone into R (tagging A), then <b>gradient</b> to write the local direction
    ///     into GB.
    ///
    ///     Lights are STATE, not events: a caller <see cref="RegisterLight"/>s a <see cref="Light"/> to
    ///     turn it on and disposes the registration to turn it off. The service re-renders only when a light
    ///     changed (<see cref="Light.Version" />) AND a frame-interval cadence cap (see
    ///     <see cref="ISceneLightFieldSettings.FieldFrameInterval"/>) has elapsed — an idle scene costs
    ///     nothing, a moving light can't force the pipeline past its authored cadence regardless of display
    ///     refresh rate, and ambient tweaks never re-render it (consumers read those from the globals live).
    ///     Past the cadence gate, a texel-quantized batch comparison further absorbs any write too small
    ///     for the RT to resolve (sub-texel drift, a converged fade tail) — so "changed" means changed by
    ///     more than the field's own resolution, not merely written.
    /// </summary>
    internal class SceneLightFieldService : IDisposable
    {
        // The accumulate shader's MAX_STAMPS: the compile-time size of its stamp arrays, so the batch
        // arrays here match it and the configured MaxLights is clamped to it (raising the runtime cap past
        // this needs the shader edited too). Density/cap/ceiling are tuned via ISceneLightFieldSettings.
        private const int ShaderStampCapacity = 32;

        private static readonly int BoundsMinId = Shader.PropertyToID("_SceneLightFieldBoundsMin");
        private static readonly int BoundsSizeId = Shader.PropertyToID("_SceneLightFieldBoundsSize");
        private static readonly int TexelSizeId = Shader.PropertyToID("_SceneLightTexelSize");
        private static readonly int FieldOnId = Shader.PropertyToID("_SceneLightFieldOn");
        private static readonly int MaxBoostId = Shader.PropertyToID("_MaxBoost");
        private static readonly int DirectionResponseId = Shader.PropertyToID("_DirectionResponse");
        private static readonly int StampAspectId = Shader.PropertyToID("_StampAspect");
        private static readonly int StampCountId = Shader.PropertyToID("_StampCount");
        private static readonly int StampCentersId = Shader.PropertyToID("_StampCenters");
        private static readonly int StampRadiiId = Shader.PropertyToID("_StampRadii");
        private static readonly int StampEndRadiiId = Shader.PropertyToID("_StampEndRadii");
        private static readonly int StampMagnitudesId = Shader.PropertyToID("_StampMagnitudes");
        private static readonly int StampFalloffsId = Shader.PropertyToID("_StampFalloffs");
        private static readonly int StampColorsId = Shader.PropertyToID("_StampColors");
        private static readonly int StampTagsId = Shader.PropertyToID("_StampTags");

        private readonly ISceneLightFieldSettings _settings;
        private readonly SceneLightFieldResources _resources = new();
        private readonly List<Registration> _lights = new();
        private readonly Vector4[] _batchCenters = new Vector4[ShaderStampCapacity];
        private readonly float[] _batchRadii = new float[ShaderStampCapacity];
        private readonly float[] _batchEndRadii = new float[ShaderStampCapacity];
        private readonly float[] _batchMagnitudes = new float[ShaderStampCapacity];
        private readonly float[] _batchFalloffs = new float[ShaderStampCapacity];
        private readonly Vector4[] _batchColors = new Vector4[ShaderStampCapacity];
        private readonly float[] _batchTags = new float[ShaderStampCapacity];

        // The batch actually last sent to the GPU, kept to compare against the freshly built one — see
        // BatchUnchanged. Mirrors the _batch* set shape/order so the two stay easy to read side by side.
        private readonly Vector4[] _renderedCenters = new Vector4[ShaderStampCapacity];
        private readonly float[] _renderedRadii = new float[ShaderStampCapacity];
        private readonly float[] _renderedEndRadii = new float[ShaderStampCapacity];
        private readonly float[] _renderedMagnitudes = new float[ShaderStampCapacity];
        private readonly float[] _renderedFalloffs = new float[ShaderStampCapacity];
        private readonly Vector4[] _renderedColors = new Vector4[ShaderStampCapacity];
        private readonly float[] _renderedTags = new float[ShaderStampCapacity];

        private LightFieldArea _area;
        private int _maxLights;
        private float _stampAspect = 1f;
        private float _epsilonX;
        private float _epsilonY;
        private float _epsilonRadius;
        private bool _dirty = true;
        private bool _warnedOverflow;
        private bool _fieldOn;
        private float _renderAccumulator;

        // -1 forces the first comparison in Tick to fail, so nothing can skip before a real render has
        // ever populated the _rendered* arrays.
        private int _renderedCount = -1;

        internal RenderTexture FieldTexture => _resources.FieldTexture;

        /// <summary>How many times longer than its settings say the field waits between renders, for a device that
        /// can't afford them as often.</summary>
        internal float RefreshScale { get; set; } = 1f;

        internal SceneLightFieldService(ISceneLightFieldSettings settings)
        {
            _settings = settings;
        }

        void IDisposable.Dispose()
        {
            Shader.SetGlobalFloat(FieldOnId, 0f);
            _fieldOn = false;
            ClearLights();
            _resources.Dispose();
        }

        /// <summary>Puts the field <paramref name="share" /> (0 to 1) of the way to its next render, so effects that
        /// render on a timer can be spread over different frames.</summary>
        internal void SetRenderPhase(float share)
        {
            _renderAccumulator = share * RenderInterval();
        }

        /// <summary>Call once a frame: ends the flashes that are over and draws the field if a light has changed.</summary>
        /// <param name="viewSize">The world size the field covers, centred on the origin; another one than last time
        /// builds it again.</param>
        // Re-renders the field's pipeline only when a registered light changed AND the cadence cap (see
        // FieldFrameInterval) allows it — a fast-moving light would otherwise dirty the field every frame,
        // running the pipeline at the display's full refresh rate for identical visuals. An idle scene
        // skips the pipeline entirely; the RT keeps its last (still-correct) contents. Past that gate, the
        // freshly built batch is also compared against the one last sent to the GPU (BatchUnchanged) — a
        // write the RT's texel resolution can't distinguish (sub-texel drift, a converged fade tail) is
        // absorbed rather than paying for a visually identical re-render.
        internal void Tick(Vector2 viewSize, float deltaTime, float unscaledDeltaTime)
        {
            EndFlashes(deltaTime);

            if (_area == null || _area.Size != viewSize)
            {
                Cover(viewSize);
            }

            // FieldFrameInterval is authored as "every N frames at 60 fps"; reinterpreted here as seconds
            // so the field's re-render cost doesn't scale with display refresh — a 120 Hz panel would
            // otherwise double it. Unscaled time on purpose: the dirty gate already makes a frozen scene
            // free, and lights animating during the level-up freeze keep working. Clamped to at most one
            // interval so idle time can't bank multiple instant re-renders.
            var interval = RenderInterval();
            _renderAccumulator = Mathf.Min(_renderAccumulator + unscaledDeltaTime, interval);

            if (!_resources.IsReady || (_fieldOn && (_renderAccumulator < interval || !HasChanged())))
            {
                return;
            }

            var count = BuildBatch();

            // The batch changed by less than the field can resolve (sub-texel drift, a converged fade
            // tail, an equal-within-a-texel rewrite) — skip the pipeline until something changes again. Don't touch
            // the accumulator here — an absorbed write isn't a render, so a real change arriving next tick
            // should still be judged against the same cadence boundary, not one this skip already spent.
            if (count == _renderedCount && BatchUnchanged(count))
            {
                MarkDrawn();
                return;
            }

            RunAccumulate(count);
            PushGradientParams();
            _resources.Gradient();
            MarkDrawn();

            // Subtract, don't reset: a render can fire below the interval (the ungated bootstrap render),
            // and a plain reset would delay the next one.
            _renderAccumulator = Mathf.Max(0f, _renderAccumulator - interval);

            // Remember what was actually sent to the GPU so the next tick's batch can be compared against
            // it. The stale tail beyond count is never read back — count is compared first.
            Array.Copy(_batchCenters, _renderedCenters, count);
            Array.Copy(_batchRadii, _renderedRadii, count);
            Array.Copy(_batchEndRadii, _renderedEndRadii, count);
            Array.Copy(_batchMagnitudes, _renderedMagnitudes, count);
            Array.Copy(_batchFalloffs, _renderedFalloffs, count);
            Array.Copy(_batchColors, _renderedColors, count);
            Array.Copy(_batchTags, _renderedTags, count);
            _renderedCount = count;

            // The on-flag is static once the field is live; set it after the first full pipeline render.
            if (!_fieldOn)
            {
                Shader.SetGlobalFloat(FieldOnId, 1f);
                _fieldOn = true;
            }
        }

        /// <summary>Turns <paramref name="light"/> on: the field composites it every render until the returned
        /// registration is disposed. Setting the light's properties (position, intensity, …) draws the field
        /// again — the caller owns the light's whole on/off/animate lifecycle.</summary>
        internal IDisposable RegisterLight(Light light)
        {
            _lights.Add(new Registration(light));
            return new LightRegistrationHandle(this, light);
        }

        /// <summary>Fire-and-forget one-shot flash of a point light — see <see cref="Flash(Light,float)"/>.
        /// Without a tint it flashes in the main light's colour.</summary>
        internal void Flash(Vector3 position, float radius, float intensity, float seconds, LightTint tint = default)
        {
            Flash(new Light(position, radius, intensity, tint), seconds);
        }

        /// <summary>Turns <paramref name="light"/> (a point or a beam) on for <paramref name="seconds"/> of game time,
        /// with nothing to keep or dispose: for an emitter (a pooled balloon, an item whose effect outlives it) that is
        /// gone before the flash ends. Zero seconds or fewer does nothing.</summary>
        internal void Flash(Light light, float seconds)
        {
            if (seconds > 0f)
            {
                _lights.Add(new Registration(light, seconds));
            }
        }

        /// <summary>Turns every registered light off at once (each registration's own dispose still works).</summary>
        internal void ClearLights()
        {
            _lights.Clear();
            _dirty = true;
        }

        private void Unregister(Light light)
        {
            for (var i = _lights.Count - 1; i >= 0; i--)
            {
                if (_lights[i].Light != light)
                {
                    continue;
                }

                _lights.RemoveAt(i);
                _dirty = true;
                return;
            }
        }

        // Last to first, so removing one leaves the rest to come where they are.
        private void EndFlashes(float deltaTime)
        {
            for (var i = _lights.Count - 1; i >= 0; i--)
            {
                if (_lights[i].HasEnded(deltaTime))
                {
                    _lights.RemoveAt(i);
                    _dirty = true;
                }
            }
        }

        private float RenderInterval()
        {
            return _settings.FieldFrameInterval / 60f * RefreshScale;
        }

        // A light turned on or off, or one that has changed since the last render.
        private bool HasChanged()
        {
            if (_dirty)
            {
                return true;
            }

            foreach (var registration in _lights)
            {
                if (registration.HasChanged)
                {
                    return true;
                }
            }

            return false;
        }

        private void MarkDrawn()
        {
            _dirty = false;
            foreach (var registration in _lights)
            {
                registration.MarkDrawn();
            }
        }

        private int BuildBatch()
        {
            var count = 0;

            foreach (var registration in _lights)
            {
                if (count >= _maxLights)
                {
                    WarnOverflowOnce();
                    break;
                }

                var light = registration.Light;
                // A stamp is a capsule: xy = start UV, zw = end UV. Point light ⇒ end == start.
                var startUV = _area.WorldToUV(light.Position);
                var endUV = _area.WorldToUV(light.EndPosition);
                _batchCenters[count] = new Vector4(startUV.x, startUV.y, endUV.x, endUV.y);
                _batchRadii[count] = _area.LengthToUV(light.Radius);
                _batchEndRadii[count] = _area.LengthToUV(light.EndRadius);
                _batchMagnitudes[count] = light.Intensity;
                _batchFalloffs[count] = light.FalloffPower;
                _batchColors[count] = light.Tint.Color;
                // As the shaders read it: 0 for none, so the 16 tags are 1/16 to 1.
                _batchTags[count] = (light.Tint.Tag + 1) / (float)LightTint.TagCount;
                count++;
            }

            return count;
        }

        // Compares the freshly built batch against the one last sent to the GPU, tolerant of deltas the
        // field's own texel resolution can't resolve — see the field-level epsilons computed in Start.
        // Plain loop, no LINQ/allocation: this runs every tick the cadence gate passes.
        private bool BatchUnchanged(int count)
        {
            const float valueEpsilon = 1e-3f;

            for (var i = 0; i < count; i++)
            {
                var center = _batchCenters[i];
                var renderedCenter = _renderedCenters[i];
                if (Mathf.Abs(center.x - renderedCenter.x) >= _epsilonX ||
                    Mathf.Abs(center.z - renderedCenter.z) >= _epsilonX ||
                    Mathf.Abs(center.y - renderedCenter.y) >= _epsilonY ||
                    Mathf.Abs(center.w - renderedCenter.w) >= _epsilonY)
                {
                    return false;
                }

                if (Mathf.Abs(_batchRadii[i] - _renderedRadii[i]) >= _epsilonRadius ||
                    Mathf.Abs(_batchEndRadii[i] - _renderedEndRadii[i]) >= _epsilonRadius)
                {
                    return false;
                }

                if (Mathf.Abs(_batchMagnitudes[i] - _renderedMagnitudes[i]) >= valueEpsilon ||
                    Mathf.Abs(_batchFalloffs[i] - _renderedFalloffs[i]) >= valueEpsilon)
                {
                    return false;
                }

                // A tag is one or another, with nothing between, so any difference counts.
                if (_batchColors[i] != _renderedColors[i] || _batchTags[i] != _renderedTags[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void RunAccumulate(int count)
        {
            var material = _resources.AccumulateMaterial;
            material.SetInt(StampCountId, count);

            if (count > 0)
            {
                material.SetVectorArray(StampCentersId, _batchCenters);
                material.SetFloatArray(StampRadiiId, _batchRadii);
                material.SetFloatArray(StampEndRadiiId, _batchEndRadii);
                material.SetFloatArray(StampMagnitudesId, _batchMagnitudes);
                material.SetFloatArray(StampFalloffsId, _batchFalloffs);
                material.SetVectorArray(StampColorsId, _batchColors);
                material.SetFloatArray(StampTagsId, _batchTags);
                material.SetFloat(MaxBoostId, _settings.AccumulationCeiling);
                material.SetFloat(StampAspectId, _stampAspect);
            }

            _resources.BlitAndSwap(material);
            _resources.BlitColor();
        }

        // How strongly local brightness bends the direction toward a light (see the gradient shader);
        // pushed each render so it's live-tunable.
        private void PushGradientParams()
        {
            _resources.GradientMaterial.SetFloat(DirectionResponseId, _settings.DirectionResponse);
        }

        private void WarnOverflowOnce()
        {
            if (_warnedOverflow)
            {
                return;
            }

            Log.Warn("SceneLightField", $"more than {_maxLights} lights registered — the extras " +
                             "are dropped this render. Raise MaxLights in the settings (up to the shader's " +
                             $"{ShaderStampCapacity}) if this is real.");
            _warnedOverflow = true;
        }

        private void Cover(Vector2 viewSize)
        {
            var isFirst = _area == null;
            _area = new LightFieldArea(viewSize, _settings.TexelsPerUnit);
            if (isFirst)
            {
                _maxLights = Mathf.Clamp(_settings.MaxLights, 1, ShaderStampCapacity);
                _resources.Initialize(
                    _area.Width, _area.Height, _settings.ColorDownscale,
                    _settings.FillShader, _settings.AccumulateShader, _settings.GradientShader);
            }
            else
            {
                _resources.Resize(_area.Width, _area.Height, _settings.ColorDownscale);
            }

            // UV space is normalised per-axis over a non-square field, so the accumulate shader corrects
            // the vertical delta by this ratio to keep a radius circular in world space.
            _stampAspect = _area.Size.y / _area.Size.x;

            // Half a texel per axis: a stamp delta below this can't move the rendered RT, so
            // BatchUnchanged treats it as unchanged rather than paying for an invisible re-render.
            _epsilonX = 0.5f / _area.Width;
            _epsilonY = 0.5f / _area.Height;

            // Radii are scalar UV (not per-axis), so use the conservative (finer) axis.
            _epsilonRadius = Mathf.Min(_epsilonX, _epsilonY);
            Shader.SetGlobalVector(BoundsMinId, _area.Min);
            Shader.SetGlobalVector(BoundsSizeId, _area.Size);

            // Texel size lets the include point-sample A (the tag) at a texel centre — the
            // channel is bilinear like R/GB, so an interpolated tag would decode to a wrong one.
            Shader.SetGlobalVector(TexelSizeId, new Vector4(1f / _area.Width, 1f / _area.Height, 0f, 0f));

            // Nothing rendered yet at this size, so this tick renders whatever its gates say.
            _fieldOn = false;
            _renderedCount = -1;
        }

        private sealed class Registration
        {
            private readonly bool _isFlash;

            private float _secondsLeft;
            private bool _started;

            // Another version than the light's: never drawn.
            private int _drawnVersion;

            public Light Light { get; }
            public bool HasChanged => _drawnVersion != Light.Version;

            public Registration(Light light)
            {
                Light = light;
                _drawnVersion = light.Version - 1;
            }

            public Registration(Light light, float seconds) : this(light)
            {
                _isFlash = true;
                _secondsLeft = seconds;
            }

            // A flash's time starts after the first frame it can be drawn in, so a long frame can't end it unseen.
            public bool HasEnded(float deltaTime)
            {
                if (!_isFlash)
                {
                    return false;
                }

                if (!_started)
                {
                    _started = true;
                    return false;
                }

                _secondsLeft -= deltaTime;
                return _secondsLeft <= 0f;
            }

            public void MarkDrawn()
            {
                _drawnVersion = Light.Version;
            }
        }

        /// <summary>Lightweight disposable that calls Unregister directly — avoids the closure +
        /// AnonymousDisposable allocation from <c>Disposable.Create</c>.</summary>
        private sealed class LightRegistrationHandle : IDisposable
        {
            private SceneLightFieldService _service;
            private Light _light;

            public LightRegistrationHandle(SceneLightFieldService service, Light light)
            {
                _service = service;
                _light = light;
            }

            public void Dispose()
            {
                _service?.Unregister(_light);
                _service = null;
                _light = null;
            }
        }
    }
}
