using GameFeedback;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class WobbleMotionTests
    {
        private readonly WobbleFeel feel = new();

        [Test]
        public void ItRestsShakesAndRestsAgain()
        {
            var motion = new WobbleMotion(feel, 0f);
            motion.Advance(feel.PauseSeconds * 0.5f);
            Assert.That(motion.Angle, Is.EqualTo(0f));

            motion.Advance(feel.PauseSeconds * 0.5f);
            float left = 0f, right = 0f;
            for (int step = 0; step < 100; step++)
            {
                motion.Advance(feel.ShakeSeconds / 100f);
                left = Mathf.Max(left, motion.Angle);
                right = Mathf.Min(right, motion.Angle);
            }

            Assert.That(left, Is.GreaterThan(1f).And.LessThanOrEqualTo(feel.Degrees));
            Assert.That(right, Is.LessThan(-1f).And.GreaterThanOrEqualTo(-feel.Degrees));

            motion.Advance(feel.PauseSeconds * 0.5f);
            Assert.That(motion.Angle, Is.EqualTo(0f));
            Assert.That(motion.Size, Is.EqualTo(1f));
        }

        [Test]
        public void ADelayedOneStartsLater()
        {
            var first = new WobbleMotion(feel, 0f);
            var second = new WobbleMotion(feel, 0.1f);
            first.Advance(feel.PauseSeconds + 0.05f);
            second.Advance(feel.PauseSeconds + 0.05f);
            Assert.That(first.IsMoving, Is.True);
            Assert.That(second.IsMoving, Is.False);
        }
    }
}
