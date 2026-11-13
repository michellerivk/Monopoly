using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class TradeDraftTests
    {
        [TestCase("", true, 0)]
        [TestCase("0", true, 0)]
        [TestCase("25", true, 25)]
        [TestCase("2147483647", true, 2147483647)]
        [TestCase("2147483648", false, 0)]
        [TestCase("-1", false, 0)]
        [TestCase("1.5", false, 0)]
        public void CashInputRejectsAmountsThatCannotBeSettled(string text, bool valid, int expected)
        {
            bool result = TradeCashParser.TryParse(text, out int amount);
            Assert.That(result, Is.EqualTo(valid));
            if (valid) Assert.That(amount, Is.EqualTo(expected));
        }

        [Test]
        public void ChangingPartnerResetsTheirRequestedCashButPreservesTheProposersCash()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            TradeDraft draft = new(proposer, new PlayerState(1, "First", 100));
            draft.OfferedCashText = "50";
            draft.RequestedCashText = "25";
            PlayerState second = new(2, "Second", 100);
            draft.SetRecipient(second);
            Assert.That(draft.CreateOffer(out TradeOffer offer).IsAllowed, Is.True);
            Assert.That(offer.Recipient, Is.SameAs(second));
            Assert.That(offer.OfferedCash, Is.EqualTo(50));
            Assert.That(offer.RequestedCash, Is.Zero);
        }

        [Test]
        public void PresenterDisablesInvalidOffersAndRevalidatesTheReview()
        {
            PlayerState proposer = new(0, "Proposer", 100);
            PlayerState recipient = new(1, "Recipient", 100);
            ITradeService trades = TradeTestServices.CashOnly();
            TradePresenter presenter = new(trades, new CashOnlyTradePropertyRules(), new MortgageStateStore());
            TradeDraft draft = new(proposer, recipient);
            TradeOfferSession session = new(trades);
            Assert.That(presenter.Present(draft, session, 1).CanPropose, Is.False);
            draft.RequestedCashText = "100";
            draft.CreateOffer(out TradeOffer offer);
            session.Propose(offer);
            Assert.That(presenter.Present(draft, session, 1).CanAccept, Is.True);
            recipient.TrySpendMoney(50);
            TradeModel model = presenter.Present(draft, session, 1);
            Assert.That(model.CanAccept, Is.False);
            Assert.That(model.Status, Is.Not.Empty);
            Assert.That(model.CanChangePartner, Is.False);
        }
    }
}
