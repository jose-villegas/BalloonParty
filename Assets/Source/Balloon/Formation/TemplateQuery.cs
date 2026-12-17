using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     What a reshape asks of the catalog: the level's scheduled scenario (not its backdrop, which a bonus level
    ///     draws over it) and the level, the most unbreakables it may call from the spawner, the template standing
    ///     now, which the pick leaves out unless nothing else fits, and what favours the templates that grow the board:
    ///     how many reshapes in a row have left it no bigger, and how much of the level is done, 0 to 1. Whether a
    ///     template that moves has been picked on the level yet: until one has, the pick leans toward them.
    /// </summary>
    internal readonly struct TemplateQuery
    {
        internal readonly ScenarioKind ScheduledScenario;
        internal readonly int Level;
        internal readonly int MaxCalls;
        internal readonly FormationTemplate Standing;
        internal readonly int ReshapesWithoutGrowth;
        internal readonly float Completion;
        internal readonly bool MovedThisLevel;

        internal TemplateQuery(
            ScenarioKind scheduledScenario, int level, int maxCalls, FormationTemplate standing,
            int reshapesWithoutGrowth = 0, float completion = 0f, bool movedThisLevel = false)
        {
            ScheduledScenario = scheduledScenario;
            Level = level;
            MaxCalls = maxCalls;
            Standing = standing;
            ReshapesWithoutGrowth = reshapesWithoutGrowth;
            Completion = completion;
            MovedThisLevel = movedThisLevel;
        }
    }
}
