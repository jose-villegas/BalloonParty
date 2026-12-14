using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     What a reshape asks of the catalog: the level's scheduled scenario (not its backdrop, which a bonus level
    ///     draws over it) and the level, the most unbreakables it may call from the spawner, the template standing
    ///     now, which the pick leaves out unless nothing else fits, and how many reshapes in a row have left the board
    ///     no bigger, which favours the templates that grow it.
    /// </summary>
    internal readonly struct TemplateQuery
    {
        internal readonly ScenarioKind ScheduledScenario;
        internal readonly int Level;
        internal readonly int MaxCalls;
        internal readonly FormationTemplate Standing;
        internal readonly int ReshapesWithoutGrowth;

        internal TemplateQuery(
            ScenarioKind scheduledScenario, int level, int maxCalls, FormationTemplate standing,
            int reshapesWithoutGrowth = 0)
        {
            ScheduledScenario = scheduledScenario;
            Level = level;
            MaxCalls = maxCalls;
            Standing = standing;
            ReshapesWithoutGrowth = reshapesWithoutGrowth;
        }
    }
}
