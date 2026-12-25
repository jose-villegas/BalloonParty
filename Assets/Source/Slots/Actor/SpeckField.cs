using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Effects;
using BalloonParty.Configuration.Palette;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Disturbance;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Quality;
using BalloonParty.Shared.Rendering;
using BalloonParty.Slots.Capabilities;
using MessagePipe;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;
using Random = UnityEngine.Random;

namespace BalloonParty.Slots.Actor
{
    /// <summary>
    ///     A GPU-simulated field of ambient specks (dust/pollen). Each frame a compute pass advects every
    ///     active speck by Brownian drift + the scenario's motion vector + the disturbance field, wrapping
    ///     them toroidally within a world region; they render as billboards straight from the GPU buffer
    ///     (no CPU readback). The motion vector is the smoothed velocity of <see cref="ScenarioContentRoot" />,
    ///     so the field reacts to every scenario beat — the ascend, the restart descent, the float-away —
    ///     automatically. The buffer size is a cap: the field builds up as balloon pops enable specks
    ///     (each burst seeded at the pop point), rather than all being present from the start. A reduction
    ///     curve runs continuously, lowering the active ceiling to drain the field; every burst restarts it
    ///     from zero (snapping the ceiling back up) — so a flurry of pops keeps the field full and reads as
    ///     chaos, a lull lets it thin back down. On the launch screen (<see cref="NavigationState.Launch" />)
    ///     the field is instead held at full capacity; entering the game plays the reduction curve once from
    ///     full, draining into that pop-driven baseline.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    internal sealed class SpeckField : MonoBehaviour
    {
        private const int ThreadGroupSize = 64;
        private const int SpeckStrideBytes = sizeof(float) * 16;
        private const int MaxSweeps = 3;
        private const int MaxPaletteSlots = 16;

        private static readonly int SpecksId = Shader.PropertyToID("_Specks");
        private static readonly int SweepsId = Shader.PropertyToID("_Sweeps");
        private static readonly int CountId = Shader.PropertyToID("_Count");
        private static readonly int DeltaTimeId = Shader.PropertyToID("_DeltaTime");
        private static readonly int TimeId = Shader.PropertyToID("_TimeSeconds");
        private static readonly int MotionDeltaId = Shader.PropertyToID("_MotionDelta");
        private static readonly int BrownianStrengthId = Shader.PropertyToID("_BrownianStrength");
        private static readonly int DragId = Shader.PropertyToID("_Drag");
        private static readonly int MaxSpeedId = Shader.PropertyToID("_MaxSpeed");
        private static readonly int MotionInfluenceId = Shader.PropertyToID("_MotionInfluence");
        private static readonly int DisturbanceInfluenceId = Shader.PropertyToID("_DisturbanceInfluence");
        private static readonly int DisturbanceDampingId = Shader.PropertyToID("_DisturbanceDamping");
        private static readonly int SwirlAngleId = Shader.PropertyToID("_SwirlAngle");
        private static readonly int FlowInfluenceId = Shader.PropertyToID("_FlowInfluence");
        private static readonly int DisturbanceTexId = Shader.PropertyToID("_DisturbanceTex");
        private static readonly int FieldBoundsMinId = Shader.PropertyToID("_FieldBoundsMin");
        private static readonly int FieldBoundsSizeId = Shader.PropertyToID("_FieldBoundsSize");
        private static readonly int RegionMinId = Shader.PropertyToID("_RegionMin");
        private static readonly int RegionSizeId = Shader.PropertyToID("_RegionSize");
        private static readonly int MinLifetimeId = Shader.PropertyToID("_MinLifetime");
        private static readonly int MaxLifetimeId = Shader.PropertyToID("_MaxLifetime");
        private static readonly int SpeckSizeId = Shader.PropertyToID("_SpeckSize");
        private static readonly int TrailLengthId = Shader.PropertyToID("_TrailLength");
        private static readonly int TrailMaxId = Shader.PropertyToID("_TrailMax");
        private static readonly int MinScaleId = Shader.PropertyToID("_MinScale");
        private static readonly int MaxScaleId = Shader.PropertyToID("_MaxScale");
        private static readonly int ScalePulsesId = Shader.PropertyToID("_ScalePulses");
        private static readonly int ScaleHoldId = Shader.PropertyToID("_ScaleHold");
        private static readonly int FadeInId = Shader.PropertyToID("_FadeIn");
        private static readonly int FadeOutId = Shader.PropertyToID("_FadeOut");
        private static readonly int HeatGainId = Shader.PropertyToID("_HeatGain");
        private static readonly int HeatDecayId = Shader.PropertyToID("_HeatDecay");
        private static readonly int ColorLerpRateId = Shader.PropertyToID("_ColorLerpRate");
        private static readonly int SpeckPaletteId = Shader.PropertyToID("_SpeckPalette");
        private static readonly int SpeckPaletteCountId = Shader.PropertyToID("_SpeckPaletteCount");
        private static readonly int ActiveCountId = Shader.PropertyToID("_ActiveCount");
        private static readonly int SpeckLookAId = Shader.PropertyToID("_SpeckLookA");
        private static readonly int SpeckLookBId = Shader.PropertyToID("_SpeckLookB");
        private static readonly int SpeckLookCId = Shader.PropertyToID("_SpeckLookC");
        private static readonly int SpeckLookDId = Shader.PropertyToID("_SpeckLookD");
        private static readonly int SpeckLookCountId = Shader.PropertyToID("_SpeckLookCount");
        private static readonly int SpeckLightInfluenceId = Shader.PropertyToID("_SpeckLightInfluence");
        private static readonly int SpeckLightModeId = Shader.PropertyToID("_SpeckLightMode");
        private static readonly int SpeckMotionAId = Shader.PropertyToID("_SpeckMotionA");
        private static readonly int SpeckMotionBId = Shader.PropertyToID("_SpeckMotionB");
        private static readonly int SpeckMotionCountId = Shader.PropertyToID("_SpeckMotionCount");
        private static readonly int SpeckLifetimeId = Shader.PropertyToID("_SpeckLifetime");
        private static readonly int SpeckLifetimeCountId = Shader.PropertyToID("_SpeckLifetimeCount");

        [SerializeField] private ComputeShader _compute;
        [SerializeField] private Material _renderMaterial;

        [Inject] private ISpeckFieldSettings _settings;
        [Inject] private ScenarioContentRoot _scenarioRoot;
        [Inject] private DisturbanceFieldService _disturbance;
        [Inject] private IGamePalette _palette;
        [Inject] private ISubscriber<ActorHitMessage> _hitSubscriber;
        [Inject] private ISubscriber<SpeckSpawnRequestMessage> _requestSubscriber;
        [Inject] private IGraphicsQuality _quality;

        private readonly List<PendingSpeck> _pending = new();
        private readonly RewardSweep[] _sweeps = new RewardSweep[MaxSweeps];

        private ComputeBuffer _speckBuffer;
        private ComputeBuffer _sweepBuffer;
        private Mesh _mesh;
        private int _count;
        private int _kernel;
        private Vector2 _lastRootPos;
        private Vector2 _motionDelta;
        private bool _motionSeeded;
        private bool _ready;
        private int _activeCount;
        private int _ceiling;
        private float _reductionElapsed;
        private Speck[] _burst;
        private int _sweepCount;
        private bool _sweeping;
        private int _recycle;
        private Vector4[] _lookA;
        private Vector4[] _lookB;
        private Vector4[] _lookC;
        private Vector4[] _lookD;
        private int _lookCount;
        private Vector4[] _motionA;
        private Vector4[] _motionB;
        private int _motionCount;
        private Vector4[] _lifetime;
        private IDisposable _hitSubscription;
        private IDisposable _requestSubscription;

        // The specks the graphics quality lets live at once: the buffer holds them all, the field never fills past this.
        // Lowered mid-session, the specks past it go at once rather than fading.
        private int Capacity => Mathf.RoundToInt(_count * (_quality?.Tier.SpeckShare ?? 1f));

        private void Start()
        {
            if (_compute == null || _renderMaterial == null || _settings == null || _settings.Count <= 0)
            {
                SwitchOff();
                return;
            }

            _count = _settings.Count;

            // The sim needs compute; the render reads the speck buffer in the vertex stage. Both are gated
            // by the graphics API — GLES3.0/2.0 lack them, so a mobile build must use Vulkan or Metal.
            if (!SystemInfo.supportsComputeShaders)
            {
                Log.Warn("SpeckField", "disabled: compute shaders unsupported (graphics API — use Vulkan/Metal).", this);
                SwitchOff();
                return;
            }

            if (SystemInfo.maxComputeBufferInputsVertex < 1)
            {
                Log.Warn("SpeckField", "disabled: the vertex stage can't read compute buffers on this " +
                    "device/API (use Vulkan/Metal, or a texture-based fallback).", this);
                SwitchOff();
                return;
            }

            _kernel = _compute.FindKernel("Advect");
            _speckBuffer = new ComputeBuffer(_count, SpeckStrideBytes);
            _sweepBuffer = new ComputeBuffer(MaxSweeps, sizeof(float) * 12);
            _sweepBuffer.SetData(_sweeps);
            SeedSpecks();

            // Render through a MeshRenderer (a dummy count*6-vertex mesh; the vertex shader repositions each
            // vert from the buffer) so the field goes through normal sprite sorting — set the MeshRenderer's
            // Sorting Layer / Order to sit under the UI but over the background.
            BuildRenderMesh();

            _lookA = new Vector4[MaxPaletteSlots];
            _lookB = new Vector4[MaxPaletteSlots];
            _lookC = new Vector4[MaxPaletteSlots];
            _lookD = new Vector4[MaxPaletteSlots];
            _motionA = new Vector4[MaxPaletteSlots];
            _motionB = new Vector4[MaxPaletteSlots];
            _lifetime = new Vector4[MaxPaletteSlots];

            PushPalette();
            PushStaticParams();

            _burst = new Speck[Mathf.Clamp(MaxProfileCount(), 1, _count)];

            // Full on the launch screen (drained once we enter the game — see UpdateReduction) or in the
            // spawn-all testing mode; otherwise it builds up from InitialActiveCount as pops enable bursts.
            var startFull = _settings.Spawning.SpawnAllImmediately || Navigation.Current.Value == NavigationState.Launch;
            _activeCount = startFull ? Capacity : Mathf.Clamp(_settings.Spawning.InitialActiveCount, 0, Capacity);
            _ceiling = Capacity;

            // Pops (and explicit spawn requests) enable bursts and restart the reduction curve; between
            // bursts the curve drains the field — so the balance of spawns vs the drain is the feedback.
            _hitSubscription = _hitSubscriber.Subscribe(OnActorHit);
            _requestSubscription = _requestSubscriber.Subscribe(OnSpawnRequest);

            _ready = true;
        }

        private void LateUpdate()
        {
            if (!_ready)
            {
                return;
            }

            // Scaled time: the field slows with slow-mo and freezes at timeScale 0 (e.g. the level-up
            // popup), matching the game. dt == 0 (paused) skips the sim, holding the specks in place.
            var dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // A hitch or a pause/resume can hand the sim an oversized dt; cap it so a single step's
            // accel/position update can't overshoot (insurance alongside the compute's velocity clamp).
            dt = Mathf.Min(dt, _settings.Motion.MaxDeltaTime);

#if UNITY_EDITOR
            // Re-push the constant params each frame in the editor so inspector tweaks preview live; a build
            // pushes them once in Start.
            PushStaticParams();
#endif

            // A burst this frame restarts the reduction curve before the ceiling is recomputed, so the spawn
            // fills toward a refreshed (full) ceiling rather than the just-drained one.
            if (_pending.Count > 0 || _sweepCount > 0)
            {
                _reductionElapsed = 0f;
            }

            UpdateReduction(dt);
            FlushPops();
            for (var i = 0; i < _sweepCount; i++)
            {
                SpawnOnFront(_sweeps[i]);
            }

            SampleMotionDelta();
            Dispatch(dt);
            _sweepCount = 0;
            PushRenderParams();
        }

        private void OnDestroy()
        {
            LifecycleHelper.DisposeAndClear(ref _hitSubscription);
            LifecycleHelper.DisposeAndClear(ref _requestSubscription);
            _speckBuffer?.Release();
            _speckBuffer = null;
            _sweepBuffer?.Release();
            _sweepBuffer = null;
            if (_mesh != null)
            {
                Destroy(_mesh);
                _mesh = null;
            }
        }

        internal void Sweep(Vector2 center, Vector4 fronts, float impulse, Color tint, int fresh)
        {
            // A single blast can open all three rewards. Keep each front until the same GPU dispatch.
            if (!_ready || _sweepCount >= MaxSweeps)
            {
                return;
            }

            _sweeps[_sweepCount++] = new RewardSweep
            {
                Origin = new Vector4(center.x, center.y, impulse, fresh),
                Fronts = fronts,
                Tint = tint
            };
        }

        private void BuildRenderMesh()
        {
            _mesh = new Mesh { name = "SpeckField", indexFormat = IndexFormat.UInt32 };

            var vertexCount = _count * 6;
            var vertices = new Vector3[vertexCount];
            var indices = new int[vertexCount];
            for (var i = 0; i < vertexCount; i++)
            {
                indices[i] = i;
            }

            _mesh.SetVertices(vertices);
            _mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            // Verts sit at the origin (the shader repositions them); huge bounds so spread-out specks never cull.
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);

            GetComponent<MeshFilter>().sharedMesh = _mesh;
            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _renderMaterial;

            // The field is on the Effects layer, so a flying ball's lens bends and clears the specks around it as
            // it does the pops. It isn't pooled, so the effects map knows it is there by its renderer.
            LayerPresence.Watch(meshRenderer);
        }

