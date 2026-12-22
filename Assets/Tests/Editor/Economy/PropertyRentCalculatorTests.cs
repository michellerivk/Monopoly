using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PropertyRentCalculatorTests
    {
        private PlayerState owner;
        private BoardState board;
        private PropertyRentCalculator rents;

        [SetUp]
        public void SetUp()
        {
            owner = new PlayerState(0, "Owner", 1500);
            board = new BoardState();
            rents = PropertyRentCalculatorFactory.Create(TradeTestServices.Board, board);
        }

        [TestCase(1, 25)]
        [TestCase(2, 50)]
        [TestCase(3, 100)]
        [TestCase(4, 200)]
        public void EveryFurtherRailroadDoublesTheRent(int owned, int expected)
        {
            PropertyDefinitionSO[] railroads = Group(PropertyGroup.Railroad);
            foreach (PropertyDefinitionSO railroad in railroads.Take(owned)) board.TrySetOwner(railroad, owner);

            foreach (PropertyDefinitionSO railroad in railroads.Take(owned))
                Assert.That(rents.Calculate(railroad, 7), Is.EqualTo(expected), railroad.DisplayName);
        }

        [Test]
        public void ACompleteColorGroupDoublesTheRentOfItsEmptyStreetsOnly()
        {
            foreach (IGrouping<PropertyGroup, PropertyDefinitionSO> group in TradeTestServices.Board.Spaces
                .OfType<PropertyDefinitionSO>().Where(space => space.SpaceType == BoardSpaceType.Property)
                .GroupBy(street => street.Group))
            {
                PropertyDefinitionSO[] streets = group.ToArray();
                foreach (PropertyDefinitionSO street in streets.Skip(1)) board.TrySetOwner(street, owner);
                Assert.That(rents.Calculate(streets[1], 7), Is.EqualTo(streets[1].GetRent(0)), "One is missing.");

                board.TrySetOwner(streets[0], owner);
                Assert.That(rents.Calculate(streets[1], 7), Is.EqualTo(2 * streets[1].GetRent(0)));

                board.SetDevelopmentLevel(streets[0], 1);
                Assert.That(rents.Calculate(streets[0], 7), Is.EqualTo(streets[0].GetRent(1)));
                Assert.That(rents.Calculate(streets[1], 7), Is.EqualTo(2 * streets[1].GetRent(0)));
            }
        }

        [Test]
        public void AMortgagedStreetEarnsNothingButTheOthersKeepTheDoubleRent()
        {
            PropertyDefinitionSO[] streets = Group(PropertyGroup.LightBlue);
            foreach (PropertyDefinitionSO street in streets) board.TrySetOwner(street, owner);
            new MortgageService(board, new PropertyGroupCatalog(TradeTestServices.Board)).TryMortgage(owner, streets[0]);

            Assert.That(rents.Calculate(streets[0], 7), Is.Zero);
            Assert.That(rents.Calculate(streets[1], 7), Is.EqualTo(2 * streets[1].GetRent(0)));
        }

        [Test]
        public void AnUnownedPropertyEarnsNothing()
        {
            foreach (PropertyDefinitionSO property in TradeTestServices.Board.Spaces.OfType<PropertyDefinitionSO>())
                Assert.That(rents.Calculate(property, 7), Is.Zero, property.DisplayName);
        }

        private static PropertyDefinitionSO[] Group(PropertyGroup group) =>
            new PropertyGroupCatalog(TradeTestServices.Board).GetProperties(group).ToArray();
    }
}
