using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PlayerMatchStatisticsTests
    {
        [Test]
        public void RentCollectedAccumulatesBeyondAnIntWithoutAffectingOtherPlayers()
        {
            PlayerState first = new(0, "First", 1500);
            PlayerState second = new(1, "Second", 1500);

            first.MatchStatistics.RecordRentCollected(int.MaxValue);
            first.MatchStatistics.RecordRentCollected(50);

            Assert.That(first.MatchStatistics.RentCollected, Is.EqualTo((long)int.MaxValue + 50));
            Assert.That(second.MatchStatistics.RentCollected, Is.Zero);
            Assert.That(first.Money, Is.EqualTo(1500));
        }

        [Test]
        public void NegativeRentCannotCorruptStatistics()
        {
            PlayerMatchStatistics statistics = new();

            Assert.Throws<ArgumentOutOfRangeException>(() => statistics.RecordRentCollected(-1));
            Assert.That(statistics.RentCollected, Is.Zero);
        }
    }
}
