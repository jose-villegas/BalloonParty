using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>
    ///     The blue light ring around unbreakables in formation (<c>Balloon/View/FormationGlowView</c>): a ring
    ///     round each member that merges with its neighbours' like metaballs, lit only as members draw close.
    /// </summary>
    public interface IFormationGlowSettings
    {
        bool Enabled { get; }

        /// <summary>World radius of a lone member's ring.</summary>
        float RingRadius { get; }

        /// <summary>World reach of a member's field: past it, it adds nothing. Two rings join closer than about 2.5 ring radii apart at a reach of 2.</summary>
        float Reach { get; }

        /// <summary>World half-width of the ring's line of light.</summary>
        float RingWidth { get; }

        /// <summary>How strongly the inside of a ring is lit, against its line.</summary>
        float Fill { get; }

        /// <summary>Brightness over the palette blue; above 1 the ring blooms.</summary>
        float HdrBoost { get; }

        /// <summary>A member gliding in, this close to another (world units), glows fully, as one standing does.</summary>
        float FullDistance { get; }

        /// <summary>A member gliding in, this far from every other of its formation, glows not at all.</summary>
        float FadeDistance { get; }

        /// <summary>
        ///     Seconds a ring takes to dissolve once its member is disconnected (out of formation, popped or
        ///     cleared), and to dissolve in once it's connected.
        /// </summary>
        float DissolveSeconds { get; }

        /// <summary>Grains per world unit of the noise a dissolving ring erodes along.</summary>
        float DissolveNoiseScale { get; }

        /// <summary>
        ///     How strongly a fully lit group of rings lights the scene round it, through the scene-light field, in
        ///     the formation blue. 0 casts none.
        /// </summary>
        float LightIntensity { get; }

        /// <summary>World reach of that light, from the line between the group's two members furthest apart.</summary>
        float LightRadius { get; }

        /// <summary>How fast that light falls off toward its reach: 1 is a straight ramp, higher keeps it closer in.</summary>
        float LightFalloffPower { get; }

        string SortingLayerName { get; }

        int SortingOrder { get; }

        /// <summary><c>BalloonParty/Sprite/FormationGlow</c>, referenced so builds keep it.</summary>
        Shader Shader { get; }
    }
}
