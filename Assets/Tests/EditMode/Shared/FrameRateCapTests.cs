using BalloonParty.Shared.Diagnostics;
using NUnit.Framework;

namespace BalloonParty.Tests.Shared
{
    /// <summary>The graphics quality's frame-rate ceiling over the boot vote's or the governor's rate.</summary>
    [TestFixture]
    public class FrameRateCapTests
    {
        [TestCase(120, 0, 120)]
        [TestCase(120, 60, 60)]
        [TestCase(30, 60, 30)]
        [TestCase(-1, 60, 60)]
        [TestCase(-1, 0, -1)]
        public void TheLowerOne_Holds(int voted, int cap, int expected)
        {
            Assert.That(FrameRateSettings.Capped(voted, cap), Is.EqualTo(expected));
        }
    }
}
