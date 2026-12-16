using System;
using UnityEngine;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>
    ///     A light's colour, and the tag a shader can tell it by to leave it out (a lamp that shouldn't light itself).
    ///     The default has neither: a light in the main light's colour.
    /// </summary>
    internal readonly struct LightTint : IEquatable<LightTint>
    {
        internal const int TagCount = 16;

        private readonly Color _color;
        private readonly int _slot;

        internal Color Color => _color;

        /// <summary>False when the light takes the main light's colour.</summary>
        internal bool HasColor => _color.a > 0f;

        /// <summary>0 to 15, or -1 for none.</summary>
        internal int Tag => _slot - 1;

        /// <param name="tag">0 to 15; anything else means none.</param>
        internal LightTint(Color color, int tag = -1)
        {
            _color = new Color(color.r, color.g, color.b, 1f);
            _slot = tag >= 0 && tag < TagCount ? tag + 1 : 0;
        }

        public bool Equals(LightTint other)
        {
            return _color.Equals(other._color) && _slot == other._slot;
        }

        public override bool Equals(object obj)
        {
            return obj is LightTint other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_color, _slot);
        }
    }
}
