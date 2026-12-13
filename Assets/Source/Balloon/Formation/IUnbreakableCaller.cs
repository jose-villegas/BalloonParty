using BalloonParty.Balloon.Model;
using UnityEngine;

namespace BalloonParty.Balloon.Formation
{
    /// <summary>Brings an unbreakable a template lacks onto the board, rising to its slot.</summary>
    internal interface IUnbreakableCaller
    {
        /// <summary>
        ///     The unbreakable now on <paramref name="slot" />, still rising to it; null when none can come (the slot
        ///     is taken, or the catalogue holds no unbreakable).
        /// </summary>
        IWriteableFormationMember Call(Vector2Int slot);
    }
}
