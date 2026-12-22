using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class FloatMotionTests
    {
        [Test]
        public void StartsInItsPlaceAndNeverGoesFartherThanSet()
        {
            var feel = new FloatFeel();
            var motion = new FloatMotion(feel, 0.3f);
            Assert.That(motion.Height, Is.Zero);
            Assert.That(motion.Angle, Is.Zero);

            float highest = 0f;
            for (int frame = 0; frame < 1000; frame++)
            {
                motion.Advance(0.02f);
                Assert.That(System.Math.Abs(motion.Height), Is.LessThanOrEqualTo(feel.Height));
                Assert.That(System.Math.Abs(motion.Angle), Is.LessThanOrEqualTo(feel.Degrees));
                highest = System.Math.Max(highest, motion.Height);
            }
            Assert.That(highest, Is.EqualTo(feel.Height).Within(0.1f));

            motion.Reset();
            Assert.That(motion.Height, Is.Zero);
        }
    }
}
