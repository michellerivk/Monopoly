using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AppearMotionTests
    {
        private readonly AppearFeel feel = new();

        [Test]
        public void EachOneAppearsAfterTheOneBefore()
        {
            var motion = new AppearMotion(feel, 3);
            motion.Restart();
            Assert.That(motion.ProgressOf(0), Is.EqualTo(0f));

            motion.Advance(feel.FirstDelay + feel.NextDelay * 1.5f);
            Assert.That(motion.ProgressOf(0), Is.GreaterThan(motion.ProgressOf(1)));
            Assert.That(motion.ProgressOf(1), Is.GreaterThan(0f));
            Assert.That(motion.ProgressOf(2), Is.EqualTo(0f));
        }

        [Test]
        public void AllAreInPlaceAtTheEnd()
        {
            var motion = new AppearMotion(feel, 3);
            Assert.That(motion.ProgressOf(2), Is.EqualTo(1f), "Nothing is hidden before it plays.");

            motion.Restart();
            motion.Advance(feel.FirstDelay + feel.NextDelay * 2f + feel.Seconds + 0.001f);
            Assert.That(motion.IsPlaying, Is.False);
            for (int index = 0; index < 3; index++) Assert.That(motion.ProgressOf(index), Is.EqualTo(1f));
        }
    }
}
