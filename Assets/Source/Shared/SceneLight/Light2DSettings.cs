using UnityEngine;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>How the light field, the scene capture and the bounce light are drawn. Values can be changed while
    /// they run, except the field's densities, the most lights at once and the shaders, which are read as each is set
    /// up.</summary>
    [CreateAssetMenu(menuName = "Configuration/2D Light Settings", fileName = "Light2DSettings")]
    public sealed class Light2DSettings : ScriptableObject
    {
        [Header("Field — Resolution")]
        [Tooltip("Field density (texels per world unit). Higher = smoother light; the texture stays small and is only " +
                 "drawn again when a light changes.")]
        [SerializeField] [Range(8, 64)] private int _texelsPerUnit = 32;

        [Tooltip("How many times coarser than the field the light-colour map is, per axis (2 = a quarter of " +
                 "the texels). The map holds what colour the local light is, filtered, so coloured lights " +
                 "blend into each other; 1 follows a small light's colour most closely, at the most cost.")]
        [SerializeField] [Range(1, 4)] private int _colorDownscale = 2;

        [Header("Field — Cadence")]
        [Tooltip("Render the field every Nth frame at 60 fps (reinterpreted as seconds so cost doesn't " +
                 "scale with display refresh — a 120 Hz panel would otherwise double it). The dirty gate " +
                 "still applies: an idle scene never re-renders regardless of this interval.")]
        [SerializeField] [Range(1, 4)] private int _fieldFrameInterval = 1;

        [Header("Field — Lights")]
        [Tooltip("Max simultaneous lights composited per accumulate batch. Capped by the accumulate " +
                 "shader's MAX_STAMPS (32) — raising it past that also needs a shader edit.")]
        [SerializeField] [Range(1, 32)] private int _maxLights = 32;

        [Tooltip("Ceiling on the summed magnitude boost overlapping lights add above the ambient rest " +
                 "(soft-clamped), so overlaps never blow the field's brightness out.")]
        [SerializeField] [Range(1f, 6f)] private float _accumulationCeiling = 3f;

        [Header("Field — Direction")]
        [Tooltip("How strongly a light's local brightness bends the field direction toward it " +
                 "(weight = saturate(localR * this)). Higher = direction snaps to a local light sooner. " +
                 "A light's falloff shape is a per-light property, not here.")]
        [SerializeField] [Range(0.1f, 5f)] private float _directionResponse = 1f;

        [Header("Field — Shaders")]
        [Tooltip("The shaders that draw the field. Assigned here so a build keeps them: it leaves out a hidden shader that " +
                 "is only found by name.")]
        [SerializeField] private Shader _accumulateShader;
        [SerializeField] private Shader _gradientShader;

        [Header("Scene Capture")]
        [Tooltip("How many times smaller than the screen the copy of the scene is, per axis.")]
        [SerializeField] [Range(2, 16)] private int _captureDownscale = 8;

        [Tooltip("Capture every Nth frame at 60 fps (counted in seconds, so a faster display costs no more). The " +
                 "bounce light is worked out again with each capture.")]
        [SerializeField] [Range(1, 4)] private int _captureFrameInterval = 2;

        [Header("Bounce Light — March")]
        [Tooltip("How far an object's shadow/bleed reaches, in world units.")]
        [Min(0f)]
        [SerializeField] private float _smearDistance = 1.5f;

        [Tooltip("How many times smaller than the capture the bounce light's buffer is, per axis. The light is soft, " +
                 "so it holds up well below the capture's resolution; 2 costs a quarter of 1.")]
        [Range(1, 4)]
        [SerializeField] private int _smearDownscale = 2;

        [Tooltip("Per-tap weight decay along the march — lower dies off faster.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float _tapDecay = 0.8f;

        [Tooltip("Taps skipped at the march start so occluders don't fully self-shadow.")]
        [SerializeField] private float _tapStart = 1f;

        [Tooltip("How aggressively the march cone widens — each tap samples a higher mip " +
                 "level (mip = spread × log₂(1 + tapIndex)), capturing averaged scene color " +
                 "over an increasing solid angle. 0 disables (flat march, all mip 0).")]
        [Range(0f, 2f)]
        [SerializeField] private float _mipSpread = 0.7f;

        [Tooltip("Shadow-specific mip spread — controls distance-dependent penumbra. " +
                 "Higher than the bounce spread means shadows soften faster with distance " +
                 "(sharp at contact, soft far away). 0 = uses the bounce spread instead.")]
        [Range(0f, 4f)]
        [SerializeField] private float _shadowMipSpread = 1.4f;

        [Header("Bounce Light — Shadow")]
        [Range(0f, 1f)]
        [SerializeField] private float _shadowStrength = 0.35f;

        [SerializeField] private Color _shadowTint = new Color(0.55f, 0.6f, 0.75f);

        [Header("Bounce Light — Bounce")]
        [Range(0f, 2f)]
        [SerializeField] private float _bounceStrength = 0.25f;

        [Tooltip("Weight of the three secondary bounce directions (±90° and 180° from " +
                 "the primary light direction). 0 = single-direction march (cheapest), " +
                 "1 = all four directions contribute equally (omnidirectional bounce).")]
        [Range(0f, 1f)]
        [SerializeField] private float _secondaryBounceWeight = 0.5f;

        [Header("Bounce Light — Shaders")]
        [Tooltip("Assign explicitly — device builds strip shaders that are only " +
                 "referenced via Shader.Find.")]
        [SerializeField] private Shader _smearShader;
        [SerializeField] private Shader _overlayShader;

        public int TexelsPerUnit
        {
            get => _texelsPerUnit;
            set => _texelsPerUnit = value;
        }

        public int ColorDownscale
        {
            get => _colorDownscale;
            set => _colorDownscale = value;
        }

        public int FieldFrameInterval
        {
            get => _fieldFrameInterval;
            set => _fieldFrameInterval = value;
        }

        public int MaxLights
        {
            get => _maxLights;
            set => _maxLights = value;
        }

        public float AccumulationCeiling
        {
            get => _accumulationCeiling;
            set => _accumulationCeiling = value;
        }

        public float DirectionResponse
        {
            get => _directionResponse;
            set => _directionResponse = value;
        }

        public Shader AccumulateShader
        {
            get => _accumulateShader;
            set => _accumulateShader = value;
        }

        public Shader GradientShader
        {
            get => _gradientShader;
            set => _gradientShader = value;
        }

        public int CaptureDownscale
        {
            get => _captureDownscale;
            set => _captureDownscale = value;
        }

        public int CaptureFrameInterval
        {
            get => _captureFrameInterval;
            set => _captureFrameInterval = value;
        }

        public float SmearDistance
        {
            get => _smearDistance;
            set => _smearDistance = value;
        }

        public int SmearDownscale
        {
            get => _smearDownscale;
            set => _smearDownscale = value;
        }

        public float TapDecay
        {
            get => _tapDecay;
            set => _tapDecay = value;
        }

        public float TapStart
        {
            get => _tapStart;
            set => _tapStart = value;
        }

        public float MipSpread
        {
            get => _mipSpread;
            set => _mipSpread = value;
        }

        /// <summary>The shadow's own mip spread, so it softens faster with distance than the bounce does.
        /// Read as <see cref="MipSpread" /> while it is 0.</summary>
        public float ShadowMipSpread
        {
            get => _shadowMipSpread > 0f ? _shadowMipSpread : _mipSpread;
            set => _shadowMipSpread = value;
        }

        public float ShadowStrength
        {
            get => _shadowStrength;
            set => _shadowStrength = value;
        }

        public Color ShadowTint
        {
            get => _shadowTint;
            set => _shadowTint = value;
        }

        public float BounceStrength
        {
            get => _bounceStrength;
            set => _bounceStrength = value;
        }

        public float SecondaryBounceWeight
        {
            get => _secondaryBounceWeight;
            set => _secondaryBounceWeight = value;
        }

        public Shader SmearShader
        {
            get => _smearShader;
            set => _smearShader = value;
        }

        public Shader OverlayShader
        {
            get => _overlayShader;
            set => _overlayShader = value;
        }
    }
}