        // A field that can't run draws nothing: its renderer is on the Effects layer, and left on it would
        // count there as an effect nobody tracks.
        private void SwitchOff()
        {
            GetComponent<MeshRenderer>().enabled = false;
            enabled = false;
        }

        // The per-frame material state (only what actually changes each frame); runs in LateUpdate, before the
        // camera renders. The constants live in PushStaticParams.
        private void PushRenderParams()
        {
            _renderMaterial.SetInt(ActiveCountId, _activeCount);
        }

        // Compute + material params that never change at runtime — pushed once in Start (and every frame in the
        // editor for live inspector tuning). Setting them on the shared compute/material assets persists across
        // dispatches, so per-frame re-pushing them was redundant.
        private void PushStaticParams()
        {
            var motion = _settings.Motion;
            var look = _settings.Appearance;
            var region = _settings.RegionSize;
            var lifetime = look.LifetimeRange;
            var scale = look.ScaleRange;

            _compute.SetBuffer(_kernel, SpecksId, _speckBuffer);
            _compute.SetBuffer(_kernel, SweepsId, _sweepBuffer);
            _compute.SetFloat(BrownianStrengthId, motion.BrownianStrength);
            _compute.SetFloat(DragId, motion.Drag);
            _compute.SetFloat(MaxSpeedId, motion.MaxSpeed);
            _compute.SetFloat(MotionInfluenceId, motion.MotionInfluence);
            _compute.SetVector(RegionMinId, region * -0.5f);
            _compute.SetVector(RegionSizeId, region);
            _compute.SetFloat(MinLifetimeId, lifetime.x);
            _compute.SetFloat(MaxLifetimeId, lifetime.y);
            _compute.SetFloat(DisturbanceDampingId, motion.DisturbanceDamping);
            _compute.SetVector(SwirlAngleId, motion.SwirlAngle * Mathf.Deg2Rad);
            _compute.SetFloat(FlowInfluenceId, motion.FlowInfluence);
            _compute.SetFloat(HeatGainId, look.HeatGain);
            _compute.SetFloat(HeatDecayId, look.HeatDecay);
            _compute.SetFloat(ColorLerpRateId, look.ColorLerpRate);

            _renderMaterial.SetBuffer(SpecksId, _speckBuffer);
            _renderMaterial.SetFloat(SpeckSizeId, look.SpeckSize);
            _renderMaterial.SetFloat(TrailLengthId, look.TrailLength);
            _renderMaterial.SetFloat(TrailMaxId, look.TrailMax);
            _renderMaterial.SetFloat(MinScaleId, scale.x);
            _renderMaterial.SetFloat(MaxScaleId, scale.y);
            _renderMaterial.SetVector(ScalePulsesId, look.ScalePulses);
            _renderMaterial.SetVector(ScaleHoldId, look.ScaleHold);
            _renderMaterial.SetFloat(FadeInId, look.FadeIn);
            _renderMaterial.SetFloat(FadeOutId, look.FadeOut);

            BuildLookArrays(look);
            _renderMaterial.SetVectorArray(SpeckLookAId, _lookA);
            _renderMaterial.SetVectorArray(SpeckLookBId, _lookB);
            _renderMaterial.SetVectorArray(SpeckLookCId, _lookC);
            _renderMaterial.SetVectorArray(SpeckLookDId, _lookD);
            _renderMaterial.SetInt(SpeckLookCountId, _lookCount);
            _renderMaterial.SetFloat(SpeckLightInfluenceId, look.LightInfluence);
            _renderMaterial.SetFloat(SpeckLightModeId, (float)look.LightMode);

            // Lifetime is a lifecycle scalar, not a live heat-blend: the compute re-rolls it from this colour's
            // range when a speck adopts the colour (see the shader), replacing whatever it had.
            _compute.SetVectorArray(SpeckLifetimeId, _lifetime);
            _compute.SetInt(SpeckLifetimeCountId, _lookCount);

            BuildMotionArrays(motion);
            _compute.SetVectorArray(SpeckMotionAId, _motionA);
            _compute.SetVectorArray(SpeckMotionBId, _motionB);
            _compute.SetInt(SpeckMotionCountId, _motionCount);
        }

