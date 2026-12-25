using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Balloon.View
{
    /// <summary>A balloon that can light the formation glow: an unbreakable's formation look.</summary>
    internal interface IFormationGlowSource
    {
        /// <summary>World centre of the balloon.</summary>
        Vector2 GlowCentre { get; }

        /// <summary>Whether it is in a formation now, gliding to its slot or there.</summary>
        bool GlowsInFormation { get; }

        /// <summary>
        ///     Whether it stands in its formation, or steps or turns with it: its ring is whole wherever its fellows
        ///     are. While it glides in, its ring lights by how close they are.
        /// </summary>
        bool StandsInFormation { get; }

        /// <summary>
        ///     Which formation it is in, or was last (<c>IFormationMember.FormationId</c>): its fellows light it as
        ///     it glides in, and it casts its light with theirs.
        /// </summary>
        int GlowFormation { get; }

        /// <summary>
        ///     Which outline its ring is part of, or was last (<c>IFormationMember.OutlineId</c>): rings join only
        ///     with the rings of their own outline.
        /// </summary>
        int GlowOutline { get; }
    }

    /// <summary>
    ///     The balloons that can light the formation glow, each in from its bind until its despawn. Each spawn is its
    ///     own entry, so the ring a despawned balloon leaves dissolving is never taken over by the same pooled look
    ///     spawning again.
    /// </summary>
    internal sealed class FormationGlowSources
    {
        private readonly List<IFormationGlowSource> _sources = new();

        internal IReadOnlyList<IFormationGlowSource> All => _sources;

        internal IDisposable Add(IFormationGlowSource source)
        {
            var registration = new Registration(source, _sources);
            _sources.Add(registration);
            return registration;
        }

        private sealed class Registration : IFormationGlowSource, IDisposable
        {
            private readonly IFormationGlowSource _source;
            private readonly List<IFormationGlowSource> _sources;

            public Vector2 GlowCentre => _source.GlowCentre;
            public bool GlowsInFormation => _source.GlowsInFormation;
            public bool StandsInFormation => _source.StandsInFormation;
            public int GlowFormation => _source.GlowFormation;
            public int GlowOutline => _source.GlowOutline;

            internal Registration(IFormationGlowSource source, List<IFormationGlowSource> sources)
            {
                _source = source;
                _sources = sources;
            }

            public void Dispose()
            {
                _sources.Remove(this);
            }
        }
    }
}
