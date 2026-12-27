using BalloonParty.Slots.Actor;
using UnityEngine;

namespace BalloonParty.Balloon.Model
{
    /// <summary>The side of a formation member that only <c>UnbreakableFormationService</c> drives.</summary>
    internal interface IWriteableFormationMember : IFormationMember, IWriteableDynamicSlotActor
    {
        void SetInFormation(bool inFormation);

        void SetFormationHeading(Vector2 heading);

        /// <summary>Puts it in a formation, and its ring in that formation's outline.</summary>
        void SetFormationId(int id);

        /// <summary>Puts its ring in another outline than its formation's; the next formation takes it back.</summary>
        void SetOutlineId(int id);

        void SetWalking(bool walking);
    }
}