        // Per-colour motion overrides resolved into palette-slot arrays the compute lerps toward by a speck's
        // heat — the motion analogue of BuildLookArrays. Swirl is stored in radians to match the base uniform.
        // Packed A=(brownian, drag, motionInfluence, disturbanceInfluence), B=(damping, swirlMin, swirlMax, flow).
        private void BuildMotionArrays(ISpeckMotionSettings motion)
        {
            _motionCount = Mathf.Min(_palette.Colors.Count, MaxPaletteSlots);

            var baseA = new Vector4(motion.BrownianStrength, motion.Drag, motion.MotionInfluence, motion.DisturbanceInfluence);
            var baseB = new Vector4(motion.DisturbanceDamping, motion.SwirlAngle.x * Mathf.Deg2Rad,
                motion.SwirlAngle.y * Mathf.Deg2Rad, motion.FlowInfluence);

            var profiles = motion.ColorProfiles;
            for (var slot = 0; slot < _motionCount; slot++)
            {
                var a = baseA;
                var b = baseB;

                for (var p = 0; p < profiles.Count; p++)
                {
                    var profile = profiles[p];
                    if ((profile.ColorMask & (1 << slot)) == 0)
                    {
                        continue;
                    }

                    a = new Vector4(profile.BrownianStrength, profile.Drag, profile.MotionInfluence, profile.DisturbanceInfluence);
                    b = new Vector4(profile.DisturbanceDamping, profile.SwirlAngle.x * Mathf.Deg2Rad,
                        profile.SwirlAngle.y * Mathf.Deg2Rad, profile.FlowInfluence);
                    break;
                }

                _motionA[slot] = a;
                _motionB[slot] = b;
            }
        }

