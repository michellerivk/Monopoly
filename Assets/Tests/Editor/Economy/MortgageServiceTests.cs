using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Monopoly.Tests
{
    public sealed class MortgageServiceTests
    {
        private static BoardDefinitionSO Definition => AssetDatabase.LoadAssetAtPath<BoardDefinitionSO>("Assets/Data/Board/Board.asset");

        [TestCase("Space_01-Hatmarim_Boulevard")]
        [TestCase("Space_05-Reading_Railroad")]
        [TestCase("Space_12-Electric_Company")]
        public void MortgageAndRedemptionChangeCashOnceAndRequireTheFee(string asset)
        {
            BoardState board = new();
            PlayerState owner = new(0, "Owner", 0);
            PropertyDefinitionSO property = GameFinishedTestAssets.Property(asset);
            board.TrySetOwner(property, owner);
            MortgageService service = new(board, new PropertyGroupCatalog(Definition));
            int events = 0;
            board.Mortgages.Changed += (_, _) => events++;
            Assert.That(service.TryMortgage(owner, property), Is.True);
            Assert.That(service.TryMortgage(owner, property), Is.False);
            Assert.That(owner.Money, Is.EqualTo(property.MortgageValue));
            Assert.That(service.TryUnmortgage(owner, property), Is.False);
            owner.AddMoney(MortgageRepaymentCost.Calculate(property.MortgageValue) - property.MortgageValue);
            Assert.That(service.TryUnmortgage(owner, property), Is.True);
            Assert.That(service.TryUnmortgage(owner, property), Is.False);
            Assert.That(owner.Money, Is.Zero);
            Assert.That(events, Is.EqualTo(2));
        }

        [Test]
        public void BuildingsAnywhereInTheGroupPreventMortgageAndMortgagePreventsBuilding()
        {
            BoardState board = new();
            PlayerState owner = new(0, "Owner", 1500);
            PropertyDefinitionSO first = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO[] group = new PropertyGroupCatalog(Definition).GetProperties(first.Group).ToArray();
            foreach (PropertyDefinitionSO member in group) board.TrySetOwner(member, owner);
            board.SetDevelopmentLevel(group[1], 1);
            MortgageService service = new(board, new PropertyGroupCatalog(Definition));
            Assert.That(service.TryMortgage(owner, first), Is.False);
            PropertyDevelopmentSaleService sales = PropertyDevelopmentSaleServiceFactory.Create(Definition, board);
            Assert.That(sales.TrySellDevelopment(owner, group[1]).IsAllowed, Is.True);
            Assert.That(service.TryMortgage(owner, first), Is.True);
            PropertyDevelopmentService buildings = PropertyDevelopmentServiceFactory.Create(Definition, board);
            Assert.That(buildings.CanBuyDevelopment(owner, group[1]).FailureReason,
                Is.EqualTo(PropertyDevelopmentFailureReason.ColorGroupIsMortgaged));
        }

        [TestCase("Space_01-Hatmarim_Boulevard")]
        [TestCase("Space_05-Reading_Railroad")]
        [TestCase("Space_12-Electric_Company")]
        public void MortgagedPropertyChargesNoRentAndCompletesTheLanding(string asset)
        {
            BoardState board = new();
            PlayerState owner = new(0, "Owner", 0);
            PlayerState visitor = new(1, "Visitor", 10);
            PropertyDefinitionSO property = GameFinishedTestAssets.Property(asset);
            board.TrySetOwner(property, owner);
            new MortgageService(board, new PropertyGroupCatalog(Definition)).TryMortgage(owner, property);
            int callbacks = 0;
            int rentEvents = 0;
            PropertySpaceResolver resolver = new(board, PropertyRentCalculatorFactory.Create(Definition, board));
            resolver.RentResolved += (_, _, _, _, _) => rentEvents++;
            resolver.Resolve(visitor, property, 7, () => callbacks++);
            Assert.That(visitor.Money, Is.EqualTo(10));
            Assert.That(visitor.IsBankrupt, Is.False);
            Assert.That(owner.Money, Is.EqualTo(property.MortgageValue));
            Assert.That(owner.MatchStatistics.RentCollected, Is.Zero);
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(rentEvents, Is.Zero);
        }

        [Test]
        public void OwnershipTransferPreservesMortgageAndReturnToBankClearsIt()
        {
            BoardState board = new();
            PlayerState first = new(0, "First", 0);
            PlayerState next = new(1, "Next", 0);
            PropertyDefinitionSO property = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            board.TrySetOwner(property, first);
            MortgageService service = new(board, new PropertyGroupCatalog(Definition));
            Assert.That(service.TryMortgage(next, property), Is.False);
            Assert.That(service.TryMortgage(first, property), Is.True);
            Assert.That(board.TryTransferOwner(property, first, next), Is.True);
            Assert.That(board.Mortgages.IsMortgaged(property), Is.True);
            board.RemoveOwner(property);
            Assert.That(board.Mortgages.IsMortgaged(property), Is.False);
            Assert.That(next.OwnedProperties, Is.Empty);
        }
    }
}
