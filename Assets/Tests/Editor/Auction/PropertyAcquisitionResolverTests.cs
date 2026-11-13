using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    public sealed class PropertyAcquisitionResolverTests
    {
        [TestCase("Space_01-Hatmarim_Boulevard")]
        [TestCase("Space_05-Reading_Railroad")]
        [TestCase("Space_12-Electric_Company")]
        public void UnaffordablePropertySkipsPurchaseAndWaitsForTheAuction(string asset)
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property(asset);
            PlayerState player = new(0, "Player", 0);
            PropertyAcquisitionResolver resolver = new(new BoardState());
            int offers = 0;
            int auctions = 0;
            int completions = 0;
            Action finishAuction = null;
            resolver.PurchaseOffered += (buyer, offered, decision) => offers++;
            resolver.AuctionRequested += (bidder, offered, finish) =>
            {
                auctions++;
                finishAuction = finish;
                Assert.That(offered, Is.SameAs(property));
            };

            resolver.Resolve(player, property, () => completions++);
            Assert.That(offers, Is.Zero);
            Assert.That(auctions, Is.EqualTo(1));
            Assert.That(completions, Is.Zero);
            finishAuction();
            finishAuction();
            Assert.That(completions, Is.EqualTo(1));
        }

        [Test]
        public void DecliningStartsOneAuctionAndDoesNotCompleteTheLandingEarly()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState player = new(0, "Player", 100);
            PropertyAcquisitionResolver resolver = new(new BoardState());
            Action<bool> choose = null;
            Action finishAuction = null;
            int auctions = 0;
            int completions = 0;
            resolver.PurchaseOffered += (buyer, offered, decision) => choose = decision;
            resolver.AuctionRequested += (bidder, offered, finish) => { auctions++; finishAuction = finish; };
            resolver.Resolve(player, property, () => completions++);
            LogAssert.Expect(LogType.Log, $"[Property] Player declined {property.DisplayName} and still has 100.");
            choose(false);
            choose(false);
            Assert.That(auctions, Is.EqualTo(1));
            Assert.That(completions, Is.Zero);
            finishAuction();
            Assert.That(completions, Is.EqualTo(1));
        }

        [Test]
        public void SuccessfulPurchaseStillUsesListPriceWithoutAnAuction()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState player = new(0, "Player", 100);
            BoardState board = new();
            PropertyAcquisitionResolver resolver = new(board);
            Action<bool> choose = null;
            int purchases = 0;
            int completions = 0;
            resolver.PurchaseOffered += (buyer, offered, decision) => choose = decision;
            resolver.PropertyPurchased += (buyer, offered) => purchases++;
            resolver.AuctionRequested += (bidder, offered, finish) => Assert.Fail("A successful purchase must not auction.");
            resolver.Resolve(player, property, () => completions++);
            LogAssert.Expect(LogType.Log, $"[Property] Player purchased {property.DisplayName} for $60 and now has 40.");
            choose(true);
            choose(true);
            Assert.That(purchases, Is.EqualTo(1));
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(board.GetOwner(property), Is.SameAs(player));
            Assert.That(player.Money, Is.EqualTo(40));
        }

        [Test]
        public void AFailedPurchaseAfterTheOfferStartsAnAuction()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState player = new(0, "Player", 100);
            PropertyAcquisitionResolver resolver = new(new BoardState());
            Action<bool> choose = null;
            int auctions = 0;
            resolver.PurchaseOffered += (buyer, offered, decision) => choose = decision;
            resolver.AuctionRequested += (bidder, offered, finish) => auctions++;
            resolver.Resolve(player, property, () => Assert.Fail("The auction is still pending."));
            player.TrySpendMoney(100);
            LogAssert.Expect(LogType.Log, $"[Property] Player could not purchase {property.DisplayName} and still has 0.");
            choose(true);
            Assert.That(auctions, Is.EqualTo(1));
        }

        [Test]
        public void MissingUiDuringCleanupLeavesThePropertyUnsoldWithoutTakingMoney()
        {
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState player = new(0, "Player", 0);
            BoardState board = new();
            int completions = 0;

            new PropertyAcquisitionResolver(board).Resolve(player, property, () => completions++);

            Assert.That(completions, Is.EqualTo(1));
            Assert.That(board.GetOwner(property), Is.Null);
            Assert.That(player.Money, Is.Zero);
        }
    }
}