        // Resolves the per-colour look overrides into palette-slot-indexed arrays the render shader lerps
        // toward by a speck's heat. Every slot starts at the base look, so uncovered colours are a no-op;
        // a profile whose colour resolves to a slot overwrites it. Packed three Vector4s per slot:
        // A=(size, trailLength, trailMax, fadeIn), B=(fadeOut, minScale, maxScale, pulsesMin),
        // C=(pulsesMax, holdMin, holdMax, _).
        private void BuildLookArrays(ISpeckAppearanceSettings look)
        {
            _lookCount = Mathf.Min(_palette.Colors.Count, MaxPaletteSlots);

            var baseA = new Vector4(look.SpeckSize, look.TrailLength, look.TrailMax, look.FadeIn);
            var baseB = new Vector4(look.FadeOut, look.ScaleRange.x, look.ScaleRange.y, look.ScalePulses.x);
            var baseC = new Vector4(look.ScalePulses.y, look.ScaleHold.x, look.ScaleHold.y, 0f);
            var baseD = new Vector4(look.LightInfluence, (float)look.LightMode, 0f, 0f);
            var baseLife = new Vector4(look.LifetimeRange.x, look.LifetimeRange.y, 0f, 0f);

            var profiles = look.ColorProfiles;
            for (var slot = 0; slot < _lookCount; slot++)
            {
                var a = baseA;
                var b = baseB;
                var c = baseC;
                var d = baseD;
                // Every slot carries a real lifetime range — base for uncovered colours, the profile's for
                // covered ones — so adopting any colour is a straight replacement, never an inherit.
                var life = baseLife;

                // First profile whose mask covers this colour wins; uncovered colours keep the base look.
                for (var p = 0; p < profiles.Count; p++)
                {
                    var profile = profiles[p];
                    if ((profile.ColorMask & (1 << slot)) == 0)
                    {
                        continue;
                    }

                    a = new Vector4(profile.SpeckSize, profile.TrailLength, profile.TrailMax, profile.FadeIn);
                    b = new Vector4(profile.FadeOut, profile.ScaleRange.x, profile.ScaleRange.y, profile.ScalePulses.x);
                    c = new Vector4(profile.ScalePulses.y, profile.ScaleHold.x, profile.ScaleHold.y, 0f);
                    d = new Vector4(profile.LightInfluence, (float)profile.LightMode, 0f, 0f);
                    life = new Vector4(profile.LifetimeRange.x, profile.LifetimeRange.y, 0f, 0f);
                    break;
                }

                _lookA[slot] = a;
                _lookB[slot] = b;
                _lookC[slot] = c;
                _lookD[slot] = d;
                _lifetime[slot] = life;
            }
        }

