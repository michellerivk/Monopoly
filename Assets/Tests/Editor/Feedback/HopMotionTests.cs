using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class HopMotionTests
    {
        [Test]
        public void AHopStartsAndEndsOnASpaceAtItsNormalHeight()
        {
            foreach (float progress in new[] { 0f, 1f })
            {
                Assert.That(HopMotion.DistanceAt(progress), Is.EqualTo(progress));
                Assert.That(HopMotion.HeightAt(progress), Is.Zero);
                Assert.That(HopMotion.TallnessAt(progress), Is.EqualTo(1f).Within(0.0001f));
            }
        }

        [Test]
        public void ThePawnStandsOnTheSpaceBeforeTheHopEnds()
        {
            Assert.That(HopMotion.HeightAt(HopMotion.TouchDown / 2f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(HopMotion.TallnessAt(HopMotion.TouchDown / 2f), Is.GreaterThan(1f));

            float standing = (HopMotion.TouchDown + 1f) / 2f;
            Assert.That(HopMotion.DistanceAt(standing), Is.EqualTo(1f));
            Assert.That(HopMotion.HeightAt(standing), Is.Zero);
            Assert.That(HopMotion.TallnessAt(standing), Is.LessThan(1f));
        }
    }
}
