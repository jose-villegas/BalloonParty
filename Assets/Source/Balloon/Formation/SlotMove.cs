using BalloonParty.Slots.Actor;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>
    ///     One actor and the slot it moves to, in a batch the balancer carries out at once: every actor leaves its
    ///     slot before any lands, so actors in the batch may take each other's slots. A move with a
    ///     <see cref="Pivot" /> turns round that slot rather than going straight, as a spinner's members do.
    /// </summary>
    internal readonly struct SlotMove
    {
        public readonly IWriteableDynamicSlotActor Actor;
        public readonly Vector2Int Target;
        public readonly Vector2Int? Pivot;

        public SlotMove(IWriteableDynamicSlotActor actor, Vector2Int target, Vector2Int? pivot = null)
        {
            Actor = actor;
            Target = target;
            Pivot = pivot;
        }
    }
}
