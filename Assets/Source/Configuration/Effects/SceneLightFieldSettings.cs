using BalloonParty.Shared;
using BalloonParty.Shared.Extensions;
using UnityEngine;

namespace BalloonParty.Configuration.Effects
{
    [CreateAssetMenu(menuName = "Configuration/Scene Light Settings", fileName = "SceneLightFieldSettings")]
    internal class SceneLightFieldSettings : ScriptableObject, ISceneLightSettings, ITimeOfDaySettings
    {
        [Header("Main Light")]
        [Tooltip("Points TOWARD the light (normalized on read); shadows extend the opposite way. " +
                 "The canonical scene light sits upper-left.")]
        [UnitCircle]
        [SerializeField] private Vector2 _lightDirection = new(-0.707f, 0.707f);

        [Tooltip("The light's tint — multiplies into each consumer's authored response colour " +
                 "(cloud highlight, speculars). White = neutral, no look change. Ignored when " +
                 "Colour From Direction is on.")]
        [SerializeField] private Color _lightColor = Color.white;

        [Tooltip("Drive the light colour from the direction instead of the solid tint above — the " +
                 "day/night source: as the direction sweeps a full circle the colour walks the gradient " +
                 "(see Colour Over Direction).")]
        [SerializeField] private bool _lightColorFromDirection;

        [Tooltip("A full circle mapped to the light direction: t=0 is +x (east), advancing " +
                 "counter-clockwise (0.25 = straight up, 0.5 = west, 0.75 = straight down), wrapping at " +
                 "t=1 back to east — so author matching endpoints for a seamless loop. Only used when " +
                 "Colour From Direction is on.")]
        [GradientUsage(false)]
        [SerializeField] private Gradient _lightColorOverDirection = CreateDefaultDayNightGradient();

        [Tooltip("Scales the light's contribution in every consumer (diffuse contrast, specular " +
                 "brightness). 1 = neutral, authored look.")]
        [Range(0f, 2f)] [SerializeField] private float _intensity = 1f;

        [Tooltip("Scales the projectile's shield-loss light flash (radius + intensity) by its velocity, " +
                 "normalized 0 (base/non-cruising speed) to 1 (the cruise ramp's max). appliedValue = " +
                 "base*(curve.Evaluate(t)+1); author y≈0 at t=0 so a base-speed hit matches the flash's " +
                 "unscaled radius/intensity. NEEDS AUTHORING.")]
        [SerializeField] private AnimationCurve _shieldLossLightVelocityCurve = new();

        [Header("Night Mode — Time of Day")]
        [Tooltip("Walk the light direction around the circle as the player climbs levels. Off = the " +
                 "light holds its authored rest direction. Pair with Colour From Direction for the " +
                 "day/night colour shift.")]
        [SerializeField] private bool _nightModeEnabled;

        [Tooltip("What drives the time of day: LevelSweep = one step per level + a sweep on level-up; " +
                 "Realtime = rotates continuously on a wall-clock (Seconds Per Cycle below).")]
        [SerializeField] private TimeOfDaySource _timeOfDaySource = TimeOfDaySource.LevelSweep;

        [Tooltip("Realtime source only: seconds for one full day (a full circle). 1800 = 30 min. " +
                 "Unscaled, so it keeps running through pause and the level-up freeze.")]
        [ShowIfEnum(nameof(_timeOfDaySource), (int)TimeOfDaySource.Realtime)]
        [SerializeField] private float _secondsPerCycle = 1800f;

        [Tooltip("LevelSweep only: degrees the direction advances per level, counter-clockwise (the " +
                 "gradient's t = angle / 360). A full day spans 360 / this levels; level 1 sits at the " +
                 "authored Light Direction above.")]
        [ShowIfEnum(nameof(_timeOfDaySource), (int)TimeOfDaySource.LevelSweep)]
        [SerializeField] private float _degreesPerLevel = 15f;

        [Tooltip("LevelSweep only: seconds the level-up sweep takes to reach the new level's angle " +
                 "(unscaled, so it plays through the transition pause). Keep ~0.1–10.")]
        [ShowIfEnum(nameof(_timeOfDaySource), (int)TimeOfDaySource.LevelSweep)]
        [SerializeField] private float _sweepDuration = 1.5f;

