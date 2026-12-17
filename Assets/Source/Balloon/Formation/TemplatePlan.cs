using System.Collections.Generic;
using BalloonParty.Configuration.Balloons;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>A template picked for the board, each of its parts planned (<see cref="TemplateSelector" />).</summary>
    internal sealed class TemplatePlan
    {
        private readonly List<PartPlan> _parts = new();

        internal FormationTemplate Template { get; private set; }
        internal int PartCount { get; private set; }

        /// <summary>The unbreakables the plan calls from the spawner, over all its parts.</summary>
        internal int CalledCount
        {
            get
            {
                var called = 0;
                for (var i = 0; i < PartCount; i++)
                {
                    called += _parts[i].Called.Count;
                }

                return called;
            }
        }

        internal PartPlan Part(int index)
        {
            return _parts[index];
        }

        internal void Begin(FormationTemplate template)
        {
            Template = template;
            PartCount = 0;
        }

        internal PartPlan Add(FormationPart part)
        {
            if (PartCount == _parts.Count)
            {
                _parts.Add(new PartPlan());
            }

            var plan = _parts[PartCount++];
            plan.Part = part;
            plan.Slots.Clear();
            plan.Assignments.Clear();
            plan.Called.Clear();
            plan.TurnCentre = null;
            plan.CoveredHost = null;
            plan.SlideDirection = null;
            plan.Predecessor = null;
            plan.Heading = null;
            return plan;
        }
    }
}
