using GameControls;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class ListShiftTests
    {
        // The list shows the heights from -100 to 100.
        [TestCase(-20f, 20f, 0f, TestName = "A row in sight stays where it is")]
        [TestCase(-130f, -90f, 30f, TestName = "The list moves up for a row below")]
        [TestCase(110f, 150f, -50f, TestName = "The list moves down for a row above")]
        [TestCase(-300f, 300f, -200f, TestName = "The beginning of a very high row counts")]
        public void TheListMovesNoFurtherThanNeeded(float low, float high, float expected) =>
            Assert.That(ListShift.Find(low, high, -100f, 100f), Is.EqualTo(expected).Within(0.001f));
    }
}
