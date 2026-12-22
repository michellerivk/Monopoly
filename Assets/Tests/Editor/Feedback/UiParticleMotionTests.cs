using GameFeedback;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class UiParticleMotionTests
    {
        private readonly UiParticleFeel feel = new();

        [Test]
        public void ParticlesFlyAndDisappear()
        {
            var motion = new UiParticleMotion(feel, new System.Random(1));
            for (int number = 0; number < 10; number++) motion.Add(new Vector2(5f, 7f));
            Assert.That(motion.Count, Is.EqualTo(10));
            Assert.That(motion[0].Position, Is.EqualTo(new Vector2(5f, 7f)));

            motion.Advance(feel.Seconds.x / 2f);
            Assert.That(motion.Count, Is.EqualTo(10));
            for (int index = 0; index < motion.Count; index++) Assert.That(motion[index].Position.y, Is.GreaterThan(7f));

            motion.Advance(feel.Seconds.y);
            Assert.That(motion.Count, Is.Zero);
        }

        [Test]
        public void NeverShowsMoreThanItsLimit()
        {
            var motion = new UiParticleMotion(feel, new System.Random(1));
            for (int number = 0; number < feel.Limit * 2; number++) motion.Add(Vector2.zero);
            Assert.That(motion.Count, Is.EqualTo(feel.Limit));
        }
    }
}