        // The palette the render lerps disturbed specks toward; indices must match the stampers'
        // (IGamePalette.Colors order — the same mapping DisturbanceFieldService encodes into the field).
        private void PushPalette()
        {
            var colors = new Vector4[MaxPaletteSlots];
            var count = Mathf.Min(_palette.Colors.Count, MaxPaletteSlots);
            for (var i = 0; i < count; i++)
            {
                colors[i] = _palette.Colors[i].Color;
            }

            _renderMaterial.SetVectorArray(SpeckPaletteId, colors);
            _renderMaterial.SetInt(SpeckPaletteCountId, count);
        }

        private void OnActorHit(ActorHitMessage msg)
        {
            if (msg.Outcome == HitOutcome.Pop)
            {
                Enqueue(GetProfile(SpeckSource.BalloonPop), msg.WorldPosition);
            }
        }

        private void OnSpawnRequest(SpeckSpawnRequestMessage msg)
        {
            Enqueue(GetProfile(msg.Source), msg.WorldPosition, msg.VelocityT);
        }

        // Scales the count by the shot's normalized velocity via the shared ScaleByVelocity formula
        // (Count * (curve.Evaluate(t) + 1)). CruiseVelocityCurve is only authored for the ProjectileCruise
        // profile; every other profile leaves it empty (null → the formula is a ×1 no-op, so Count is used).
        private void Enqueue(SpeckProfile profile, Vector2 worldPos, float velocityT = 0f)
        {
            var count = Mathf.RoundToInt(profile.CruiseVelocityCurve.ScaleByVelocity(profile.Count, velocityT));

            if (count <= 0)
            {
                return;
            }

            _pending.Add(new PendingSpeck { Position = worldPos, Count = count, Spread = profile.Spread });
        }

