using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Grid;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     The formations standing on the board and who is in them: hands out formation objects and ids, keeps the
    ///     flat list of every member, the members still on their way into a formation (called from the spawner, or
    ///     dealt to another snake), and lets a formation's members go when it ends or they leave the board. Owned by
    ///     <see cref="UnbreakableFormationService" />.
    /// </summary>
    internal sealed class FormationRoster
    {
        private static readonly Predicate<StandingFormation> OfUnbreakables = formation => !formation.Armoured;
        private static readonly Predicate<IWriteableFormationMember> Landed = member => member.IsStable.Value;

        private readonly SlotGrid _grid;
        private readonly List<IWriteableFormationMember> _members = new();
        private readonly List<StandingFormation> _formations = new();
        private readonly List<StandingFormation> _spareFormations = new();
        private readonly Dictionary<IWriteableFormationMember, StandingFormation> _formationOf = new();
        // Members on their way into a formation, called from the spawner or dealt to another snake: they may still
        // be rising or gliding to their slots.
        private readonly HashSet<IWriteableFormationMember> _arriving = new();

        // The last id handed out; each formation taken up gets the next, and so does each further wall of a tunnel.
        private int _lastFormationId;

        internal IReadOnlyList<IWriteableFormationMember> Members => _members;
        internal IReadOnlyList<StandingFormation> Formations => _formations;
        internal CoverHolds Covers { get; }

        // Counts the cycles' arrangements, so a step in the same balance can skip the formations arranged in it.
        internal int ArrangePass { get; private set; }

        internal FormationRoster(SlotGrid grid)
        {
            _grid = grid;
            Covers = new CoverHolds(grid, _formations);
        }

        internal void NextPass()
        {
            ArrangePass++;
        }

        internal StandingFormation ToughSnake()
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                if (_formations[i].Armoured)
                {
                    return _formations[i];
                }
            }

            return null;
        }

        internal bool HasShape(FormationShape shape)
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                if (_formations[i].Shape == shape && !_formations[i].Armoured)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a formation stands that the turner moves on the beat (<see cref="FormationTurner.MovesOnBeat" />).</summary>
        internal bool HasBeatMover()
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                if (FormationTurner.MovesOnBeat(_formations[i].Shape) && !_formations[i].Armoured)
                {
                    return true;
                }
            }

            return false;
        }

        internal bool InFormation(IWriteableFormationMember member)
        {
            return _formationOf.ContainsKey(member);
        }

        internal void Enlist(IWriteableFormationMember member, StandingFormation formation)
        {
            _formationOf[member] = formation;
        }

        internal void Add(StandingFormation formation)
        {
            _formations.Add(formation);
        }

        // Releases the formation and takes it out of the list.
        internal void Disband(StandingFormation formation)
        {
            Release(formation);
            _formations.Remove(formation);
        }

        // Takes every unbreakable formation off the list into retiring, its members out of it, so a template's parts
        // can take the formation objects over in order; the tough snake stands.
        internal void TakeApartUnbreakables(List<StandingFormation> retiring)
        {
            for (var i = 0; i < _formations.Count; i++)
            {
                if (!_formations[i].Armoured)
                {
                    retiring.Add(_formations[i]);
                    var members = _formations[i].MemberList;
                    for (var m = 0; m < members.Count; m++)
                    {
                        _formationOf.Remove(members[m]);
                    }

                    members.Clear();
                }
            }

            _formations.RemoveAll(OfUnbreakables);
        }

        internal void AddArriving(IWriteableFormationMember member)
        {
            _arriving.Add(member);
        }

        internal void ForgetLanded()
        {
            _arriving.RemoveWhere(Landed);
        }

        /// <summary>
        ///     Whether <paramref name="formation" /> steps or turns now: it has members, was not arranged in this
        ///     balance (when <paramref name="afterArranging" />), and none is still on its way to its slot.
        /// </summary>
        internal bool MovesNow(StandingFormation formation, bool afterArranging)
        {
            return formation.MemberList.Count > 0
                   && !(afterArranging && formation.ArrangedOnPass == ArrangePass)
                   && !AwaitsAnArrival(formation);
        }

        // A member is still on its way to its slot: its formation takes no step or turn till it lands, so the way in
        // and the step never pull it two ways.
        private bool AwaitsAnArrival(StandingFormation formation)
        {
            if (_arriving.Count == 0)
            {
                return false;
            }

            var waiting = false;
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (!_arriving.Contains(members[i]))
                {
                    continue;
                }

                if (members[i].IsStable.Value)
                {
                    _arriving.Remove(members[i]);
                }
                else
                {
                    waiting = true;
                }
            }

            return waiting;
        }

        // A member popped (or otherwise taken off the board) leaves its formation; the rest stand, and a formation
        // left with none is let go.
        internal void DropLostMembers()
        {
            if (_formations.Count == 0)
            {
                return;
            }

            var lost = false;
            for (var f = _formations.Count - 1; f >= 0; f--)
            {
                var formation = _formations[f];
                var members = formation.MemberList;
                for (var i = members.Count - 1; i >= 0; i--)
                {
                    var member = members[i];
                    var slot = member.SlotIndex.Value;
                    if (!_grid.InBounds(slot) || _grid.At(slot) != member)
                    {
                        member.SetInFormation(false);
                        _formationOf.Remove(member);
                        _arriving.Remove(member);
                        members.RemoveAt(i);
                        lost = true;
                    }
                }

                // The rest stand, blue, till the next reshape takes them into a template they have the numbers for,
                // as the tough snake, the toughs' one body, walks on with whoever is left.
                if (members.Count == 0)
                {
                    Release(formation);
                    _formations.RemoveAt(f);
                }
            }

            if (lost)
            {
                RebuildMemberList();
            }
        }

        internal StandingFormation TakeSpareFormation()
        {
            StandingFormation formation;
            if (_spareFormations.Count == 0)
            {
                formation = new StandingFormation();
            }
            else
            {
                var last = _spareFormations.Count - 1;
                formation = _spareFormations[last];
                _spareFormations.RemoveAt(last);
            }

            formation.Id = TakeId();
            return formation;
        }

        /// <summary>An id no formation has, for an outline that is not a whole formation's (<see cref="TubeWalls" />).</summary>
        internal int TakeId()
        {
            return ++_lastFormationId;
        }

        // Frees the formation's members and keeps the formation object for the next one; the caller takes it
        // out of the list.
        internal void Release(StandingFormation formation)
        {
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                members[i].SetInFormation(false);
                _formationOf.Remove(members[i]);
                _arriving.Remove(members[i]);
            }

            Covers.LetHostGo(formation);
            formation.Reset();
            _spareFormations.Add(formation);
        }

        internal void ReleaseAll()
        {
            if (_formations.Count == 0)
            {
                return;
            }

            for (var i = 0; i < _formations.Count; i++)
            {
                Release(_formations[i]);
            }

            _formations.Clear();
            RebuildMemberList();
        }

        internal void ResetRun()
        {
            ReleaseAll();
            _arriving.Clear();
        }

        internal void RebuildMemberList()
        {
            _members.Clear();
            for (var f = 0; f < _formations.Count; f++)
            {
                _members.AddRange(_formations[f].MemberList);
            }
        }
    }
}
