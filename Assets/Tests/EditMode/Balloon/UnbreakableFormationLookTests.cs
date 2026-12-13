using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using NUnit.Framework;

namespace BalloonParty.Tests.Balloon
{
    // An unbreakable's lights are red only while it is on its way to a slot (@ref plan_formation_catalog, section 5).
    [TestFixture]
    public class UnbreakableFormationLookTests
    {
        [TestCase(true, false, false, true, TestName = "Standing_IsBlue")]
        [TestCase(true, true, false, true, TestName = "StandingInAFormation_IsBlue")]
        [TestCase(false, false, false, false, TestName = "RisingToItsSlot_IsRed")]
        [TestCase(false, true, false, false, TestName = "GlidingIntoAFormation_IsRed")]
        [TestCase(false, true, true, true, TestName = "WalkingOrTurningWithItsFormation_IsBlue")]
        public void ShowsFormation_IsBlueOnceStanding_OrWhileMovingWithItsFormation(
            bool stable, bool inFormation, bool walking, bool blue)
        {
            var model = new UnbreakableBalloonModel(new BalloonModelConfig());
            model.IsStable.Value = stable;
            model.SetInFormation(inFormation);
            model.SetWalking(walking);

            Assert.AreEqual(blue, UnbreakableFormationLook.ShowsFormation(model));
        }
    }
}
