using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class RequiredPaymentServiceTests
    {
        [TestCase(PaymentReason.Rent)]
        [TestCase(PaymentReason.Tax)]
        [TestCase(PaymentReason.JailFine)]
        [TestCase(PaymentReason.Card)]
        [TestCase(PaymentReason.Repairs)]
        public void InsufficientPaymentWaitsThenResumesExactlyOnce(PaymentReason reason)
        {
            RequiredPaymentService service = new(new BankruptcySettlementService(new BoardState()));
            PlayerState debtor = new(0, "Debtor", 10);
            PlayerState creditor = new(1, "Creditor", 100);
            int callbacks = 0;
            int changes = 0;
            service.DebtChanged += () => changes++;
            service.Request(new PaymentRequest(debtor, creditor, 50, reason), result =>
            {
                Assert.That(service.CurrentDebt, Is.Null);
                Assert.That(result.PaidInFull, Is.True);
                Assert.That(result.CashPaid, Is.EqualTo(50));
                callbacks++;
            });
            Assert.That(callbacks, Is.Zero);
            Assert.That(debtor.IsBankrupt, Is.False);
            Assert.That(debtor.Money, Is.EqualTo(10));
            Assert.That(creditor.Money, Is.EqualTo(100));
            Assert.That(service.CurrentDebt.Payment.Creditor, Is.SameAs(creditor));
            Assert.That(service.TryPayDebt(), Is.False);
            debtor.AddMoney(40);
            Assert.That(service.CanDeclareBankruptcy, Is.False);
            Assert.That(service.TryPayDebt(), Is.True);
            Assert.That(service.TryPayDebt(), Is.False);
            Assert.That(service.TryDeclareBankruptcy(), Is.False);
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(changes, Is.EqualTo(2));
            Assert.That(debtor.Money, Is.Zero);
            Assert.That(creditor.Money, Is.EqualTo(150));
            Assert.That(creditor.MatchStatistics.RentCollected, Is.EqualTo(reason == PaymentReason.Rent ? 50 : 0));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BankruptcyPaysRemainingCashAndEmitsOneEvent(bool playerCreditor)
        {
            RequiredPaymentService service = new(new BankruptcySettlementService(new BoardState()));
            PlayerState debtor = new(0, "Debtor", 10);
            PlayerState creditor = playerCreditor ? new PlayerState(1, "Creditor", 100) : null;
            int callbacks = 0;
            int events = 0;
            service.BankruptcySettled += result =>
            {
                Assert.That(callbacks, Is.EqualTo(1), "Resume source resolution before checking the winner.");
                Assert.That(result.CashPaid, Is.EqualTo(10));
                Assert.That(result.Debt.Debtor.IsBankrupt, Is.True);
                events++;
            };
            service.Request(new PaymentRequest(debtor, creditor, 50, PaymentReason.Rent), result =>
            {
                Assert.That(result.PaidInFull, Is.False);
                callbacks++;
            });
            Assert.That(service.CanDeclareBankruptcy, Is.True);
            Assert.That(service.TryDeclareBankruptcy(), Is.True);
            Assert.That(service.TryDeclareBankruptcy(), Is.False);
            Assert.That(service.TryPayDebt(), Is.False);
            Assert.That(events, Is.EqualTo(1));
            Assert.That(debtor.Money, Is.Zero);
            if (creditor != null)
            {
                Assert.That(creditor.Money, Is.EqualTo(110));
                Assert.That(creditor.MatchStatistics.RentCollected, Is.EqualTo(10));
            }
        }

        [Test]
        public void SolventPaymentsCompleteWithoutOpeningDebt()
        {
            RequiredPaymentService service = new(new BankruptcySettlementService(new BoardState()));
            PlayerState player = new(0, "Player", 100);
            int changes = 0;
            int callbacks = 0;
            service.DebtChanged += () => changes++;
            service.Request(new PaymentRequest(player, null, 50, PaymentReason.Tax), result => callbacks++);
            Assert.That(player.Money, Is.EqualTo(50));
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void ASecondBillCannotOverwriteAnUnresolvedDebt()
        {
            RequiredPaymentService service = new(new BankruptcySettlementService(new BoardState()));
            PlayerState player = new(0, "Player", 0);
            PaymentRequest first = new(player, null, 50, PaymentReason.Tax);
            service.Request(first, _ => { });
            Assert.Throws<InvalidOperationException>(() => service.Request(
                new PaymentRequest(player, null, 100, PaymentReason.Card), _ => { }));
            Assert.That(service.CurrentDebt.Payment, Is.SameAs(first));
        }

        [Test]
        public void CollectingCardResolvesOffTurnDebtorsSequentially()
        {
            RequiredPaymentService service = new(new BankruptcySettlementService(new BoardState()));
            PlayerState active = new(0, "Collector", 100);
            PlayerState first = new(1, "First", 10);
            PlayerState second = new(2, "Second", 20);
            int callbacks = 0;
            int events = 0;
            service.BankruptcySettled += _ => events++;
            new CardPaymentBatch(service, new[] { active, first, second }, active,
                PlayerPaymentDirection.CollectFromEachOtherPlayer, 50, () => callbacks++).Continue();
            Assert.That(service.CurrentDebt.Payment.Debtor, Is.SameAs(first));
            service.TryDeclareBankruptcy();
            Assert.That(callbacks, Is.Zero);
            Assert.That(service.CurrentDebt.Payment.Debtor, Is.SameAs(second));
            service.TryDeclareBankruptcy();
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(active.Money, Is.EqualTo(130));
            Assert.That(events, Is.EqualTo(2));
            Assert.That(active.MatchStatistics.RentCollected, Is.Zero);
        }

        [Test]
        public void PayingCardStopsAfterThePayerIsBankrupt()
        {
            RequiredPaymentService service = new(new BankruptcySettlementService(new BoardState()));
            PlayerState active = new(0, "Payer", 10);
            PlayerState first = new(1, "First", 0);
            PlayerState second = new(2, "Second", 0);
            int callbacks = 0;
            new CardPaymentBatch(service, new[] { active, first, second }, active,
                PlayerPaymentDirection.PayEachOtherPlayer, 50, () => callbacks++).Continue();
            service.TryDeclareBankruptcy();
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(first.Money, Is.EqualTo(10));
            Assert.That(second.Money, Is.Zero);
            Assert.That(service.CurrentDebt, Is.Null);
        }
    }
}