        private SpeckProfile GetProfile(SpeckSource source)
        {
            var profiles = _settings.Spawning.SpeckProfiles;
            for (var i = 0; i < profiles.Count; i++)
            {
                if ((profiles[i].Sources & source) != 0)
                {
                    return profiles[i];
                }
            }

            return default;
        }

        private int MaxProfileCount()
        {
            var profiles = _settings.Spawning.SpeckProfiles;
            var max = 1;
            for (var i = 0; i < profiles.Count; i++)
            {
                var profile = profiles[i];
                // A velocity-scaled profile can spawn more than its authored Count — size the scratch buffer
                // off the peak multiplier (curve.MaxKeyValue() + 1, matching ScaleByVelocity), floored at 1
                // so an unauthored curve still reserves the base Count, and a scaled-up burst never truncates.
                var multiplier = Mathf.Max(1f, profile.CruiseVelocityCurve.MaxKeyValue() + 1f);
                max = Mathf.Max(max, Mathf.CeilToInt(profile.Count * multiplier));
            }

            return max;
        }

        // The reduction curve runs continuously (its X is seconds since the last burst, so its last key sets
        // the span; Evaluate holds past it): the ceiling follows it and clamps the active count down, draining
        // the field. A burst restarts the curve (see LateUpdate), snapping the ceiling back up.
        private void UpdateReduction(float dt)
        {
            // Testing mode: the field stays full — no drain, no clamp.
            if (_settings.Spawning.SpawnAllImmediately)
            {
                _ceiling = Capacity;
                _activeCount = Mathf.Min(_activeCount, _ceiling);
                return;
            }

            // The launch screen holds a full, lively field. Pinning _reductionElapsed at 0 while we're in
            // Launch means the first game frame runs the reduction curve from the top, so entering the game
            // drains the field from full down to the pop-driven baseline.
            if (Navigation.Current.Value == NavigationState.Launch)
            {
                _ceiling = Capacity;
                _activeCount = Capacity;
                _reductionElapsed = 0f;
                return;
            }

            _reductionElapsed += dt;
            var frac = Mathf.Clamp01(_settings.Spawning.ReductionCurve.Evaluate(_reductionElapsed));
            _ceiling = Mathf.RoundToInt(frac * Capacity);
            _activeCount = Mathf.Min(_activeCount, _ceiling);
        }

