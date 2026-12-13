using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Holds the balloon an item cover, or a ring, stands round in its slot (<see cref="IWriteableCoverHost" />)
    ///     for as long as the formation stands round it, and lists the covers' balloons for the views
    ///     (<see cref="ICoveredHosts" />). Owned by <see cref="FormationRoster" />, over its formations.
    /// </summary>
    internal sealed class CoverHolds
    {
        private readonly SlotGrid _grid;
        private readonly IReadOnlyList<StandingFormation> _formations;
        private readonly List<CoveredHost> _coveredHosts = new();
        private readonly List<StandingFormation> _heldBefore = new();

        internal IReadOnlyList<CoveredHost> CoveredHosts => _coveredHosts;

        internal CoverHolds(SlotGrid grid, IReadOnlyList<StandingFormation> formations)
        {
            _grid = grid;
            _formations = formations;
        }

        internal void LetHostsGo()
        {
            _heldBefore.Clear();
            for (var i = 0; i < _formations.Count; i++)
            {
                if (_formations[i].Host != null)
                {
                    _heldBefore.Add(_formations[i]);
                    LetHostGo(_formations[i]);
                }
            }
        }

        // Nothing was planned, so every cover holds the balloon it stood round, as a ring holds its centre's.
        internal void HoldHostsAgain()
        {
            for (var i = 0; i < _heldBefore.Count; i++)
            {
                var formation = _heldBefore[i];
                HoldHost(formation, formation.Shape,
                    formation.Shape == FormationShape.Ring ? formation.TurnCentre : formation.HostSlot);
            }

            _heldBefore.Clear();
        }

        // A cover has a host, the balloon the plan just made stands round, and so has a ring with a balloon at its
        // centre: held in its slot from now until the formation lets it go. A cover planned again round the same
        // balloon holds it again at once, so whatever a view hangs on it (its ring of light) carries on.
        internal void HoldHost(StandingFormation formation, FormationShape shape, Vector2Int? centre)
        {
            LetHostGo(formation);
            if (shape is FormationShape.ItemCover or FormationShape.Ring && centre is { } hostSlot
                && !_grid.IsEmpty(hostSlot.x, hostSlot.y) && _grid.At(hostSlot) is IWriteableCoverHost host)
            {
                host.SetHeldByCover(true);
                formation.Host = _grid.At(hostSlot);
                formation.HostSlot = hostSlot;
                formation.HostLit = shape == FormationShape.ItemCover;
                RebuildCoveredHosts();
            }
        }

        // Every way a cover ends for its balloon comes through here, so none leaves a balloon held for good, and
        // the list the views read follows here and nowhere else: whatever the caller does next (plan again,
        // release, nothing), no balloon stays listed that no cover holds.
        internal void LetHostGo(StandingFormation formation)
        {
            if (formation.Host == null)
            {
                return;
            }

            if (formation.Host is IWriteableCoverHost host)
            {
                host.SetHeldByCover(false);
            }

            formation.Host = null;
            RebuildCoveredHosts();
        }

        // Held, a covered balloon leaves its slot only by what takes anchored balloons off the board on purpose:
        // a pop (a hit, an item, a nuke's blast), the level's ascent, a run's clearing. It is gone from its
        // cover then, which stands round nothing until it changes.
        internal void DropHostsThatLeft()
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                var formation = _formations[i];
                if (formation.Host != null && _grid.At(formation.HostSlot) != formation.Host)
                {
                    LetHostGo(formation);
                }
            }
        }

        // The covered balloons are whatever the standing covers hold. Only HoldHost and LetHostGo write a
        // standing formation's host, and each rebuilds this. A ring holds its centre balloon too, but that one is
        // not listed: the list is for the ring of light a cover closes over its balloon, and a ring's own light
        // stays on its unbreakables, with the middle left open (the owner's ask, 2026-11-21).
        private void RebuildCoveredHosts()
        {
            _coveredHosts.Clear();
            for (var i = 0; i < _formations.Count; i++)
            {
                var formation = _formations[i];
                if (formation.Host != null && formation.HostLit)
                {
                    _coveredHosts.Add(new CoveredHost(
                        formation.Host, formation.Id, _grid.IndexToWorldPosition(formation.HostSlot)));
                }
            }
        }
    }
}
