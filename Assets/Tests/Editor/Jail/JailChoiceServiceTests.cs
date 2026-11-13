using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class JailChoiceServiceTests
    {
        [TestCase(0, false)]
        [TestCase(49, false)]
        [TestCase(50, true)]
        [TestCase(200, true)]
        public void PayingRequiresEnoughCashAndResetsJailState(int money, bool allowed)
        {
            PlayerState player = new(0, "Jailed player", money);
            player.EnterJail();
            player.RecordJailTurn();
            JailChoiceService choices = new(new RecordingJailCardUser());

            Assert.That(choices.CanPay(player), Is.EqualTo(allowed));
            Assert.That(choices.TryPay(player), Is.EqualTo(allowed));
            Assert.That(player.Money, Is.EqualTo(allowed ? money - 50 : money));
            Assert.That(player.IsInJail, Is.EqualTo(!allowed));
            Assert.That(player.JailTurnCount, Is.EqualTo(allowed ? 0 : 1));
            Assert.That(player.IsBankrupt, Is.False);
            Assert.That(choices.TryPay(player), Is.False, "An unsuccessful or completed choice cannot charge again.");
        }

        [Test]
        public void UsingOneCardLeavesOtherHeldCardsAndCashUntouched()
        {
            PlayerState player = new(0, "Jailed player", 49);
            player.EnterJail();
            player.RecordJailTurn();
            player.ReceiveGetOutOfJailCard();
            player.ReceiveGetOutOfJailCard();
            RecordingJailCardUser cards = new();
            JailChoiceService choices = new(cards);

            Assert.That(choices.CanUseCard(player), Is.True);
            Assert.That(choices.TryUseCard(player), Is.True);
            Assert.That(player.IsInJail, Is.False);
            Assert.That(player.JailTurnCount, Is.Zero);
            Assert.That(player.GetOutOfJailCardCount, Is.EqualTo(1));
            Assert.That(player.Money, Is.EqualTo(49));
            Assert.That(choices.TryUseCard(player), Is.False);
            Assert.That(cards.UseCalls, Is.EqualTo(1));
        }

        [Test]
        public void MissingOrRejectedCardDoesNotReleaseThePlayer()
        {
            PlayerState player = new(0, "Jailed player", 100);
            player.EnterJail();
            RecordingJailCardUser cards = new() { RejectUse = true };
            JailChoiceService choices = new(cards);

            Assert.That(choices.CanUseCard(player), Is.False);
            Assert.That(choices.TryUseCard(player), Is.False);
            Assert.That(cards.UseCalls, Is.Zero);
            player.ReceiveGetOutOfJailCard();
            Assert.That(choices.TryUseCard(player), Is.False);
            Assert.That(cards.UseCalls, Is.EqualTo(1));
            Assert.That(player.IsInJail, Is.True);
            Assert.That(player.GetOutOfJailCardCount, Is.EqualTo(1));
            Assert.That(player.Money, Is.EqualTo(100));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NonJailedOrBankruptPlayersCannotChoose(bool bankrupt)
        {
            PlayerState player = new(0, "Unavailable player", 100);
            player.ReceiveGetOutOfJailCard();
            if (bankrupt)
            {
                player.EnterJail();
                player.DeclareBankrupt();
            }

            RecordingJailCardUser cards = new();
            JailChoiceService choices = new(cards);
            Assert.That(choices.CanChoose(player), Is.False);
            Assert.That(choices.CanPay(player), Is.False);
            Assert.That(choices.CanUseCard(player), Is.False);
            Assert.That(choices.TryPay(player), Is.False);
            Assert.That(choices.TryUseCard(player), Is.False);
            Assert.That(player.Money, Is.EqualTo(100));
            Assert.That(player.GetOutOfJailCardCount, Is.EqualTo(1));
            Assert.That(cards.UseCalls, Is.Zero);
        }
    }
}