        // Drained in LateUpdate so the buffer writes land before the frame's compute dispatch.
        private void FlushPops()
        {
            if (_pending.Count == 0)
            {
                return;
            }

            foreach (var spawn in _pending)
            {
                EnableBurst(spawn.Position, spawn.Count, spawn.Spread);
            }

            _pending.Clear();
        }

        private void SpawnOnFront(RewardSweep wave)
        {
            var sweep = wave.Origin;
            var fronts = wave.Fronts;
            if (sweep.w <= 0 || _ceiling <= 0)
            {
                return;
            }

            // Scatter only on the visible arc. Off-region births would wrap onto the opposite edge.
            var half = _settings.RegionSize * 0.5f;
            var n = 0;
            var limit = Mathf.Min((int)sweep.w, _ceiling);
            for (var i = 0; i < limit; i++)
            {
                var angle = (i + fronts.y * 19f) * 2.399963f;
                var radius = Mathf.Lerp(fronts.x, fronts.y, (i + 0.5f) / limit);
                var position = (Vector2)sweep + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                if (Mathf.Abs(position.x) >= half.x || Mathf.Abs(position.y) >= half.y)
                {
                    continue;
                }

                _burst[n++] = new Speck
                {
                    Position = position,
                    RewardTint = wave.Tint,
                    Seed = Mathf.Repeat(angle, 1f),
                    Lifetime = 0.65f + Mathf.Repeat(angle, 0.45f),
                    PaletteIndex = -1f,
                    PrevPaletteIndex = -1f,
                    ColorBlend = 1f
                };
                if (n == _burst.Length || n == _ceiling - _activeCount)
                {
                    WriteFront(n);
                    n = 0;
                }
            }

            if (n > 0)
            {
                WriteFront(n);
            }
        }

        private void WriteFront(int count)
        {
            if (_activeCount < _ceiling)
            {
                _speckBuffer.SetData(_burst, 0, _activeCount, count);
                _activeCount += count;
                return;
            }

            // At capacity recycle a moving slice, keeping the quality cap and the other specks' histories.
            _recycle %= _ceiling;
            var first = Mathf.Min(count, _ceiling - _recycle);
            _speckBuffer.SetData(_burst, 0, _recycle, first);
            if (first < count)
            {
                _speckBuffer.SetData(_burst, first, 0, count - first);
            }

            _recycle = (_recycle + count) % _ceiling;
        }

        // Enables a burst of specks at a request point — written at the top of the active range and grown
        // into, clamped to the ceiling's remaining room (nothing when already at the ceiling). Specks are
        // world-space, so the request's world position places them directly; they pick up the colour from
        // the disturbance field's tag where they land.
        private void EnableBurst(Vector2 worldPos, int count, float spread)
        {
            var n = Mathf.Min(Mathf.Min(count, _burst.Length), _ceiling - _activeCount);
            if (n <= 0)
            {
                return;
            }

            for (var i = 0; i < n; i++)
            {
                _burst[i] = new Speck
                {
                    Position = worldPos + Random.insideUnitCircle * spread,
                    Velocity = Vector2.zero,
                    Seed = Random.value,
                    Age = 0f,
                    Lifetime = RandomLifetime(),
                    EffectiveVel = Vector2.zero,
                    Heat = 0f,
                    PaletteIndex = -1f,
                    PrevPaletteIndex = -1f,
                    ColorBlend = 1f,
                };
            }

            _speckBuffer.SetData(_burst, 0, _activeCount, n);
            _activeCount += n;
        }

