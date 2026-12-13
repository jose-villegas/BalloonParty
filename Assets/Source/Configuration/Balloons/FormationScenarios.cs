using System;
using BalloonParty.Configuration.Level;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>The scenarios a formation template may stand in: one bit per scheduled <see cref="ScenarioKind" />.</summary>
    [Flags]
    internal enum FormationScenarios
    {
        None = 0,
        Sky = 1 << (int)ScenarioKind.Sky,
        Meadow = 1 << (int)ScenarioKind.Ground,
        Water = 1 << (int)ScenarioKind.Water,
    }

    internal static class FormationScenariosExtensions
    {
        internal static bool Includes(this FormationScenarios scenarios, ScenarioKind scenario)
        {
            return ((int)scenarios & 1 << (int)scenario) != 0;
        }
    }
}
