using System;
using System.Linq;
using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class RelayMotionTests
    {
        private static readonly int[] Posts = { 0, 3, 5, 8 };
        private readonly RelayFeel feel = new();

        [Test]
        public void EveryoneStandsOnTheirPostsAtFirstAndOnTheNextOnesAfterARound()
        {
            var motion = new RelayMotion(feel, 10, Posts);
            Assert.That(Standing(motion), Is.EqualTo(Posts));

            motion.Advance(feel.RestSeconds + feel.NextDelay * 3 + feel.HopSeconds * 3 + 0.01f);
            Assert.That(Standing(motion), Is.EqualTo(new[] { 3, 5, 8, 0 }));
        }

        [Test]
        public void AnItemVisitsEveryStopOnItsWay()
        {
            var motion = new RelayMotion(feel, 10, Posts);
            motion.Advance(feel.RestSeconds);
            for (int hop = 0; hop < 3; hop++)
            {
                motion.Advance(feel.HopSeconds / 2f);
                RelayPlace place = motion.PlaceOf(0);
                Assert.That(place.From, Is.EqualTo(hop));
                Assert.That(place.To, Is.EqualTo(hop + 1));
                Assert.That(place.Progress, Is.EqualTo(0.5f).Within(0.01f));
                motion.Advance(feel.HopSeconds / 2f);
            }
        }

        [Test]
        public void EveryoneIsHomeAgainOnceTheyHaveVisitedEveryPost()
        {
            var motion = new RelayMotion(feel, 10, Posts);
            float round = feel.RestSeconds + feel.NextDelay * 3 + feel.HopSeconds * 3;
            for (int visited = 0; visited < Posts.Length; visited++) motion.Advance(round);
            motion.Advance(0.01f);
            Assert.That(Standing(motion), Is.EqualTo(Posts));
        }

        [Test]
        public void APostHasToBeAStop() =>
            Assert.Throws<ArgumentException>(() => new RelayMotion(feel, 3, Posts));

        // The place in the middle of a rest. An item that has arrived is at the end of its last hop.
        private static int[] Standing(RelayMotion motion) => Enumerable.Range(0, Posts.Length)
            .Select(motion.PlaceOf).Select(place => place.Progress < 0.5f ? place.From : place.To).ToArray();
    }
}
