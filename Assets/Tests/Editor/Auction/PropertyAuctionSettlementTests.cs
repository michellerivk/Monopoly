using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PropertyAuctionSettlementTests
    {
        [TestCase(1)]
        [TestCase(25)]
        [TestCase(200)]
        public void TheWinningBidIsChargedOnceInsteadOfTheListPrice(int bid)
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState winner = new(0, "Winner", 500);
            BoardState board = new();
            PropertyAuctionSettlement settlement = new(board);
            int notifications = 0;
            board.OwnershipChanged += (changed, owner) => notifications++;

            Assert.That(settlement.TryAward(property, winner, bid), Is.True);
            Assert.That(winner.Money, Is.EqualTo(500 - bid));
            Assert.That(board.GetOwner(property), Is.SameAs(winner));
            Assert.That(winner.OwnedProperties, Does.Contain(property));
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(settlement.TryAward(property, winner, bid), Is.False);
            Assert.That(winner.Money, Is.EqualTo(500 - bid));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(101)]
        public void InvalidOrUnaffordableAwardDoesNotTakeMoney(int bid)
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState winner = new(0, "Winner", 100);
            BoardState board = new();

            Assert.That(new PropertyAuctionSettlement(board).TryAward(property, winner, bid), Is.False);
            Assert.That(winner.Money, Is.EqualTo(100));
            Assert.That(winner.OwnedProperties, Is.Empty);
            Assert.That(board.GetOwner(property), Is.Null);
        }

        [Test]
        public void BankruptcyOrExistingOwnershipPreventsAnAward()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState winner = new(0, "Winner", 100);
            PlayerState owner = new(1, "Owner", 100);
            BoardState board = new();
            PropertyAuctionSettlement settlement = new(board);
            winner.DeclareBankrupt();
            Assert.That(settlement.TryAward(property, winner, 1), Is.False);
            board.TrySetOwner(property, owner);
            Assert.That(settlement.TryAward(property, owner, 1), Is.False);
            Assert.That(winner.Money, Is.EqualTo(100));
            Assert.That(owner.Money, Is.EqualTo(100));
            Assert.That(board.GetOwner(property), Is.SameAs(owner));
        }

        [Test]
        public void OwnershipChangingDuringPaymentRefundsTheFailedAward()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState winner = new(0, "Winner", 100);
            PlayerState other = new(1, "Other", 100);
            BoardState board = new();
            bool changed = false;
            winner.OnMoneyChanged += () =>
            {
                if (changed) return;
                changed = true;
                board.TrySetOwner(property, other);
            };

            Assert.That(new PropertyAuctionSettlement(board).TryAward(property, winner, 25), Is.False);
            Assert.That(winner.Money, Is.EqualTo(100));
            Assert.That(board.GetOwner(property), Is.SameAs(other));
            Assert.That(winner.OwnedProperties, Is.Empty);
        }

        [Test]
        public void ACommittedAwardIsNotMadeFreeWhenAnObserverThrows()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState winner = new(0, "Winner", 100);
            BoardState board = new();
            board.OwnershipChanged += (changed, owner) => throw new InvalidOperationException("Observer failed");

            Assert.Throws<InvalidOperationException>(() => new PropertyAuctionSettlement(board).TryAward(property, winner, 25));
            Assert.That(board.GetOwner(property), Is.SameAs(winner));
            Assert.That(winner.Money, Is.EqualTo(75));
        }
    }
}
