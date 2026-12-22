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
                Assert.That(place.Landings, Is.EqualTo(hop));
                motion.Advance(feel.HopSeconds / 2f);
            }
        }

        [Test]
        public void EveryLandingIsCountedOnceOverManyRounds()
        {
            var motion = new RelayMotion(feel, 10, Posts);
            int last = 0;
            for (int frame = 0; frame < 5000; frame++)
            {
                motion.Advance(1f / 60f);
                int landings = motion.PlaceOf(2).Landings;
                Assert.That(landings, Is.InRange(last, last + 1));
                last = landings;
            }
            Assert.That(last, Is.GreaterThan(20));
        }

        [Test]
        public void APostHasToBeAStop() =>
            Assert.Throws<ArgumentException>(() => new RelayMotion(feel, 3, Posts));

        // The place in the middle of a rest. An item that has arrived is at the end of its last hop.
        private static int[] Standing(RelayMotion motion) => Enumerable.Range(0, Posts.Length)
            .Select(motion.PlaceOf).Select(place => place.Progress < 0.5f ? place.From : place.To).ToArray();
    }
}