        private float RandomLifetime()
        {
            var range = _settings.Appearance.LifetimeRange;
            return Mathf.Lerp(range.x, range.y, Random.value);
        }

        private void SeedSpecks()
        {
            var specks = new Speck[_count];
            var region = _settings.RegionSize;
            var min = region * -0.5f;
            for (var i = 0; i < _count; i++)
            {
                var lifetime = RandomLifetime();
                specks[i] = new Speck
                {
                    Position = new Vector2(
                        min.x + Random.value * region.x,
                        min.y + Random.value * region.y),
                    Velocity = Vector2.zero,
                    Seed = Random.value,
                    // Stagger the starting age across each lifetime so they don't all pop in together.
                    Age = Random.value * lifetime,
                    Lifetime = lifetime,
                    EffectiveVel = Vector2.zero,
                    Heat = 0f,
                    PaletteIndex = -1f,
                    PrevPaletteIndex = -1f,
                    ColorBlend = 1f,
                };
            }

            _speckBuffer.SetData(specks);
        }

        // The exact per-frame move of the content root; specks translate by this (x influence) to match
        // the scenario's motion 1:1 during a travel.
        private void SampleMotionDelta()
        {
            // Injection can lag this component's Start; until the root resolves, nothing to match.
            if (_scenarioRoot?.Transform == null)
            {
                _motionSeeded = false;
                _motionDelta = Vector2.zero;
                return;
            }

            var pos = RootPosition();
            var delta = pos - _lastRootPos;
            _lastRootPos = pos;

            if (!_motionSeeded)
            {
                _motionSeeded = true;
                _motionDelta = Vector2.zero;
                return;
            }

            // Reject teleports (the Ascent snaps the root to its start height on frame 0) — match only
            // real per-frame movement, not the snap.
            _motionDelta = delta.magnitude <= _settings.Motion.TeleportThreshold ? delta : Vector2.zero;
        }

        private Vector2 RootPosition()
        {
            var p = _scenarioRoot.Transform.position;
            return new Vector2(p.x, p.y);
        }

        private void Dispatch(float dt)
        {
            if (_activeCount <= 0)
            {
                return;
            }

            // _Count drives the compute's bounds guard; feeding the active count simulates only the
            // enabled specks (and dispatches just enough thread groups for them). Only the per-frame-varying
            // params are set here; the constants are pushed once by PushStaticParams.
            _compute.SetInt(CountId, _activeCount);
            _compute.SetFloat(DeltaTimeId, dt);
            _compute.SetFloat(TimeId, Time.time);
            _compute.SetVector(MotionDeltaId, _motionDelta);

            var hasField = _disturbance != null && _disturbance.FieldTexture != null;
            _compute.SetFloat(DisturbanceInfluenceId, hasField ? _settings.Motion.DisturbanceInfluence : 0f);
            _compute.SetTexture(_kernel, DisturbanceTexId, hasField ? _disturbance.FieldTexture : Texture2D.blackTexture);
            _compute.SetVector(FieldBoundsMinId, hasField ? _disturbance.FieldBoundsMin : Vector2.zero);
            _compute.SetVector(FieldBoundsSizeId, hasField ? _disturbance.FieldBoundsSize : Vector2.one);

            // Upload the count and the three records together, including one clear on the first idle frame.
            if (_sweepCount > 0 || _sweeping)
            {
                _sweeps[0].Tint.w = _sweepCount;
                _sweepBuffer.SetData(_sweeps);
                _sweeping = _sweepCount > 0;
            }

            _compute.Dispatch(_kernel, Mathf.CeilToInt(_activeCount / (float)ThreadGroupSize), 1, 1);
        }

        internal struct RewardSweep
        {
            public Vector4 Origin;
            public Vector4 Fronts;
            public Vector4 Tint;
        }

        private struct PendingSpeck
        {
            public Vector2 Position;
            public int Count;
            public float Spread;
        }

        internal struct Speck
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public Vector2 EffectiveVel;
            public float Seed;
            public float Age;
            public float Lifetime;
            public float Heat;
            public float PaletteIndex;
            public float PrevPaletteIndex;
            public float ColorBlend;
            public Vector3 RewardTint;
        }
    }
}
