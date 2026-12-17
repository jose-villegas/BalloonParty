using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Items;
using BalloonParty.Shared.Extensions;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     Finds where a formation of one shape can stand and which candidate goes to which of its slots.
    ///     Reads the grid only; the caller moves the members. A formation slot must be empty, already hold one
    ///     of the candidates, or hold a balloon that can trade places (<see cref="SnakeWalk.CanPassThrough" />),
    ///     which the caller sends to a slot a member left; so a formation never plans over another formation, and
    ///     a full board doesn't keep the unbreakables apart. Each balloon it moves costs
    ///     <see cref="DisplacedBalloonCost" /> on top of the travel, so a spot with room wins. It never sits in
    ///     the bottom <see cref="IUnbreakableFormationSettings.BottomClearance" /> rows (a horizontal line, the
    ///     bottom <see cref="IUnbreakableFormationSettings.HorizontalBottomClearance" />), and never where it would
    ///     link the board's unbreakables side to side (<see cref="ShotWall" />). Among the spots that fit, the
    ///     planner picks at random among the few with the least total travel. A cover stands round a balloon
    ///     carrying a bomb, a snipe or a lightning, or round a gift balloon, whose spot counts as cheaper
    ///     (<see cref="IUnbreakableFormationSettings.GiftCoverPreference" />).
    /// </summary>
    internal sealed class FormationPlanner
    {
        // A cover is a shield between the cannon and the item: the two slots below it first, then its sides, and
        // only once those are all taken the two above. Six surround it.
        internal const int CoverMembers = 6;
        internal const int CoverMinMembers = 3;

        // A balloon a formation moves out of its way counts as this much travel, so where there is room the
        // formation takes it rather than shuffling the board.
        internal const int DisplacedBalloonCost = 3;

        // The line (FormationSpinner.Axes) a still cross starts from, the south-east one, so its two are the diagonals.
        private const int DiagonalAxis = 1;

        // A propeller's three arms stand a third of a turn apart, a boomerang's two a sixth.
        private const int PropellerArms = 3;
        private const int PropellerArmsApart = 2;
        private const int BoomerangArms = 2;
        private const int BoomerangArmsApart = 1;

        // Hex directions (HexCoordinates.Step) in the order a cover takes them: below, the sides, above. The two
        // orders differ only in which of a pair comes first, so a cover with an odd count tries both.
        private static readonly int[][] CoverOrders =
        {
            new[] { 1, 2, 0, 3, 5, 4 },
            new[] { 2, 1, 3, 0, 4, 5 },
        };

        private readonly List<Vector2Int> _slots = new();
        private readonly List<Vector2Int> _firstCover = new();
        private readonly List<Spot> _spots = new();
        private readonly List<Pair> _pairs = new();
        private readonly List<bool> _candidateUsed = new();
        private readonly List<bool> _slotUsed = new();
        private readonly List<FormationAssignment> _scratch = new();
        private readonly ShotWall _wall = new();
        private readonly List<Vector2Int> _middle = new();
        private readonly List<Vector2Int> _called = new();
        private readonly List<Vector2Int> _sweep = new();

        // Whether the board was walled before this plan; a wall something else made is no reason to stand still.
        private bool _walledBefore;

        // Slots of travel a gift's spot counts as cheaper, for each member of the cover.
        private float _giftPreference;

        // The deepest row a line across the board may lie on: a spinner's centre keeps above it.
        private int _lastFlatRow;

        // While a template's part is planned: what the parts before it hold, whether it continues their tube, and
        // the members its bend's corner adds.
        private TemplateLayout _layout;
        private bool _joined;
        private int _bend;

        // The part being planned: a hinge's swing, a slider's size, axis and travel.
        private FormationPart _part;

        /// <summary>
        ///     The slot of the balloon the last plan's cover stands round; null after any other shape, or a plan that
        ///     found no spot.
        /// </summary>
        internal Vector2Int? CoveredHost { get; private set; }

        /// <summary>
        ///     The slot the last plan's turning shape (<see cref="FormationTurner.TurnsOnBeat" />) turns about: a
        ///     hinge's pivot, a spinning tube's the middle slot of its free line, a ring's centre, any other's middle
        ///     member; null after any other shape, or a plan that found no spot.
        /// </summary>
        internal Vector2Int? TurnCentre { get; private set; }

        /// <summary>
        ///     The direction the last plan's slider first slides in, from the start of its travel; null after any
        ///     other shape, or a plan that found no spot.
        /// </summary>
        internal int? SlideDirection { get; private set; }

        /// <summary>The last plan's slots in the order its shape lays them out; read it before planning again.</summary>
        internal IReadOnlyList<Vector2Int> LastSlots => _slots;

        /// <summary>
        ///     Plans one part of a template: exactly <see cref="FormationPart.Members" /> slots, clear of everything
        ///     the parts before it hold in <paramref name="layout" />, which it then records. The nearest of
        ///     <paramref name="free" /> fill its slots (<paramref name="assignmentsOut" />), as many as it takes; the
        ///     slots left over are for unbreakables called from the spawner (<paramref name="calledOut" />), each
        ///     counting as the rows it rises. A shape that turns also keeps clear every slot it sweeps as it turns, a
        ///     tube needs its middle line open, and a joined tube starts where the last one ends. False when no spot
        ///     fits, or the part asks for a count its shape can't take. A <paramref name="skip" /> past 0 takes the
        ///     spot that many past the cheapest instead of a pick, and is false when there are no more.
        /// </summary>
        internal bool TryPlanPart(
            SlotGrid grid, FormationPart part, IReadOnlyList<IWriteableFormationMember> free, TemplateLayout layout,
            IUnbreakableFormationSettings settings, Func<int, int> pickIndex,
            List<FormationAssignment> assignmentsOut, List<Vector2Int> calledOut, int skip = 0)
        {
            assignmentsOut.Clear();
            calledOut.Clear();
            CoveredHost = null;
            TurnCentre = null;
            SlideDirection = null;
            var shape = part.Shape;
            if (!TakesCount(shape, part.Members) || (part.Joined && !(part.IsTube && layout.LastIsTube)))
            {
                return false;
            }

            var bend = part.Joined ? FormationPart.BendMembers : 0;
            var count = part.Members + bend;

            // A level tube is two rows across the board, kept as high as a row, and so is a slider that sweeps along
            // its rows; a slanted one leaves lanes open, as a diagonal does.
            var isRow = shape is FormationShape.Horizontal or FormationShape.Snake or FormationShape.Tube
                        || (shape == FormationShape.Slider && !part.SlidesDiagonally);
            var clearance = isRow
                ? Mathf.Max(settings.HorizontalBottomClearance, settings.BottomClearance)
                : settings.BottomClearance;
            var lastRow = grid.Rows - 1 - clearance;
            if (lastRow < 0)
            {
                return false;
            }

            _layout = layout;
            _joined = part.Joined;
            _bend = bend;
            _part = part;
            try
            {
                _lastFlatRow = grid.Rows - 1 - Mathf.Max(settings.HorizontalBottomClearance, settings.BottomClearance);
                _giftPreference = Mathf.Max(0f, settings.GiftCoverPreference);
                _wall.Load(grid);
                MoveEarlierParts();
                _walledBefore = _wall.Spans();
                CollectSpots(grid, shape, free, count, lastRow);
                if (_spots.Count == 0)
                {
                    return false;
                }

                if (skip >= _spots.Count)
                {
                    return false;
                }

                _spots.Sort(SpotByCost.Instance);
                var choices = Mathf.Min(_spots.Count, Mathf.Max(1, settings.SpotChoices));
                if (_giftPreference > 0f && _spots[0].Gift)
                {
                    choices = LeadingGiftSpots(choices);
                }

                var chosen = _spots[skip > 0 ? skip : Mathf.Clamp(pickIndex(choices), 0, choices - 1)];
                BuildSlots(grid, shape, chosen.Anchor, count, lastRow, chosen.Variant);
                Assign(free, count, assignmentsOut);
                for (var s = 0; s < _slots.Count; s++)
                {
                    if (!_slotUsed[s])
                    {
                        calledOut.Add(_slots[s]);
                    }
                }

                SetWhatItStandsBy(shape, chosen);
                Record(grid, shape, chosen.Anchor, count, chosen.Variant, assignmentsOut);
                return true;
            }
            finally
            {
                _layout = null;
                _joined = false;
                _bend = 0;
                _part = default;
            }
        }

        // The counts a part's shape can stand in: a ring leaves one of its six open, a spinner has as many on each
        // side of its middle, a hinge is its pivot and one to three out, a cover fits round its host, a tube is two
        // lines, a spinning one of 2 to 4 (longer has room to turn in too few places), a cross two odd diagonals
        // sharing their middle (5, 9, ...), a spinning one only as far out as a spinner reaches, as is a
        // propeller (4 or 7) and a boomerang (3 or 5), each its arms and the member they turn about. A template's count
        // is the catalog's own word: only the wall check keeps a long row from spanning the board.
        internal static bool TakesCount(FormationShape shape, int count)
        {
            return shape switch
            {
                FormationShape.Ring => count >= 2 && count <= FormationRing.MostMembers,
                FormationShape.Spinner => count is FormationSpinner.LeastMembers or FormationSpinner.MostMembers,
                FormationShape.Hinge => count >= FormationHinge.LeastMembers && count <= FormationHinge.MostMembers,
                FormationShape.ItemCover => count >= CoverMinMembers && count <= CoverMembers,
                FormationShape.Tube or FormationShape.SlantedTube => count >= 2 && count % 2 == 0,
                FormationShape.SpinningTube => count >= 4 && count % 2 == 0
                                               && count / 2 <= FormationTube.MostSpinningLength,
                FormationShape.Cross => count >= 5 && (count - 1) % 4 == 0,
                FormationShape.SpinningCross => count >= 5 && (count - 1) % 4 == 0
                                                && ArmOf(shape, count) <= FormationSpinner.Reach,
                FormationShape.Propeller => count >= 4 && (count - 1) % 3 == 0
                                            && ArmOf(shape, count) <= FormationSpinner.Reach,
                FormationShape.Boomerang => count >= 3 && count % 2 == 1
                                            && ArmOf(shape, count) <= FormationSpinner.Reach,
                _ => count >= 1,
            };
        }

        // The host a cover stands round, the centre a turning shape turns about, or the way a slider first goes.
        private void SetWhatItStandsBy(FormationShape shape, Spot chosen)
        {
            if (shape == FormationShape.ItemCover)
            {
                CoveredHost = chosen.Anchor;
            }
            else if (FormationTurner.TurnsOnBeat(shape))
            {
                TurnCentre = chosen.Anchor;
            }
            else if (shape == FormationShape.Slider)
            {
                SlideDirection = FormationSlider.Direction(chosen.Variant);
            }
        }

        // How far out from the middle a spinner's, a cross's, a propeller's or a boomerang's members stand.
        private static int ArmOf(FormationShape shape, int count)
        {
            return shape switch
            {
                FormationShape.Spinner => count / 2,
                FormationShape.Propeller => (count - 1) / 3,
                FormationShape.Boomerang => (count - 1) / 2,
                _ => (count - 1) / 4,
            };
        }

        // The ways a shape turning about a centre can lie: a line or a cross looks the same half a turn round, so
        // three; a propeller a third of a turn round, so two; a boomerang points any of six ways.
        private static int LiesOf(FormationShape shape)
        {
            return shape switch
            {
                FormationShape.Boomerang => HexCoordinates.Directions,
                FormationShape.Propeller => HexCoordinates.Directions / PropellerArms,
                _ => FormationSpinner.Axes,
            };
        }

        // The wall as it will stand once the earlier parts are in: their unbreakables off the slots they leave, onto
        // the slots they take.
        private void MoveEarlierParts()
        {
            for (var i = 0; i < _layout.Left.Count; i++)
            {
                _wall.Set(_layout.Left[i], false);
            }

            for (var i = 0; i < _layout.Taken.Count; i++)
            {
                _wall.Set(_layout.Taken[i], true);
            }
        }

        private void Record(
            SlotGrid grid, FormationShape shape, Vector2Int anchor, int count, int variant,
            IReadOnlyList<FormationAssignment> assignments)
        {
            _layout.Taken.AddRange(_slots);
            for (var i = 0; i < assignments.Count; i++)
            {
                var from = assignments[i].Member.SlotIndex.Value;
                if (from != assignments[i].Target)
                {
                    _layout.Left.Add(from);
                }
            }

            if (shape is FormationShape.Tube or FormationShape.SlantedTube)
            {
                _layout.Kept.AddRange(_middle);
                _layout.SetTube(FormationTube.Direction(shape, variant), _middle);
                return;
            }

            _layout.EndTube();
            if (shape == FormationShape.ItemCover)
            {
                _layout.Kept.Add(anchor);
            }
            else if (shape == FormationShape.Ring)
            {
                _layout.KeepDisc(grid, anchor, 1);
            }
            else if (shape is FormationShape.Spinner or FormationShape.SpinningCross or FormationShape.Propeller
                     or FormationShape.Boomerang)
            {
                _layout.KeepDisc(grid, anchor, ArmOf(shape, count));
            }
            else if (shape == FormationShape.Hinge)
            {
                FormationHinge.Sweep(anchor, variant, _part.Swing, count, _sweep);
                _layout.Kept.AddRange(_sweep);
            }
            else if (shape == FormationShape.SpinningTube)
            {
                _layout.KeepDisc(grid, anchor, FormationTube.SpinReach);
            }
            else if (shape == FormationShape.Slider)
            {
                FormationSlider.Sweep(_slots, FormationSlider.Direction(variant), _part.Swing, _sweep);
                _layout.Kept.AddRange(_sweep);
            }
        }

        private void CollectSpots(
            SlotGrid grid, FormationShape shape, IReadOnlyList<IWriteableFormationMember> candidates, int count,
            int lastRow)
        {
            _spots.Clear();
            for (var col = 0; col < grid.Columns; col++)
            {
                for (var row = 0; row < grid.Rows; row++)
                {
                    CollectSpotsAt(grid, shape, candidates, count, lastRow, new Vector2Int(col, row));
                }
            }
        }

        private void CollectSpotsAt(
            SlotGrid grid, FormationShape shape, IReadOnlyList<IWriteableFormationMember> candidates, int count,
            int lastRow, Vector2Int anchor)
        {
            switch (shape)
            {
                case FormationShape.Ring:
                    CollectRingSpots(grid, candidates, count, lastRow, anchor);
                    break;
                case FormationShape.Spinner:
                case FormationShape.SpinningCross:
                case FormationShape.Propeller:
                case FormationShape.Boomerang:
                    CollectSpinnerSpots(grid, shape, candidates, count, lastRow, anchor);
                    break;
                case FormationShape.Hinge:
                    CollectHingeSpots(grid, candidates, count, lastRow, anchor);
                    break;
                case FormationShape.Tube:
                case FormationShape.SlantedTube:
                    CollectTubeSpots(grid, shape, candidates, count, lastRow, anchor);
                    break;
                case FormationShape.SpinningTube:
                    CollectSpinningTubeSpots(grid, candidates, count, lastRow, anchor);
                    break;
                case FormationShape.Slider:
                    CollectSliderSpots(grid, candidates, count, lastRow, anchor);
                    break;
                case FormationShape.ItemCover:
                    if (IsCoverHost(grid, anchor, out var gift) && !(_layout?.Holds(anchor) ?? false))
                    {
                        CollectCoverSpots(grid, candidates, count, lastRow, anchor, gift);
                    }

                    break;
                default:
                    if (BuildSlots(grid, shape, anchor, count, lastRow, 0))
                    {
                        TryAddSpot(grid, candidates, count, anchor, 0);
                    }

                    break;
            }
        }

        // One spot for each way the tube can run from the anchor.
        private void CollectTubeSpots(
            SlotGrid grid, FormationShape shape, IReadOnlyList<IWriteableFormationMember> candidates, int count,
            int lastRow, Vector2Int anchor)
        {
            for (var variant = 0; variant < FormationTube.Variants(shape); variant++)
            {
                if (BuildSlots(grid, shape, anchor, count, lastRow, variant))
                {
                    TryAddSpot(grid, candidates, count, anchor, variant);
                }
            }
        }

        // One spot for each of the six arcs round a centre: the arc's first slot is the centre's neighbour in the
        // variant's direction, and the rest follow it clockwise.
        private void CollectRingSpots(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count, int lastRow,
            Vector2Int centre)
        {
            if (!FormationRing.IsCentre(grid, centre, lastRow) || !SweepsClear(centre, 1))
            {
                return;
            }

            for (var variant = 0; variant < HexCoordinates.Directions; variant++)
            {
                if (BuildSlots(grid, FormationShape.Ring, centre, count, lastRow, variant))
                {
                    TryAddSpot(grid, candidates, count, centre, variant);
                }
            }
        }

        // One spot for a centre the spinner can turn all the way round: the cheapest of the three lines through
        // it, of a spinning cross's three pairs of them, of a propeller's ways, or of the six ways a boomerang
        // points. One for each would fill the few cheapest spots with one centre's, and the pick among them would
        // nearly always stand the spinner in the same place.
        private void CollectSpinnerSpots(
            SlotGrid grid, FormationShape shape, IReadOnlyList<IWriteableFormationMember> candidates, int count,
            int lastRow, Vector2Int centre)
        {
            var arm = ArmOf(shape, count);
            if (!FormationSpinner.IsCentre(grid, centre, arm, lastRow, _lastFlatRow) || !SweepsClear(centre, arm))
            {
                return;
            }

            var first = _spots.Count;
            for (var axis = 0; axis < LiesOf(shape); axis++)
            {
                if (BuildSlots(grid, shape, centre, count, lastRow, axis))
                {
                    TryAddSpot(grid, candidates, count, centre, axis);
                }
            }

            KeepCheapest(first);
        }

        // One spot for a centre a spinning tube can turn all the way round, as for a spinner's: the cheapest of the
        // three ways its middle line can run through it.
        private void CollectSpinningTubeSpots(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count, int lastRow,
            Vector2Int centre)
        {
            if (!FormationTube.TurnsAbout(grid, centre, count / 2, lastRow, _lastFlatRow, _sweep)
                || !SweepsClear(centre, FormationTube.SpinReach))
            {
                return;
            }

            var first = _spots.Count;
            for (var direction = 0; direction < FormationSpinner.Axes; direction++)
            {
                if (BuildSlots(grid, FormationShape.SpinningTube, centre, count, lastRow, direction)
                    && SpinClear(grid, candidates, centre))
                {
                    TryAddSpot(grid, candidates, count, centre, direction);
                }
            }

            KeepCheapest(first);
        }

        // One spot for each lean and slide direction from the anchor, the block's north-west slot, whose whole
        // travel stays on the board, above the clearance and clear of the parts before it.
        private void CollectSliderSpots(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count, int lastRow,
            Vector2Int anchor)
        {
            for (var variant = 0; variant < FormationSlider.Variants; variant++)
            {
                if (FormationSlider.Takes(variant, _part.Height, _part.SlidesDiagonally)
                    && BuildSlots(grid, FormationShape.Slider, anchor, count, lastRow, variant)
                    && SlideClear(grid, candidates, lastRow, variant))
                {
                    TryAddSpot(grid, candidates, count, anchor, variant);
                }
            }
        }

        // Every slot the block slides through is on the board, above the clearance and none of the parts before
        // it; past its own slots, each is one it can slide into: empty, a balloon it trades places with, or an
        // unbreakable on its way into the template.
        private bool SlideClear(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int lastRow, int variant)
        {
            FormationSlider.Sweep(_slots, FormationSlider.Direction(variant), _part.Swing, _sweep);
            for (var i = 0; i < _sweep.Count; i++)
            {
                var slot = _sweep[i];
                if (!grid.InBounds(slot) || slot.y > lastRow || (_layout != null && _layout.Holds(slot)))
                {
                    return false;
                }

                if (!Holds(_slots, slot) && !SnakeWalk.IsOpen(grid, slot) && !IsCandidateOn(grid, slot, candidates))
                {
                    return false;
                }
            }

            return true;
        }

        // Every slot a spinning tube's walls turn into as it goes round is one it can turn into, as a hinge's arc
        // must be: one blocked from the first beat would stand still till the next reshape.
        private bool SpinClear(SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, Vector2Int centre)
        {
            for (var turn = 1; turn < HexCoordinates.Directions; turn++)
            {
                for (var i = 0; i < _slots.Count; i++)
                {
                    var slot = HexCoordinates.Rotate(_slots[i], centre, turn);
                    if (!Holds(_slots, slot) && !SnakeWalk.IsOpen(grid, slot) && !IsCandidateOn(grid, slot, candidates))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Of the spots added since first, keeps only the cheapest, in first's place.
        private void KeepCheapest(int first)
        {
            for (var i = _spots.Count - 1; i > first; i--)
            {
                if (_spots[i].Cost < _spots[first].Cost)
                {
                    _spots[first] = _spots[i];
                }

                _spots.RemoveAt(i);
            }
        }

        private int LeadingGiftSpots(int among)
        {
            var gifts = 0;
            while (gifts < among && _spots[gifts].Gift)
            {
                gifts++;
            }

            return gifts;
        }

        // One spot per cover order, unless both orders come out the same (an even cover, or one an edge trims).
        private void CollectCoverSpots(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count, int lastRow,
            Vector2Int host, bool gift)
        {
            _firstCover.Clear();
            for (var variant = 0; variant < CoverOrders.Length; variant++)
            {
                if (!BuildSlots(grid, FormationShape.ItemCover, host, count, lastRow, variant))
                {
                    continue;
                }

                if (variant == 0)
                {
                    _firstCover.AddRange(_slots);
                }
                else if (SameSlots(_firstCover, _slots))
                {
                    continue;
                }

                if (TryAddSpot(grid, candidates, count, host, variant) && gift)
                {
                    PreferLastSpot();
                }
            }
        }

        // The spot just added stands round a gift: it counts as cheaper by the preference for each member it takes
        // (an edge may have trimmed it), so a bigger cover is no easier to draw away to an item carrier.
        private void PreferLastSpot()
        {
            var last = _spots.Count - 1;
            var spot = _spots[last];
            spot.Gift = true;
            spot.Cost -= Mathf.RoundToInt(_giftPreference * _scratch.Count);
            _spots[last] = spot;
        }

        private bool TryAddSpot(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count, Vector2Int anchor,
            int variant)
        {
            if (!AllSlotsOpen(grid, candidates, out var displaced) || !FitsTheLayout(grid, candidates))
            {
                return false;
            }

            var cost = Assign(candidates, count, _scratch) + displaced * DisplacedBalloonCost;
            _called.Clear();
            for (var s = 0; s < _slots.Count; s++)
            {
                if (!_slotUsed[s])
                {
                    _called.Add(_slots[s]);
                    cost += grid.Rows - 1 - _slots[s].y;
                }
            }

            if (ClosesWall(_scratch))
            {
                return false;
            }

            _spots.Add(new Spot
            {
                Anchor = anchor,
                Variant = variant,
                Cost = cost,
                Order = _spots.Count,
            });
            return true;
        }

        // One spot for a pivot, as for a spinner's centre: the cheapest of the arcs that start from it, each the line
        // along its start direction. The arc's slots must be clear of the parts before it, as a spinner's disc is.
        private void CollectHingeSpots(
            SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count, int lastRow,
            Vector2Int pivot)
        {
            if (_layout != null && _layout.Holds(pivot))
            {
                return;
            }

            var first = _spots.Count;
            for (var start = 0; start < HexCoordinates.Directions; start++)
            {
                if (FormationHinge.IsPivot(grid, pivot, start, _part.Swing, count, lastRow, _lastFlatRow, _sweep)
                    && ArcClear(grid, candidates, count) && BuildSlots(grid, FormationShape.Hinge, pivot, count, lastRow, start))
                {
                    TryAddSpot(grid, candidates, count, pivot, start);
                }
            }

            KeepCheapest(first);
        }

        // Past the line itself (the sweep's first count - 1 slots), every slot of the arc is one the line can swing
        // into: empty, a balloon it trades places with, or an unbreakable on its way into the template. A hinge can't
        // turn back past the start of its arc, so one blocked there from the first beat would stand still till the
        // next reshape.
        private bool ArcClear(SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, int count)
        {
            for (var i = 0; i < _sweep.Count; i++)
            {
                var slot = _sweep[i];
                if ((_layout != null && _layout.Holds(slot))
                    || (i >= count - 1 && !SnakeWalk.IsOpen(grid, slot) && !IsCandidateOn(grid, slot, candidates)))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsCandidateOn(
            SlotGrid grid, Vector2Int slot, IReadOnlyList<IWriteableFormationMember> candidates)
        {
            var occupant = grid.At(slot);
            for (var i = 0; i < candidates.Count; i++)
            {
                if (ReferenceEquals(candidates[i], occupant))
                {
                    return true;
                }
            }

            return false;
        }

        // A ring or spinner of a template turns through every slot this close to its centre: none of them may be
        // another part's.
        private bool SweepsClear(Vector2Int centre, int radius)
        {
            if (_layout == null)
            {
                return true;
            }

            for (var i = 0; i < _layout.Taken.Count; i++)
            {
                if (HexCoordinates.Distance(_layout.Taken[i], centre) <= radius)
                {
                    return false;
                }
            }

            for (var i = 0; i < _layout.Kept.Count; i++)
            {
                if (HexCoordinates.Distance(_layout.Kept[i], centre) <= radius)
                {
                    return false;
                }
            }

            return true;
        }

        // A template's part stands on no slot an earlier part holds; a tube's middle line, where it is on the board,
        // is open for a ball (nothing static or held, and nothing an earlier part holds but the middle of the tube it
        // joins); a joined tube starts at the end of the tube before it.
        private bool FitsTheLayout(SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates)
        {
            if (_layout == null)
            {
                return true;
            }

            for (var i = 0; i < _slots.Count; i++)
            {
                if (_layout.Holds(_slots[i]))
                {
                    return false;
                }
            }

            return _middle.Count == 0 || MiddleIsOpen(grid, candidates);
        }

        private bool MiddleIsOpen(SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates)
        {
            for (var i = 0; i < _middle.Count; i++)
            {
                var slot = _middle[i];
                if (!grid.InBounds(slot))
                {
                    continue;
                }

                if ((_layout.Holds(slot) && !(_joined && _layout.TubeMiddle.Contains(slot)))
                    || (!SnakeWalk.IsOpen(grid, slot) && !IsCandidate(grid.At(slot), candidates) && !Leaves(slot)))
                {
                    return false;
                }
            }

            return true;
        }

        // False when a joined tube doesn't continue the last one, or runs the same way: a join always bends 60°.
        private bool AddTubeSlots(FormationShape shape, Vector2Int anchor, int count, int variant)
        {
            var direction = FormationTube.Direction(shape, variant);
            if (_joined && direction == _layout.LastTubeDirection)
            {
                return false;
            }

            var length = (count - _bend) / 2;
            FormationTube.AddSlots(anchor, direction, length, _slots);
            FormationTube.AddMiddle(anchor, direction, length, _middle);
            return !_joined || (AddJoinCorner() && _slots.Count == count);
        }

        // A joined tube's middle line runs on from one end of the last tube's: the same slot, or the one beside it.
        // Where the two meet, every slot round the joint that neither tube's lines nor middles hold is a gap in the
        // tunnel's wall, and joins it as a corner slot: none where the tunnel runs straight on, the two at the
        // outer corner where it bends. False when the middles don't meet.
        private bool AddJoinCorner()
        {
            var last = _layout.TubeMiddle;
            for (var a = 0; a < 2; a++)
            {
                var end = a == 0 ? last[0] : last[^1];
                for (var b = 0; b < 2; b++)
                {
                    var start = b == 0 ? _middle[0] : _middle[^1];
                    if (HexCoordinates.Distance(end, start) <= 1)
                    {
                        var tubeSlots = _slots.Count;
                        AddCornerSlots(end, tubeSlots);
                        AddCornerSlots(start, tubeSlots);
                        return true;
                    }
                }
            }

            return false;
        }

        private void AddCornerSlots(Vector2Int joint, int tubeSlots)
        {
            for (var direction = 0; direction < HexCoordinates.Directions; direction++)
            {
                var slot = HexCoordinates.Step(joint, direction);
                if (!Holds(_slots, slot) && !Holds(_middle, slot) && !_layout.TubeMiddle.Contains(slot)
                    && !_layout.Taken.Contains(slot))
                {
                    _slots.Add(slot);
                }
            }
        }

        private static bool SameSlots(IReadOnlyList<Vector2Int> a, IReadOnlyList<Vector2Int> b)
        {
            if (a.Count != b.Count)
            {
                return false;
            }

            for (var i = 0; i < b.Count; i++)
            {
                if (!Holds(a, b[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Holds(IReadOnlyList<Vector2Int> slots, Vector2Int slot)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                if (slots[i] == slot)
                {
                    return true;
                }
            }

            return false;
        }

        // Fills _slots with the shape's slots from anchor (a line's first slot, or the covered item's host).
        // False when a slot falls off the board or into the bottom clearance. A cover skips a neighbour off the
        // board, which the edge already shields, and takes the next in its order (variant picks which).
        private bool BuildSlots(
            SlotGrid grid, FormationShape shape, Vector2Int anchor, int count, int lastRow, int variant)
        {
            _slots.Clear();
            _middle.Clear();
            switch (shape)
            {
                case FormationShape.Horizontal:
                case FormationShape.Snake:
                    for (var i = 0; i < count; i++)
                    {
                        _slots.Add(new Vector2Int(anchor.x + i, anchor.y));
                    }

                    break;

                case FormationShape.DiagonalDownRight:
                case FormationShape.DiagonalDownLeft:
                    var right = shape == FormationShape.DiagonalDownRight;
                    var slot = anchor;
                    for (var i = 0; i < count; i++)
                    {
                        _slots.Add(slot);
                        slot = HexCoordinates.DiagonalDown(slot, right);
                    }

                    break;

                case FormationShape.ItemCover:
                    AddCoverSlots(grid, anchor, count, variant);
                    break;

                case FormationShape.Ring:
                    for (var i = 0; i < count; i++)
                    {
                        _slots.Add(HexCoordinates.Step(anchor, variant + i));
                    }

                    break;

                case FormationShape.Spinner:
                    // The line through the anchor along the variant's axis: as many on one side as on the other.
                    for (var i = -(count / 2); i <= count / 2; i++)
                    {
                        _slots.Add(i < 0
                            ? FormationSpinner.Out(anchor, variant + FormationSpinner.Axes, -i)
                            : FormationSpinner.Out(anchor, variant, i));
                    }

                    break;

                case FormationShape.Propeller:
                    AddArmSlots(anchor, ArmOf(shape, count), variant, PropellerArms, PropellerArmsApart);
                    break;

                case FormationShape.Boomerang:
                    AddArmSlots(anchor, ArmOf(shape, count), variant, BoomerangArms, BoomerangArmsApart);
                    break;

                case FormationShape.Hinge:
                    // The pivot, then the line out from it along the arc's start direction.
                    for (var i = 0; i < count; i++)
                    {
                        _slots.Add(FormationSpinner.Out(anchor, variant, i));
                    }

                    break;

                case FormationShape.Tube:
                case FormationShape.SlantedTube:
                    if (!AddTubeSlots(shape, anchor, count, variant))
                    {
                        return false;
                    }

                    break;

                case FormationShape.Cross:
                    AddCrossSlots(anchor, ArmOf(shape, count), DiagonalAxis);
                    break;

                case FormationShape.SpinningCross:
                    AddCrossSlots(anchor, ArmOf(shape, count), variant);
                    break;

                case FormationShape.SpinningTube:
                    var spinAnchor = FormationTube.AnchorAbout(anchor, variant, count / 2);
                    FormationTube.AddSlots(spinAnchor, variant, count / 2, _slots);
                    FormationTube.AddMiddle(spinAnchor, variant, count / 2, _middle);
                    break;

                case FormationShape.Slider:
                    FormationSlider.AddSlots(anchor, _part.Length, _part.Height, FormationSlider.Lean(variant), _slots);
                    break;
            }

            // A part's slots are its full count: a cover an edge trims is another template's.
            if (_slots.Count < count)
            {
                return false;
            }

            return AllAboveTheClearance(grid, lastRow);
        }

        private bool AllAboveTheClearance(SlotGrid grid, int lastRow)
        {
            for (var i = 0; i < _slots.Count; i++)
            {
                if (!grid.InBounds(_slots[i]) || _slots[i].y > lastRow)
                {
                    return false;
                }
            }

            return true;
        }

        // The member turned about, then arms arms of arm members each, the first along variant and each next apart
        // sixths of a turn clockwise of the one before.
        private void AddArmSlots(Vector2Int centre, int arm, int variant, int arms, int apart)
        {
            _slots.Add(centre);
            for (var a = 0; a < arms; a++)
            {
                for (var i = 1; i <= arm; i++)
                {
                    _slots.Add(FormationSpinner.Out(centre, variant + (a * apart), i));
                }
            }
        }

        // The line through the shared middle along axis from end to end, then the arms of the next line clockwise.
        private void AddCrossSlots(Vector2Int middle, int arm, int axis)
        {
            for (var i = -arm; i <= arm; i++)
            {
                _slots.Add(i < 0
                    ? FormationSpinner.Out(middle, axis + FormationSpinner.Axes, -i)
                    : FormationSpinner.Out(middle, axis, i));
            }

            for (var i = 1; i <= arm; i++)
            {
                _slots.Add(FormationSpinner.Out(middle, axis + 1 + FormationSpinner.Axes, i));
                _slots.Add(FormationSpinner.Out(middle, axis + 1, i));
            }
        }

        private void AddCoverSlots(SlotGrid grid, Vector2Int host, int count, int variant)
        {
            var order = CoverOrders[variant];
            for (var i = 0; i < order.Length && _slots.Count < count; i++)
            {
                var neighbour = HexCoordinates.Step(host, order[i]);
                if (grid.InBounds(neighbour))
                {
                    _slots.Add(neighbour);
                }
            }
        }

        // Tries the plan on the wall: every member off its slot, onto its target, then back.
        private bool ClosesWall(IReadOnlyList<FormationAssignment> assignments)
        {
            if (_walledBefore)
            {
                return false;
            }

            Move(assignments, toTargets: true);
            SetCalled(true);
            var closes = _wall.Spans();
            SetCalled(false);
            Move(assignments, toTargets: false);
            return closes;
        }

        // An unbreakable called for a slot comes from below the board: it only ever adds to the wall.
        private void SetCalled(bool walls)
        {
            for (var i = 0; i < _called.Count; i++)
            {
                _wall.Set(_called[i], walls);
            }
        }

        private void Move(IReadOnlyList<FormationAssignment> assignments, bool toTargets)
        {
            for (var i = 0; i < assignments.Count; i++)
            {
                var a = assignments[i];
                _wall.Set(toTargets ? a.Member.SlotIndex.Value : a.Target, false);
            }

            for (var i = 0; i < assignments.Count; i++)
            {
                var a = assignments[i];
                _wall.Set(toTargets ? a.Target : a.Member.SlotIndex.Value, true);
            }
        }

        // displaced: the balloons on the slots, which trade places with the members.
        private bool AllSlotsOpen(SlotGrid grid, IReadOnlyList<IWriteableFormationMember> candidates, out int displaced)
        {
            displaced = 0;
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (grid.IsEmpty(slot.x, slot.y))
                {
                    continue;
                }

                var occupant = grid.At(slot);
                if (IsCandidate(occupant, candidates) || Leaves(slot))
                {
                    continue;
                }

                if (!SnakeWalk.CanPassThrough(occupant))
                {
                    return false;
                }

                displaced++;
            }

            return true;
        }

        // An unbreakable an earlier part of the template takes away from its slot.
        private bool Leaves(Vector2Int slot)
        {
            return _layout != null && _layout.Left.Contains(slot);
        }

        private static bool IsCandidate(IWriteableSlotActor occupant, IReadOnlyList<IWriteableFormationMember> candidates)
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                if (ReferenceEquals(candidates[i], occupant))
                {
                    return true;
                }
            }

            return false;
        }

        // What a cover stands round. Of the items only those that hit hard are worth shielding: a bomb, a snipe
        // and a lightning. A gift is any reward balloon, the nuke too: each is something the player wants to reach.
        // Only a balloon the cover can hold in its slot, and one no other cover holds already: the members stand
        // right beside it, and that is a cover only while it stays between them.
        private static bool IsCoverHost(SlotGrid grid, Vector2Int slot, out bool gift)
        {
            gift = false;
            if (grid.IsEmpty(slot.x, slot.y))
            {
                return false;
            }

            var actor = grid.At(slot);
            if (actor is not IWriteableCoverHost { HeldByCover: false })
            {
                return false;
            }

            if (actor is IBalloonModel { TypeName: var type } && type.IsReward())
            {
                gift = true;
                return true;
            }

            return actor is IHasItemSlot host
                   && host.Item.Value is ItemType.Bomb or ItemType.Snipe or ItemType.Lightning;
        }

        // Nearest pair first: a candidate already standing on a formation slot always keeps it (distance
        // 0), so no member ever moves into a slot another member still holds. Returns the total travel.
        private int Assign(
            IReadOnlyList<IWriteableFormationMember> candidates, int count, List<FormationAssignment> assignmentsOut)
        {
            assignmentsOut.Clear();
            _pairs.Clear();
            _candidateUsed.Clear();
            _slotUsed.Clear();

            for (var c = 0; c < candidates.Count; c++)
            {
                _candidateUsed.Add(false);
                var from = candidates[c].SlotIndex.Value;
                for (var s = 0; s < _slots.Count; s++)
                {
                    _pairs.Add(new Pair { Candidate = c, Slot = s, Distance = HexCoordinates.Distance(from, _slots[s]) });
                }
            }

            for (var s = 0; s < _slots.Count; s++)
            {
                _slotUsed.Add(false);
            }

            _pairs.Sort(PairByDistance.Instance);

            var cost = 0;
            for (var i = 0; i < _pairs.Count && assignmentsOut.Count < count; i++)
            {
                var pair = _pairs[i];
                if (_candidateUsed[pair.Candidate] || _slotUsed[pair.Slot])
                {
                    continue;
                }

                _candidateUsed[pair.Candidate] = true;
                _slotUsed[pair.Slot] = true;
                cost += pair.Distance;
                assignmentsOut.Add(new FormationAssignment(candidates[pair.Candidate], _slots[pair.Slot]));
            }

            return cost;
        }

        private struct Spot
        {
            public Vector2Int Anchor;
            public int Variant;
            public int Cost;
            public int Order;

            // A cover's spot round a gift balloon, its cost already less the preference.
            public bool Gift;
        }

        private struct Pair
        {
            public int Candidate;
            public int Slot;
            public int Distance;
        }

        // Cached comparers: List.Sort(Comparison) wraps the delegate in a new comparer on every call.
        private sealed class SpotByCost : IComparer<Spot>
        {
            internal static readonly SpotByCost Instance = new();

            public int Compare(Spot a, Spot b)
            {
                return a.Cost != b.Cost ? a.Cost - b.Cost : a.Order - b.Order;
            }
        }

        // Nearest pairs first; ties keep candidate then slot order so a plan is deterministic.
        private sealed class PairByDistance : IComparer<Pair>
        {
            internal static readonly PairByDistance Instance = new();

            public int Compare(Pair a, Pair b)
            {
                return a.Distance != b.Distance ? a.Distance - b.Distance
                    : a.Candidate != b.Candidate ? a.Candidate - b.Candidate
                    : a.Slot - b.Slot;
            }
        }
    }
}
