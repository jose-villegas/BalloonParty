using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    // The spawner's side of a call, by hand. With no answer set, no one comes (the catalogue held no unbreakable).
    internal sealed class FakeUnbreakableCaller : IUnbreakableCaller
    {
        private readonly SlotGrid _grid;

        // Every slot called, in the order asked.
        public List<Vector2Int> Calls { get; } = new();

        // The unbreakables put on the slots called, by ArriveOnCall.
        public List<UnbreakableBalloonModel> Arrivals { get; } = new();

        // What a call does and returns; null leaves the slot empty and sends no one.
        public Func<Vector2Int, IWriteableFormationMember> Answer { get; set; }

        public FakeUnbreakableCaller(SlotGrid grid)
        {
            _grid = grid;
        }

        public IWriteableFormationMember Call(Vector2Int slot)
        {
            Calls.Add(slot);
            return Answer?.Invoke(slot);
        }

        // An unbreakable on the slot the moment it is called; unstable, it is still rising to it.
        public void ArriveOnCall(bool stable = true)
        {
            Answer = slot =>
            {
                var arrival = new UnbreakableBalloonModel(new BalloonModelConfig());
                arrival.IsStable.Value = stable;
                _grid.Place(arrival, null, slot);
                Arrivals.Add(arrival);
                return arrival;
            };
        }
    }
}
