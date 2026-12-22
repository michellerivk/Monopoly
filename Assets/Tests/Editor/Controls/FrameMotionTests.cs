using GameControls;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class FrameMotionTests
    {
        private static readonly Rect First = new(0f, 0f, 100f, 40f);
        private static readonly Rect Second = new(300f, 200f, 200f, 60f);
        private readonly FrameFeel feel = new();

        [Test]
        public void TheFrameLiesAroundTheButton()
        {
            var motion = new FrameMotion(feel);
            motion.JumpTo(First);

            Assert.That(motion.Place.center, Is.EqualTo(First.center));
            Assert.That(motion.Place.width, Is.EqualTo(First.width + 2f * feel.Gap).Within(0.001f));
        }

        [Test]
        public void ItGlidesToTheNextButtonWithoutPassingIt()
        {
            var motion = new FrameMotion(feel);
            motion.JumpTo(First);

            float before = First.center.x;
            for (int step = 0; step < 30; step++)
            {
                motion.Advance(Second, 1f / 60f);
                Assert.That(motion.Place.center.x, Is.GreaterThanOrEqualTo(before).And.LessThanOrEqualTo(Second.center.x + 0.01f));
                before = motion.Place.center.x;
            }
            Assert.That(before, Is.EqualTo(Second.center.x).Within(0.5f));
        }

        [Test]
        public void TheBreathStaysSmall()
        {
            var motion = new FrameMotion(feel);
            motion.JumpTo(First);
            for (int step = 0; step < 200; step++)
            {
                motion.Advance(First, 1f / 60f);
                Assert.That(motion.Place.width - First.width, Is.InRange(2f * (feel.Gap - feel.Breath) - 0.01f, 2f * (feel.Gap + feel.Breath) + 0.01f));
            }
        }
    }
}
