using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    public sealed class TradeSettlementTests
    {
        [Test]
        public void APropertyCanBeGivenForZeroCashAfterTheRecipientAccepts()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 0);
            PlayerState second = new(1, "Second", 0);
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            board.TrySetOwner(rail, first);
            TradeOfferSession session = new(TradeTestServices.ForBoard(board));
            Assert.That(session.Propose(new TradeOffer(first, second, 0, 0, new[] { rail })).IsAllowed, Is.True);
            Assert.That(board.GetOwner(rail), Is.SameAs(first));
            Assert.That(session.Accept(second).IsAllowed, Is.True);
            Assert.That(board.GetOwner(rail), Is.SameAs(second));
            Assert.That(first.Money, Is.Zero);
            Assert.That(second.Money, Is.Zero);
        }

        [Test]
        public void MultiplePropertiesAndCashSwapTogetherAndMortgagesArePreserved()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 500);
            PlayerState second = new(1, "Second", 400);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            PropertyDefinitionSO utility = GameFinishedTestAssets.Property("Space_12-Electric_Company");
            board.TrySetOwner(street, first);
            board.TrySetOwner(rail, first);
            board.TrySetOwner(utility, second);
            new MortgageService(board, new PropertyGroupCatalog(TradeTestServices.Board)).TryMortgage(first, rail);
            GameplayTestPlayers.SetCash(first, 500);
            int ownershipEvents = 0;
            board.OwnershipChanged += (property, owner) =>
            {
                ownershipEvents++;
                Assert.That(board.GetOwner(street), Is.SameAs(second));
                Assert.That(board.GetOwner(rail), Is.SameAs(second));
                Assert.That(board.GetOwner(utility), Is.SameAs(first));
                Assert.That(first.Money, Is.EqualTo(450));
                Assert.That(second.Money, Is.EqualTo(450));
            };
            TradeOfferSession session = new(TradeTestServices.ForBoard(board));
            session.Propose(new TradeOffer(first, second, 100, 50, new[] { street, rail }, new[] { utility }));
            Assert.That(session.Accept(second).IsAllowed, Is.True);
            Assert.That(first.OwnedProperties, Is.EquivalentTo(new[] { utility }));
            Assert.That(second.OwnedProperties, Is.EquivalentTo(new[] { street, rail }));
            Assert.That(board.Mortgages.IsMortgaged(rail), Is.True);
            Assert.That(ownershipEvents, Is.EqualTo(3));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BuildingsElsewhereInAColorGroupBlockTheEntireOffer(bool proposerOwnsGroup)
        {
            BoardState board = new();
            PlayerState proposer = new(0, "Proposer", 500);
            PlayerState recipient = new(1, "Recipient", 500);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PlayerState owner = proposerOwnsGroup ? proposer : recipient;
            foreach (PropertyDefinitionSO property in new PropertyGroupCatalog(TradeTestServices.Board).GetProperties(street.Group))
            {
                board.TrySetOwner(property, owner);
                if (property != street) board.SetDevelopmentLevel(property, 1);
            }
            TradeOffer offer = proposerOwnsGroup
                ? new TradeOffer(proposer, recipient, 0, 100, new[] { street })
                : new TradeOffer(proposer, recipient, 100, 0, requestedProperties: new[] { street });
            Assert.That(TradeTestServices.ForBoard(board).TryExecute(offer).IsAllowed, Is.False);
            Assert.That(board.GetOwner(street), Is.SameAs(owner));
            Assert.That(proposer.Money, Is.EqualTo(500));
            Assert.That(recipient.Money, Is.EqualTo(500));
        }

        [Test]
        public void StaleOwnershipInvalidatesTheOfferBeforeAnyOtherAssetsAreChanged()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 500);
            PlayerState second = new(1, "Second", 500);
            PlayerState third = new(2, "Third", 500);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            board.TrySetOwner(street, first);
            board.TrySetOwner(rail, first);
            TradeOfferSession session = new(TradeTestServices.ForBoard(board));
            session.Propose(new TradeOffer(first, second, 0, 100, new[] { street, rail }));
            board.TryTransferOwner(rail, first, third);
            Assert.That(session.Accept(second).IsAllowed, Is.False);
            Assert.That(board.GetOwner(street), Is.SameAs(first));
            Assert.That(board.GetOwner(rail), Is.SameAs(third));
            Assert.That(first.Money, Is.EqualTo(500));
            Assert.That(second.Money, Is.EqualTo(500));
        }

        [Test]
        public void OfferSnapshotsCannotBeChangedByEditingTheOriginalSelection()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 500);
            PlayerState second = new(1, "Second", 500);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            board.TrySetOwner(street, first);
            board.TrySetOwner(rail, first);
            List<PropertyDefinitionSO> selected = new() { street };
            TradeOfferSession session = new(TradeTestServices.ForBoard(board));
            session.Propose(new TradeOffer(first, second, 0, 100, selected));
            selected.Clear();
            selected.Add(rail);
            Assert.That(session.Accept(second).IsAllowed, Is.True);
            Assert.That(board.GetOwner(street), Is.SameAs(second));
            Assert.That(board.GetOwner(rail), Is.SameAs(first));
        }

        [Test]
        public void DuplicatePropertiesAndPropertiesOnTheWrongSideAreRejected()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 500);
            PlayerState second = new(1, "Second", 500);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            board.TrySetOwner(street, first);
            ITradeService trades = TradeTestServices.ForBoard(board);
            Assert.That(trades.TryExecute(new TradeOffer(first, second, 0, 100, new[] { street, street })).IsAllowed, Is.False);
            Assert.That(trades.TryExecute(new TradeOffer(first, second, 100, 0, requestedProperties: new[] { street })).IsAllowed, Is.False);
            Assert.That(first.Money, Is.EqualTo(500));
            Assert.That(second.Money, Is.EqualTo(500));
            Assert.That(board.GetOwner(street), Is.SameAs(first));
        }

        [Test]
        public void ADisplayObserverCannotMakeACommittedTradeFreeOrRepeatable()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 500);
            PlayerState second = new(1, "Second", 500);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            board.TrySetOwner(street, first);
            board.TrySetOwner(rail, first);
            int notifications = 0;
            board.OwnershipChanged += (_, _) =>
            {
                notifications++;
                if (notifications == 1) throw new InvalidOperationException("Trade display observer failed");
            };
            TradeOfferSession session = new(TradeTestServices.ForBoard(board));
            session.Propose(new TradeOffer(first, second, 0, 100, new[] { street, rail }));
            LogAssert.Expect(LogType.Exception, new Regex("Trade display observer failed"));
            Assert.That(session.Accept(second).IsAllowed, Is.True);
            Assert.That(session.Accept(second).IsAllowed, Is.False);
            Assert.That(board.GetOwner(street), Is.SameAs(second));
            Assert.That(board.GetOwner(rail), Is.SameAs(second));
            Assert.That(first.Money, Is.EqualTo(600));
            Assert.That(second.Money, Is.EqualTo(400));
            Assert.That(notifications, Is.EqualTo(2));
        }
    }
}
