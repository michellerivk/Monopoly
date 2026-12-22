using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PropertyRentStatisticsTests
    {
        [TestCase("Space_01-Hatmarim_Boulevard", 0, 7, 1, 0, 2)]
        [TestCase("Space_01-Hatmarim_Boulevard", 3, 7, 1, 0, 90)]
        [TestCase("Space_01-Hatmarim_Boulevard", 5, 7, 1, 0, 250)]
        [TestCase("Space_05-Reading_Railroad", 0, 7, 2, 0, 50)]
        [TestCase("Space_12-Electric_Company", 0, 7, 1, 0, 28)]
        [TestCase("Space_12-Electric_Company", 0, 7, 1, 10, 70)]
        public void SuccessfulRentCountsTheActualPayment(
            string asset, int development, int dice, int multiplier, int utilityMultiplier, int expectedRent)
        {
            PlayerState owner = new(0, "Owner", 1500);
            PlayerState payer = new(1, "Payer", 1500);
            PropertyDefinitionSO property = GameFinishedTestAssets.Property(asset);
            BoardState board = new();
            board.TrySetOwner(property, owner);
            board.SetDevelopmentLevel(property, development);
            PropertySpaceResolver resolver = new(board, PropertyRentCalculatorFactory.Create(TradeTestServices.Board, board));
            int completions = 0;

            resolver.Resolve(payer, property, dice, () => completions++, multiplier, utilityMultiplier);

            Assert.That(owner.MatchStatistics.RentCollected, Is.EqualTo(expectedRent));
            Assert.That(owner.Money, Is.EqualTo(1500 + expectedRent));
            Assert.That(payer.Money, Is.EqualTo(1500 - expectedRent));
            Assert.That(payer.MatchStatistics.RentCollected, Is.Zero);
            Assert.That(completions, Is.EqualTo(1));
        }

        [Test]
        public void FailedRentAndLandingOnOwnPropertyDoNotCountAsCollectedRent()
        {
            PlayerState owner = new(0, "Owner", 1500);
            PlayerState payer = new(1, "Payer", 0);
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            BoardState board = new();
            board.TrySetOwner(property, owner);
            RequiredPaymentService payments = new(new BankruptcySettlementService(board));
            PropertySpaceResolver resolver = new(board,
                PropertyRentCalculatorFactory.Create(TradeTestServices.Board, board), payments: payments);

            resolver.Resolve(payer, property, 7, () => { });
            Assert.That(payer.IsBankrupt, Is.False);
            Assert.That(payments.CurrentDebt, Is.Not.Null);
            Assert.That(payments.TryDeclareBankruptcy(), Is.True);
            resolver.Resolve(owner, property, 7, () => { });

            Assert.That(payer.IsBankrupt, Is.True);
            Assert.That(owner.MatchStatistics.RentCollected, Is.Zero);
            Assert.That(owner.Money, Is.EqualTo(1500));
        }
    }
}
