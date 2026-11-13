using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PropertyAuctionSessionTests
    {
        [Test]
        public void DecliningPlayerCanOpenBiddingAtOneDollar()
        {
            PlayerState first = new(0, "First", 5);
            PlayerState second = new(1, "Second", 100);
            PropertyAuctionSession auction = new(new[] { first, second }, first);

            Assert.That(auction.CurrentBidder, Is.SameAs(first));
            Assert.That(auction.MinimumBid, Is.EqualTo(1));
            Assert.That(auction.TryBid(first, 1), Is.True);
            Assert.That(auction.CurrentBidder, Is.SameAs(second));
            Assert.That(first.Money, Is.EqualTo(5), "Bids must not charge money before settlement.");
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(101)]
        [TestCase(int.MaxValue)]
        public void InvalidBidsDoNotChangeAuctionOrMoney(int amount)
        {
            PlayerState first = new(0, "First", 100);
            PlayerState second = new(1, "Second", 100);
            PropertyAuctionSession auction = new(new[] { first, second }, first);

            Assert.That(auction.TryBid(first, amount), Is.False);
            Assert.That(auction.HighestBid, Is.Zero);
            Assert.That(auction.HighestBidder, Is.Null);
            Assert.That(auction.CurrentBidder, Is.SameAs(first));
            Assert.That(first.Money, Is.EqualTo(100));
        }

        [Test]
        public void OutbidPlayersCanBidAgainButWithdrawnPlayersCannotReturn()
        {
            PlayerState first = new(0, "First", 100);
            PlayerState second = new(1, "Second", 100);
            PlayerState third = new(2, "Third", 100);
            PropertyAuctionSession auction = new(new[] { first, second, third }, first);

            Assert.That(auction.TryBid(first, 10), Is.True);
            Assert.That(auction.TryBid(second, 20), Is.True);
            Assert.That(auction.TryWithdraw(third), Is.True);
            Assert.That(auction.CurrentBidder, Is.SameAs(first));
            Assert.That(auction.TryBid(third, 25), Is.False);
            Assert.That(auction.TryBid(first, 30), Is.True);
            Assert.That(auction.CurrentBidder, Is.SameAs(second));
            Assert.That(auction.TryWithdraw(second), Is.True);
            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.HighestBidder, Is.SameAs(first));
            Assert.That(auction.HighestBid, Is.EqualTo(30));
            Assert.That(first.Money, Is.EqualTo(100));
            Assert.That(second.Money, Is.EqualTo(100));
            Assert.That(third.Money, Is.EqualTo(100));
        }

        [Test]
        public void BankruptAndCashlessPlayersAreSkippedButJailedPlayersCanBid()
        {
            PlayerState bankrupt = new(0, "Bankrupt", 100);
            bankrupt.DeclareBankrupt();
            PlayerState cashless = new(1, "Cashless", 0);
            PlayerState jailed = new(2, "Jailed", 10);
            jailed.EnterJail();
            PropertyAuctionSession auction = new(new[] { bankrupt, cashless, jailed }, bankrupt);

            Assert.That(auction.CurrentBidder, Is.SameAs(jailed));
            Assert.That(auction.TryBid(jailed, 1), Is.True);
            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.HighestBidder, Is.SameAs(jailed));
        }

        [Test]
        public void EveryoneWithdrawingLeavesThePropertyUnsold()
        {
            PlayerState first = new(0, "First", 100);
            PlayerState second = new(1, "Second", 100);
            PropertyAuctionSession auction = new(new[] { first, second }, first);

            Assert.That(auction.TryWithdraw(first), Is.True);
            Assert.That(auction.TryWithdraw(second), Is.True);
            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.HighestBidder, Is.Null);
            Assert.That(auction.HighestBid, Is.Zero);
        }

        [Test]
        public void ASingleEligiblePlayerMustStillChooseWhetherToBid()
        {
            PlayerState first = new(0, "First", 1);
            PlayerState second = new(1, "Second", 0);
            PropertyAuctionSession auction = new(new[] { first, second }, second);

            Assert.That(auction.IsComplete, Is.False);
            Assert.That(auction.CurrentBidder, Is.SameAs(first));
            Assert.That(auction.TryWithdraw(first), Is.True);
            Assert.That(auction.HighestBidder, Is.Null);
            Assert.That(auction.IsComplete, Is.True);
        }

        [Test]
        public void TheHighestBidderCannotWithdrawOrBidOutOfTurn()
        {
            PlayerState first = new(0, "First", 100);
            PlayerState second = new(1, "Second", 100);
            PropertyAuctionSession auction = new(new[] { first, second }, first);
            auction.TryBid(first, 10);

            Assert.That(auction.TryWithdraw(first), Is.False);
            Assert.That(auction.TryBid(first, 11), Is.False);
            Assert.That(auction.TryBid(second, 10), Is.False);
            Assert.That(auction.HighestBid, Is.EqualTo(10));
            Assert.That(auction.TryWithdraw(second), Is.True);
            Assert.That(auction.HighestBidder, Is.SameAs(first));
        }

        [Test]
        public void PlayersWhoCannotRaiseTheBidAreSkipped()
        {
            PlayerState first = new(0, "First", 50);
            PlayerState second = new(1, "Second", 10);
            PlayerState third = new(2, "Third", 30);
            PropertyAuctionSession auction = new(new[] { first, second, third }, first);

            Assert.That(auction.TryBid(first, 30), Is.True);
            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.HighestBidder, Is.SameAs(first));
        }

        [Test]
        public void CashChangesCannotAllowAnUnaffordableRaise()
        {
            PlayerState first = new(0, "First", 100);
            PlayerState second = new(1, "Second", 100);
            PropertyAuctionSession auction = new(new[] { first, second }, first);
            auction.TryBid(first, 10);
            second.TrySpendMoney(100);
            auction.RefreshEligibility();

            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.TryBid(second, 11), Is.False);
            Assert.That(auction.HighestBidder, Is.SameAs(first));
        }

        [Test]
        public void MaximumIntegerBidCompletesWithoutOverflowAndCannotBeRepeated()
        {
            PlayerState first = new(0, "First", int.MaxValue);
            PlayerState second = new(1, "Second", int.MaxValue);
            PropertyAuctionSession auction = new(new[] { first, second }, first);

            Assert.That(auction.TryBid(first, int.MaxValue), Is.True);
            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.CurrentBidder, Is.Null);
            Assert.That(auction.TryBid(second, int.MaxValue), Is.False);
            Assert.That(auction.TryWithdraw(first), Is.False);
            Assert.That(first.Money, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void NoCashCompletesWithoutBidsAndDoesNotReopen()
        {
            PlayerState first = new(0, "First", 0);
            PropertyAuctionSession auction = new(new[] { first }, first);
            first.AddMoney(100);
            auction.RefreshEligibility();

            Assert.That(auction.IsComplete, Is.True);
            Assert.That(auction.HighestBidder, Is.Null);
            Assert.That(auction.TryBid(first, 1), Is.False);
        }

        [Test]
        public void InvalidParticipantsAreRejected()
        {
            PlayerState first = new(0, "First", 100);
            PlayerState outsider = new(1, "Outsider", 100);
            Assert.Throws<ArgumentException>(() => new PropertyAuctionSession(new[] { first, first }, first));
            Assert.Throws<ArgumentException>(() => new PropertyAuctionSession(new[] { first }, outsider));
            Assert.Throws<ArgumentException>(() => new PropertyAuctionSession(new PlayerState[] { first, null }, first));
        }
    }
}
