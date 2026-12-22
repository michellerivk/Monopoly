using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PopMotionTests
    {
        private readonly PopFeel feel = new();

        [Test]
        public void AWindowGrowsPastItsSizeAndSettles()
        {
            var motion = new PopMotion(feel);
            Assert.That(motion.Size, Is.EqualTo(1f), "Nothing moves before the first pop.");

            motion.Restart();
            Assert.That(motion.Size, Is.EqualTo(feel.StartSize).Within(0.0001f));

            float largest = 0f;
            for (int step = 0; step < 20; step++)
            {
                motion.Advance(feel.Seconds / 20f);
                largest = UnityEngine.Mathf.Max(largest, motion.Size);
            }

            Assert.That(largest, Is.GreaterThan(1f).And.LessThan(1.05f));
            Assert.That(motion.Size, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void FinishGivesTheNormalSizeAtOnce()
        {
            var motion = new PopMotion(feel);
            motion.Restart();
            motion.Finish();
            Assert.That(motion.Size, Is.EqualTo(1f));
            Assert.That(motion.IsPlaying, Is.False);
        }
    }
}
