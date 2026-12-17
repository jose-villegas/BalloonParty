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
    ///     would add. Until a template that moves has been picked on the level, the more of the level is done the
    ///     more those that move weigh, and from <see cref="IUnbreakableFormationSettings.MovingGuaranteedFrom" />
    ///     of it they are drawn first, the rest only if none fits. Its parts are planned with the spot picks the caller gives, so the same template stands somewhere else each time. A template of snakes
    ///     alone is dealt out of the snakes walking instead (<see cref="SnakeDealer" />). Pure: it reads the grid and
    ///     plans, and moves nothing.
    /// </summary>
    internal sealed class TemplateSelector
    {
        // How many spots past the cheapest a tunnel's first tube is tried on before the template is given up.
        private const int TunnelRetries = 16;

        private static readonly Func<int, int> Cheapest = _ => 0;
        private readonly FormationPlanner _planner = new();
        private readonly TemplateLayout _layout = new();
        private readonly SnakeDealer _dealer;
        private readonly List<IWriteableFormationMember> _free = new();
        private readonly List<FormationTemplate> _drawable = new();
        private readonly List<FormationTemplate> _pool = new();
        private readonly Func<FormationTemplate, float> _weightOf;

        // Set for each pick: the board's count, how much each unbreakable a template adds multiplies its weight,
        // and how much more a template that moves weighs.
        private int _onBoard;
        private float _growthPull;
        private float _movingPull;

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

            _onBoard = unbreakables.Count;
            _growthPull = settings.GrowthBias * query.ReshapesWithoutGrowth
                          + settings.CompletionBias * query.Completion;
            _movingPull = query.MovedThisLevel ? 0f : settings.MovingPity * query.Completion;

            // Past the guarantee a template that moves goes first; the rest only when none of those fits.
            if (MovingDue(query, settings) && TryDraw(true, grid, unbreakables, standing, settings, pickIndex,
                    random01, planOut))
            {
                return true;
            }

            if (TryDraw(false, grid, unbreakables, standing, settings, pickIndex, random01, planOut))
            {
                return true;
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

        private static bool MovingDue(TemplateQuery query, IUnbreakableFormationSettings settings)
        {
            var from = settings.MovingGuaranteedFrom;
            return !query.MovedThisLevel && from > 0f && query.Completion >= from;
        }

        // A template's own weight, times the pull toward growth for each unbreakable it adds to the board, and the
        // pull toward one that moves.
        private float WeightOf(FormationTemplate template)
        {
            var weight = template.Weight * (1f + _growthPull * (template.Total - _onBoard));
            return template.Moves ? weight * (1f + _movingPull) : weight;
        }

        // Drawn by weight one at a time, each tried on the board and set aside if it doesn't fit: the same odds as a
        // pick among those that fit, without trying them all. With movingOnly, only the templates that move.
        private bool TryDraw(
            bool movingOnly, SlotGrid grid, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IReadOnlyList<StandingFormation> standing, IUnbreakableFormationSettings settings,
            Func<int, int> pickIndex, Func<float> random01, TemplatePlan planOut)
        {
            _pool.Clear();
            for (var i = 0; i < _drawable.Count; i++)
            {
                if (!movingOnly || _drawable[i].Moves)
                {
                    _pool.Add(_drawable[i]);
                }
            }

            while (_pool.Count > 0)
            {
                var index = Mathf.Max(0, _pool.PickWeightedIndex(_weightOf, random01()));
                if (TryPlace(grid, _pool[index], unbreakables, standing, settings, pickIndex, random01, planOut))
                {
                    return true;
                }

                _pool.RemoveAt(index);
            }

            return false;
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

        // The caller's picks may land a part where a later one finds no room, so the cheapest spots are tried
        // next. A tunnel's first tube may stand where the tube joined to it can't bend, cheapest or not: it is
        // tried on its next spots in turn, up to TunnelRetries of them.
        private bool TryLayEither(
            SlotGrid grid, FormationTemplate template, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IUnbreakableFormationSettings settings, Func<int, int> pickIndex, TemplatePlan plan)
        {
            if (TryLay(grid, template, unbreakables, settings, pickIndex, plan)
                || TryLay(grid, template, unbreakables, settings, Cheapest, plan))
            {
                return true;
            }

            for (var skip = 1; skip <= TunnelRetries && HasJoin(template); skip++)
            {
                if (TryLay(grid, template, unbreakables, settings, Cheapest, plan, skip))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasJoin(FormationTemplate template)
        {
            for (var p = 0; p < template.Parts.Count; p++)
            {
                if (template.Parts[p].Joined)
                {
                    return true;
                }
            }

            return false;
        }

        // Plans every part in order, each from the unbreakables the parts before it left free. Fails unless every
        // unbreakable is given a slot. The first tube of a tunnel takes the spot tunnelSkip past the cheapest.
        private bool TryLay(
            SlotGrid grid, FormationTemplate template, IReadOnlyList<IWriteableFormationMember> unbreakables,
            IUnbreakableFormationSettings settings, Func<int, int> pickIndex, TemplatePlan plan, int tunnelSkip = 0)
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
                var startsTunnel = p + 1 < parts.Count && parts[p + 1].Joined && !parts[p].Joined;
                if (!_planner.TryPlanPart(
                        grid, parts[p], _free, _layout, settings, pickIndex, part.Assignments, part.Called,
                        startsTunnel ? tunnelSkip : 0))
                {
                    return false;
                }

                part.Slots.AddRange(_planner.LastSlots);
                part.TurnCentre = _planner.TurnCentre;
                part.CoveredHost = _planner.CoveredHost;
                part.SlideDirection = _planner.SlideDirection;
                for (var a = 0; a < part.Assignments.Count; a++)
                {
                    _free.Remove(part.Assignments[a].Member);
                }
            }

            return _free.Count == 0;
        }
    }
}
