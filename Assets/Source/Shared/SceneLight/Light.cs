using UnityEngine;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>
    ///     One light a caller owns and turns on and off in <see cref="SceneLightFieldService" />. Lights are state, not
    ///     events: register it to turn it on, dispose the registration to turn it off, and set these properties while it
    ///     is on: the field draws itself again when one has changed. It has no decay of its own; a fade is the caller
    ///     animating <see cref="Intensity" />.
    /// </summary>
    internal sealed class Light
    {
        internal const float DefaultRadius = 1.5f;
        internal const float DefaultIntensity = 2f;
        internal const float DefaultFalloffPower = 2f;

        private Vector3 _position;
        private Vector3 _endPosition;
        private float _radius;
        private float _endRadius;
        private float _intensity;
        private float _falloffPower;
        private int _paletteIndex;

        /// <summary>Where the light is in the world: the centre of a point light, one end of a beam.</summary>
        internal Vector3 Position
        {
            get => _position;
            set
            {
                if (_position != value)
                {
                    _position = value;
                    Version++;
                }
            }
        }

        /// <summary>A beam's other end; the same as <see cref="Position" /> for a point light.</summary>
        internal Vector3 EndPosition
        {
            get => _endPosition;
            set
            {
                if (_endPosition != value)
                {
                    _endPosition = value;
                    Version++;
                }
            }
        }

        /// <summary>How far the light reaches: a point light's radius, or a beam's half-width at
        /// <see cref="Position" />.</summary>
        internal float Radius
        {
            get => _radius;
            set => Set(ref _radius, value);
        }

        /// <summary>A beam's half-width at <see cref="EndPosition" />: apart from <see cref="Radius" /> it tapers the
        /// beam, the width running evenly from one to the other.</summary>
        internal float EndRadius
        {
            get => _endRadius;
            set => Set(ref _endRadius, value);
        }

        /// <summary>How much light it adds at its centre or along its axis.</summary>
        internal float Intensity
        {
            get => _intensity;
            set => Set(ref _intensity, value);
        }

        /// <summary>The falloff's exponent, (1 - distance / radius) ^ power: 1 is a straight line, higher is tighter
        /// with a longer tail.</summary>
        internal float FalloffPower
        {
            get => _falloffPower;
            set => Set(ref _falloffPower, value);
        }

        /// <summary>The palette colour the light has; -1 for the main light's colour.</summary>
        internal int PaletteIndex
        {
            get => _paletteIndex;
            set
            {
                if (_paletteIndex != value)
                {
                    _paletteIndex = value;
                    Version++;
                }
            }
        }

        /// <summary>Goes up with every change, so the field can tell it has something to draw.</summary>
        internal int Version { get; private set; }

        internal Light(Vector3 position, float radius = DefaultRadius, float intensity = DefaultIntensity,
            int paletteIndex = -1, float falloffPower = DefaultFalloffPower)
        {
            _position = position;
            _endPosition = position;
            _radius = radius;
            _endRadius = radius;
            _intensity = intensity;
            _falloffPower = falloffPower;
            _paletteIndex = paletteIndex;
        }

        /// <summary>A beam between two world points, <paramref name="radius" /> its half-width, bright along its axis and
        /// fading to the sides. <paramref name="endRadius" /> tapers it.</summary>
        internal static Light Segment(Vector3 start, Vector3 end, float radius = DefaultRadius,
            float intensity = DefaultIntensity, int paletteIndex = -1, float falloffPower = DefaultFalloffPower,
            float? endRadius = null)
        {
            return new Light(start, radius, intensity, paletteIndex, falloffPower)
            {
                EndPosition = end,
                EndRadius = endRadius ?? radius
            };
        }

        private void Set(ref float field, float value)
        {
            if (!field.Equals(value))
            {
                field = value;
                Version++;
            }
        }
    }
}
