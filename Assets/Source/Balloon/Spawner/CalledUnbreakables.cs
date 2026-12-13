using System.Collections.Generic;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Slots.Grid;
using UnityEngine;
using VContainer;

namespace BalloonParty.Balloon.Spawner
{
    /// <summary>
    ///     The unbreakables the formation service calls: each rises at once from below its slot's column, as a
    ///     line's balloons do. They are the formations' doing, not the level's mix, so they take no count.
    /// </summary>
    internal class CalledUnbreakables : IUnbreakableCaller
    {
        private readonly BalloonFactory _factory;
        private readonly SlotGrid _grid;
        private readonly BalloonPrefabEntry _entry;
        private readonly List<Vector3> _path = new();

        [Inject]
        internal CalledUnbreakables(BalloonFactory factory, SlotGrid grid, IBalloonsConfiguration balloonsConfig)
        {
            _factory = factory;
            _grid = grid;
            _entry = BalloonSpawner.FindEntry(balloonsConfig, BalloonType.Unbreakable);
        }

        public IWriteableFormationMember Call(Vector2Int slot)
        {
            if (_entry == null || !_grid.InBounds(slot) || !_grid.IsEmpty(slot.x, slot.y))
            {
                return null;
            }

            _factory.ComputeRisePath(slot, _path);
            return _factory.Create(_entry, slot, _path, Left) as IWriteableFormationMember;
        }

        // Took no count, so hands none back when it goes.
        private static void Left()
        {
        }
    }
}
