using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class GameplayTestPlayersTests
    {
        [TestCase(0)]
        [TestCase(10)]
        [TestCase(1500)]
        [TestCase(5000)]
        [TestCase(int.MaxValue)]
        public void FixtureCashDoesNotDependOnTheScenesStartingBalance(int startingCash)
        {
            PlayerState player = new(0, "Fixture player", startingCash, 10);
            player.EnterJail();
            player.ReceiveGetOutOfJailCard();

            GameplayTestPlayers.SetCash(player, 1500);

            Assert.That(player.Money, Is.EqualTo(1500));
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(10));
            Assert.That(player.IsInJail, Is.True);
            Assert.That(player.GetOutOfJailCardCount, Is.EqualTo(1));
            Assert.That(player.IsBankrupt, Is.False);
        }
    }
}
