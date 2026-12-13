using System.Collections.Generic;
using BalloonParty.Balloon.Formation;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using NSubstitute;

namespace BalloonParty.Tests.Balloon
{
    // The catalog, template and part builders the formation fixtures share, used with `using static`. Templates
    // here are dealt from level 1 at weight 1, in the sky and the water, unless a test says otherwise.
    internal static class FormationTestCatalog
    {
        public static void Catalog(this IUnbreakableFormationSettings settings, params FormationTemplate[] templates)
        {
            settings.Templates.Returns((IReadOnlyList<FormationTemplate>)templates);
        }

        public static FormationTemplate Template(string name, params FormationPart[] parts)
        {
            return Template(name, FormationScenarios.Sky | FormationScenarios.Water, 1, parts);
        }

        public static FormationTemplate Template(
            string name, FormationScenarios scenarios, int fromLevel, params FormationPart[] parts)
        {
            return new FormationTemplate(name, scenarios, fromLevel, 1f, parts);
        }

        public static FormationPart Part(FormationShape shape, int length)
        {
            return new FormationPart(shape, length);
        }
    }
}
