using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Extensions;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Picks the next formation template for the board (@ref plan_formation_catalog). A template matches when
    ///     its scenario and level rules hold and it takes every unbreakable on the board (its total is that count or
    ///     more; exactly that count when none may be called), and when every one of its parts finds a spot on the
    ///     board, in order, each clear of the ones before it. Of those that match, one is picked at random by
    ///     weight, leaving out the template standing now unless nothing else fits. The longer the board has gone
    ///     without growing, and the more of the level is done, the more a template weighs for each unbreakable it
    ///     would add. Its parts are planned with the spot picks the caller gives, so the same template stands somewhere else each time. A template of snakes
    ///     alone is dealt out of the snakes walking instead (<see cref="SnakeDealer" />). Pure: it reads the grid and
    ///     plans, and moves nothing.
    /// </summary>
    internal sealed class TemplateSelector
    {
        private static readonly Func<int, int> Cheapest = _ => 0;
        private readonly FormationPlanner _planner = new();
        private readonly TemplateLayout _layout = new();
        private readonly SnakeDealer _dealer;
        private readonly List<IWriteableFormationMember> _free = new();
        private readonly List<FormationTemplate> _drawable = new();
        private readonly Func<FormationTemplate, float> _weightOf;

        // Set for each pick: the board's count, and how much each unbreakable a template adds multiplies its weight.
        private int _onBoard;
        private float _growthPull;

        internal TemplateSelector()
        {
            _dealer = new SnakeDealer(_planner);
            _weightOf = WeightOf;
        }

        /// <summary>
        ///     Fills <paramref name="planOut" /> with the picked template, every one of
        ///     <paramref name="unbreakables" /> given a slot. False when no template matches.
        ///     <paramref name="pickIndex" /> maps a count n to an index in [0, n), for each part's spot;
        ///     <paramref name="random01" /> picks the template. <paramref name="standing" /> are the formations
        ///     standing now, whose snakes a snakes-only template is dealt from.
        /// </summary>
        internal bool TryPick(
            SlotGrid grid, IReadOnlyList<FormationTemplate> catalog, TemplateQuery query,
            IReadOnlyList<IWriteableFormationMember> unbreakables, IUnbreakableFormationSettings settings,
            Func<int, int> pickIndex, Func<float> random01, TemplatePlan planOut,
            IReadOnlyList<StandingFormation> standing = null)
        {
            _drawable.Clear();
            var standingMatches = false;
            for (var i = 0; i < catalog.Count; i++)
            {
                var template = catalog[i];
                if (!Matches(template, query, unbreakables.Count))
                {
                    continue;
                }

                if (ReferenceEquals(template, query.Standing))
                {
                    standingMatches = true;
                }
                else
                {
                    _drawable.Add(template);
                }
            }

            // Drawn by weight one at a time, each tried on the board and set aside if it doesn't fit: the same odds
            // as a pick among those that fit, without trying them all.
            _onBoard = unbreakables.Count;
            _growthPull = settings.GrowthBias * query.ReshapesWithoutGrowth
                          + settings.CompletionBias * query.Completion;
            while (_drawable.Count > 0)
            {
                var index = Mathf.Max(0, _drawable.PickWeightedIndex(_weightOf, random01()));
                if (TryPlace(grid, _drawable[index], unbreakables, standing, settings, pickIndex, random01, planOut))
                {
                    return true;
                }

                _drawable.RemoveAt(index);
            }

            return standingMatches
                   && TryPlace(grid, query.Standing, unbreakables, standing, settings, pickIndex, random01, planOut);
        }

        /// <summary>Whether <paramref name="template" />'s own rules let it stand with <paramref name="onBoard" /> unbreakables.</summary>
        internal static bool Matches(FormationTemplate template, TemplateQuery query, int onBoard)
        {
            var total = template.Total;
            return template.Weight > 0f
                   && template.Parts.Count > 0
                   && template.Scenarios.Includes(query.ScheduledScenario)
                   && template.DealtOn(query.Level)
                   && total >= onBoard
                   && total - onBoard <= query.MaxCalls;
        }

        // A template's own weight, times the pull toward growth for each unbreakable it adds to the board.
        private float WeightOf(FormationTemplate template)
        {
            return template.Weight * (1f + _growthPull * (template.Total - _onBoard));
        }

        private bool TryPlace(
            SlotGrid grid, FormationTemplate template, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IReadOnlyList<StandingFormation> standing, IUnbreakableFormationSettings settings,
            Func<int, int> pickIndex, Func<float> random01, TemplatePlan plan)
        {
            return SnakeDealer.DealsOnly(template)
                ? _dealer.TryDeal(grid, template, unbreakables, standing, settings, _layout, pickIndex, random01, plan)
                : TryLayEither(grid, template, unbreakables, settings, pickIndex, plan);
        }

        // The cheapest spots are known to fit together when any do; the caller's picks may land a part where a
        // later one finds no room.
        private bool TryLayEither(
            SlotGrid grid, FormationTemplate template, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IUnbreakableFormationSettings settings, Func<int, int> pickIndex, TemplatePlan plan)
        {
            return TryLay(grid, template, unbreakables, settings, pickIndex, plan)
                   || TryLay(grid, template, unbreakables, settings, Cheapest, plan);
        }

        // Plans every part in order, each from the unbreakables the parts before it left free. Fails unless every
        // unbreakable is given a slot.
        private bool TryLay(
            SlotGrid grid, FormationTemplate template, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IUnbreakableFormationSettings settings, Func<int, int> pickIndex, TemplatePlan plan)
        {
            plan.Begin(template);
            _layout.Clear();
            _free.Clear();
            for (var i = 0; i < unbreakables.Count; i++)
            {
                _free.Add(unbreakables[i]);
            }

            var parts = template.Parts;
            for (var p = 0; p < parts.Count; p++)
            {
                var part = plan.Add(parts[p]);
                if (!_planner.TryPlanPart(
                        grid, parts[p], _free, _layout, settings, pickIndex, part.Assignments, part.Called))
                {
                    return false;
                }

                part.Slots.AddRange(_planner.LastSlots);
                part.TurnCentre = _planner.TurnCentre;
                part.CoveredHost = _planner.CoveredHost;
                for (var a = 0; a < part.Assignments.Count; a++)
                {
                    _free.Remove(part.Assignments[a].Member);
                }
            }

            return _free.Count == 0;
        }
    }
}
