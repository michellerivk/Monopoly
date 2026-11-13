using NUnit.Framework;
using UnityEditor;

namespace Monopoly.Tests
{
    public sealed class BankruptcySettlementTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void SettlementSellsBuildingsAndResolvesAllCashAndProperties(bool toPlayer)
        {
            BoardDefinitionSO definition = AssetDatabase.LoadAssetAtPath<BoardDefinitionSO>("Assets/Data/Board/Board.asset");
            BoardState board = new();
            PlayerState debtor = new(0, "Debtor", 10);
            PlayerState creditor = toPlayer ? new PlayerState(1, "Creditor", 100) : null;
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            board.TrySetOwner(street, debtor);
            board.TrySetOwner(rail, debtor);
            board.SetDevelopmentLevel(street, 5);
            new MortgageService(board, new PropertyGroupCatalog(definition)).TryMortgage(debtor, rail);
            GameplayTestPlayers.SetCash(debtor, 10);
            RequiredPaymentService payments = new(new BankruptcySettlementService(board));
            int expectedCash = 10 + 5 * (street.DevelopmentCost / 2);
            payments.Request(new PaymentRequest(debtor, creditor, 10000, PaymentReason.Card), _ => { });
            Assert.That(payments.TryDeclareBankruptcy(), Is.True);
            Assert.That(debtor.IsBankrupt, Is.True);
            Assert.That(debtor.Money, Is.Zero);
            Assert.That(debtor.OwnedProperties, Is.Empty);
            Assert.That(board.GetDevelopmentLevel(street), Is.Zero);
            Assert.That(board.GetOwner(street), Is.SameAs(creditor));
            Assert.That(board.GetOwner(rail), Is.SameAs(creditor));
            Assert.That(board.Mortgages.IsMortgaged(rail), Is.EqualTo(toPlayer));
            if (toPlayer) Assert.That(creditor.Money, Is.EqualTo(100 + expectedCash));
        }

        [Test]
        public void BankruptcyIsRejectedWhenSellingAndMortgagingCanCoverTheDebt()
        {
            BoardState board = new();
            PlayerState debtor = new(0, "Debtor", 0);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            board.TrySetOwner(street, debtor);
            board.SetDevelopmentLevel(street, 1);
            RequiredPaymentService payments = new(new BankruptcySettlementService(board));
            int available = street.MortgageValue + street.DevelopmentCost / 2;
            payments.Request(new PaymentRequest(debtor, null, available, PaymentReason.Tax), _ => { });
            Assert.That(payments.TryDeclareBankruptcy(), Is.False);
            Assert.That(debtor.IsBankrupt, Is.False);
            Assert.That(payments.CurrentDebt, Is.Not.Null);
        }
    }
}
