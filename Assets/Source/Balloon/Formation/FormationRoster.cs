using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Grid;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     The formations standing on the board and who is in them: hands out formation objects and ids, keeps the
    ///     flat list of every member, the members called from the spawner still rising to their slots, and lets a
    ///     formation's members go when it ends or they leave the board. Owned by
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
        // Members called from the spawner that may still be rising to their slots.
        private readonly HashSet<IWriteableFormationMember> _rising = new();

        // The last formation id handed out; each formation taken up gets the next.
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

        internal void AddRising(IWriteableFormationMember member)
        {
            _rising.Add(member);
        }

        internal void ForgetLanded()
        {
            _rising.RemoveWhere(Landed);
        }

        // A member called from the spawner is still rising to its slot: its formation takes no step or turn till it
        // lands, so the rise and the step never pull it two ways.
        internal bool AwaitsACalledMember(StandingFormation formation)
        {
            if (_rising.Count == 0)
            {
                return false;
            }

            var waiting = false;
            var members = formation.MemberList;
            for (var i = 0; i < members.Count; i++)
            {
                if (!_rising.Contains(members[i]))
                {
                    continue;
                }

                if (members[i].IsStable.Value)
                {
                    _rising.Remove(members[i]);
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
                        _rising.Remove(member);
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

            formation.Id = ++_lastFormationId;
            return formation;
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
                _rising.Remove(members[i]);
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
            _rising.Clear();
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
