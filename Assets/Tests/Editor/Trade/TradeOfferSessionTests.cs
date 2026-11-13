using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class TradeOfferSessionTests
    {
        [TestCase(50, 0)]
        [TestCase(0, 50)]
        [TestCase(100, 25)]
        [TestCase(1, 1)]
        public void ReviewDoesNotChangeCashAndAcceptanceExchangesItExactlyOnce(int offered, int requested)
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 200);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            Assert.That(session.Propose(new TradeOffer(proposer, recipient, offered, requested)).IsAllowed, Is.True);
            Assert.That(session.Stage, Is.EqualTo(TradeStage.Review));
            Assert.That(proposer.Money, Is.EqualTo(100));
            Assert.That(recipient.Money, Is.EqualTo(200));
            Assert.That(session.Accept(recipient).IsAllowed, Is.True);
            Assert.That(session.Stage, Is.EqualTo(TradeStage.Accepted));
            Assert.That(session.Accept(recipient).IsAllowed, Is.False);
            Assert.That(session.Decline(recipient), Is.False);
            Assert.That(session.Edit(), Is.False);
            Assert.That(proposer.Money, Is.EqualTo(100 - offered + requested));
            Assert.That(recipient.Money, Is.EqualTo(200 - requested + offered));
            Assert.That(proposer.MatchStatistics.RentCollected, Is.Zero);
            Assert.That(recipient.MatchStatistics.RentCollected, Is.Zero);
        }

        [Test]
        public void OnlyTheRecipientCanDecideAndDecliningNeverChargesEitherPlayer()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 200);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            TradeOffer offer = new(proposer, recipient, 50, 0);
            session.Propose(offer);
            Assert.That(session.Accept(proposer).IsAllowed, Is.False);
            Assert.That(session.Decline(proposer), Is.False);
            Assert.That(session.Propose(offer).IsAllowed, Is.False);
            Assert.That(session.Decline(recipient), Is.True);
            Assert.That(session.Accept(recipient).IsAllowed, Is.False);
            Assert.That(session.Stage, Is.EqualTo(TradeStage.Declined));
            Assert.That(proposer.Money, Is.EqualTo(100));
            Assert.That(recipient.Money, Is.EqualTo(200));
        }

        [Test]
        public void EditingDiscardsTheOldReviewAndRequiresANewProposal()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 100);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            session.Propose(new TradeOffer(proposer, recipient, 50, 0));
            Assert.That(session.Edit(), Is.True);
            Assert.That(session.Offer, Is.Null);
            Assert.That(session.Accept(recipient).IsAllowed, Is.False);
            session.Propose(new TradeOffer(proposer, recipient, 10, 0));
            session.Accept(recipient);
            Assert.That(proposer.Money, Is.EqualTo(90));
            Assert.That(recipient.Money, Is.EqualTo(110));
        }

        [Test]
        public void CashIsRevalidatedAtAcceptanceAndAFailedOfferCanBeEdited()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 100);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            session.Propose(new TradeOffer(proposer, recipient, 0, 100));
            recipient.TrySpendMoney(75);
            Assert.That(session.Accept(recipient).IsAllowed, Is.False);
            Assert.That(session.Stage, Is.EqualTo(TradeStage.Review));
            Assert.That(proposer.Money, Is.EqualTo(100));
            Assert.That(recipient.Money, Is.EqualTo(25));
            Assert.That(session.Edit(), Is.True);
        }

        [Test]
        public void MoneyObserversSeeBothFinalBalancesAndCannotReenterSettlement()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 200);
            ITradeService trades = TradeTestServices.CashOnly();
            TradeOfferSession session = new(trades);
            TradeOffer offer = new(proposer, recipient, 75, 25);
            session.Propose(offer);
            int notifications = 0;
            proposer.OnMoneyChanged += () =>
            {
                Assert.That(proposer.Money, Is.EqualTo(50));
                Assert.That(recipient.Money, Is.EqualTo(250));
                Assert.That(session.Accept(recipient).IsAllowed, Is.False);
                Assert.That(trades.TryExecute(offer).IsAllowed, Is.False);
                notifications++;
            };
            recipient.OnMoneyChanged += () => notifications++;
            Assert.That(session.Accept(recipient).IsAllowed, Is.True);
            Assert.That(notifications, Is.EqualTo(2));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(101, 0)]
        [TestCase(0, 201)]
        [TestCase(0, 0)]
        public void InvalidAmountsCannotOpenAnOffer(int offered, int requested)
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 200);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            Assert.That(session.Propose(new TradeOffer(proposer, recipient, offered, requested)).IsAllowed, Is.False);
            Assert.That(session.Stage, Is.EqualTo(TradeStage.Draft));
            Assert.That(proposer.Money, Is.EqualTo(100));
            Assert.That(recipient.Money, Is.EqualTo(200));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BankruptcyOnEitherSideInvalidatesTheOffer(bool proposerBankrupt)
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 200);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            session.Propose(new TradeOffer(proposer, recipient, 50, 0));
            (proposerBankrupt ? proposer : recipient).DeclareBankrupt();
            Assert.That(session.Accept(recipient).IsAllowed, Is.False);
            Assert.That(proposer.Money, Is.EqualTo(100));
            Assert.That(recipient.Money, Is.EqualTo(200));
        }

        [Test]
        public void APlayerCannotTradeWithThemselvesOrCreateOverflowingCash()
        {
            PlayerState rich = new(0, "Rich", int.MaxValue);
            PlayerState other = new(1, "Other", 1);
            ITradeService trades = TradeTestServices.CashOnly();
            Assert.That(trades.TryExecute(new TradeOffer(rich, rich, 1, 0)).IsAllowed, Is.False);
            Assert.That(trades.TryExecute(new TradeOffer(other, rich, 1, 0)).IsAllowed, Is.False);
            Assert.That(rich.Money, Is.EqualTo(int.MaxValue));
            Assert.That(other.Money, Is.EqualTo(1));
        }

        [Test]
        public void FullIntegerCashOnBothSidesDoesNotOverflowWhenTheFinalBalancesFit()
        {
            PlayerState first = new(0, "First", int.MaxValue);
            PlayerState second = new(1, "Second", int.MaxValue);
            TradeOfferSession session = new(TradeTestServices.CashOnly());
            Assert.That(session.Propose(new TradeOffer(first, second, int.MaxValue, int.MaxValue)).IsAllowed, Is.True);
            Assert.That(session.Accept(second).IsAllowed, Is.True);
            Assert.That(first.Money, Is.EqualTo(int.MaxValue));
            Assert.That(second.Money, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void RejectedSettlementKeepsTheOfferUnderReviewAndDoesNotChargeCash()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 100);
            TradeOfferSession session = new(new TradeService(new TradeOfferValidator(new CashOnlyTradePropertyRules()),
                new RejectedTradeSettlement()));
            session.Propose(new TradeOffer(proposer, recipient, 50, 0));
            Assert.That(session.Accept(recipient).IsAllowed, Is.False);
            Assert.That(session.Stage, Is.EqualTo(TradeStage.Review));
            Assert.That(proposer.Money, Is.EqualTo(100));
            Assert.That(recipient.Money, Is.EqualTo(100));
        }
    }
}