        [Tooltip("LevelSweep only: eases the sweep 0→1 over its duration.")]
        [ShowIfEnum(nameof(_timeOfDaySource), (int)TimeOfDaySource.LevelSweep)]
        [SerializeField] private AnimationCurve _sweepEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Tooltip("The night arc on the direction circle, in degrees: the window runs from Night Start Angle " +
                 "down to Night End Angle (default 315 → 270). While the light's angle sits inside it the " +
                 "game counts as night — double score and the progress-bar night badge. A window that wraps " +
                 "past 0 (end > start) works too.")]
        [SerializeField] [Range(0f, 360f)] private float _nightStartAngle = 315f;

        [SerializeField] [Range(0f, 360f)] private float _nightEndAngle = 270f;

        [Tooltip("Multiplier on GI shadow strength over the direction circle (x = angle/360, matched " +
                 "endpoints for the wrap) — raise toward dusk/night to deepen shadows, keep ~1 at noon. " +
                 "Flat 1 = unchanged. Only applied while Night Mode Enabled.")]
        [SerializeField] private AnimationCurve _shadowStrengthOverAngle = AnimationCurve.Constant(0f, 1f, 1f);

        [Tooltip("Speed multiplier for the time-of-day clock while in the Launch scene (title screen). " +
                 "Reverts to 1× once the player enters Game. E.g. 4 = a 30-min cycle becomes ~7.5 min on the title.")]
        [SerializeField] [Min(0f)] private float _launchSpeedMultiplier = 1f;

        [Tooltip("Angle (degrees) the Realtime clock snaps to on entering Game — ensures the player always " +
                 "starts at a consistent time of day. 135 = peak noon (the canonical upper-left light direction).")]
        [SerializeField] [Range(0f, 360f)] private float _gameStartAngleDegrees = 135f;

        [Tooltip("Seconds the Launch→Game sweep takes to reach the Game Start Angle. " +
                 "Shorter than the level-up sweep for a snappy scene-entry transition.")]
        [SerializeField] [Min(0f)] private float _gameStartSweepSeconds = 1.5f;

        [Header("Bounce Light")]
        [Tooltip("How strongly the shared cloud field gates the bounce light's shadow. 1 = shadow only survives where " +
                 "there's cloud; 0 = cloud ignored. No effect when no cloud field is in the scene.")]
        [Range(0f, 1f)]
        [SerializeField] private float _cloudShadowGate = 1f;

        // ISceneLightSettings
        public Vector2 LightDirection =>
            _lightDirection.sqrMagnitude > 0.0001f ? _lightDirection.normalized : Vector2.up;
        public Color LightColor => EvaluateColor(LightDirection);
        public float Intensity => _intensity;
        public float CloudShadowGate => _cloudShadowGate;
        public AnimationCurve ShieldLossLightVelocityCurve => _shieldLossLightVelocityCurve;

        // ITimeOfDaySettings
        public bool NightModeEnabled => _nightModeEnabled;
        public TimeOfDaySource Source => _timeOfDaySource;
        public float SecondsPerCycle => _secondsPerCycle;
        public float DegreesPerLevel => _degreesPerLevel;
        public float SweepDuration => _sweepDuration;
        public AnimationCurve SweepEase => _sweepEase;
        public float NightStartAngle => _nightStartAngle;
        public float NightEndAngle => _nightEndAngle;
        public AnimationCurve ShadowStrengthOverAngle => _shadowStrengthOverAngle;
        public float LaunchSpeedMultiplier => _launchSpeedMultiplier;
        public float GameStartAngleDegrees => _gameStartAngleDegrees;
        public float GameStartSweepSeconds => _gameStartSweepSeconds;

        public Color EvaluateColor(Vector2 direction) =>
            _lightColorFromDirection ? _lightColorOverDirection.Evaluate(direction.Angle01()) : _lightColor;

        // A believable day/night loop over the direction circle, phased 45° left (+0.125 in t) so bright
        // noon lands on the canonical upper-left light direction (135° = t=0.375): warm dawn up-right
        // (t=0.125), noon upper-left (0.375), sunset down-left (0.625), deep-blue midnight down-right
        // (0.875). The wrap endpoints (t=0 and t=1) share the dusk tone midway between midnight and dawn so
        // the full-circle sweep loops seamlessly.
        private static Gradient CreateDefaultDayNightGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.64f, 0.53f, 0.56f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.68f, 0.45f), 0.125f),
                    new GradientColorKey(Color.white, 0.375f),
                    new GradientColorKey(new Color(1.00f, 0.60f, 0.42f), 0.625f),
                    new GradientColorKey(new Color(0.28f, 0.38f, 0.66f), 0.875f),
                    new GradientColorKey(new Color(0.64f, 0.53f, 0.56f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return gradient;
        }
    }
}
