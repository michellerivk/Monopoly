using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class GameFinishedPresenterTests
    {
        [Test]
        public void ResultsUseStateAndCountHotelsWithoutCountingTheirReplacedHouses()
        {
            PlayerState winner = new(0, "<Winner>", 2450);
            BoardState board = new();
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO hotel = GameFinishedTestAssets.Property("Space_11-Shazar_Boulevard");
            board.TrySetOwner(street, winner);
            board.TrySetOwner(hotel, winner);
            board.TrySetOwner(GameFinishedTestAssets.Property("Space_05-Reading_Railroad"), winner);
            board.TrySetOwner(GameFinishedTestAssets.Property("Space_12-Electric_Company"), winner);
            board.SetDevelopmentLevel(street, 4);
            board.SetDevelopmentLevel(hotel, 5);
            winner.MatchStatistics.RecordRentCollected(1180);
            GameFinishedPresenter presenter = new(board, new FixedPlayerColorProvider(Color.blue));

            GameFinishedModel model = presenter.Present(winner, "blue");

            Assert.That(model.WinnerName, Is.EqualTo("<Winner>"));
            Assert.That(model.PawnColor, Is.EqualTo(Color.blue));
            Assert.That(model.PawnLabel, Is.EqualTo("BLUE PAWN"));
            Assert.That(model.FinalMoney, Is.EqualTo("$2,450"));
            Assert.That(model.Properties, Is.EqualTo("4"));
            Assert.That(model.RailroadsAndUtilities, Is.EqualTo("1 / 1"));
            Assert.That(model.Buildings, Is.EqualTo("4 / 1"));
            Assert.That(model.RentCollected, Is.EqualTo("$1,180"));
        }

        [Test]
        public void NoSolventPlayersProducesAnExplicitNoWinnerResult()
        {
            GameFinishedPresenter presenter = new(new BoardState(), new FixedPlayerColorProvider(Color.blue));

            GameFinishedModel model = presenter.Present(null, null);

            Assert.That(model.WinnerName, Is.EqualTo("No winner"));
            Assert.That(model.FinalMoney, Is.EqualTo("$0"));
            Assert.That(model.Buildings, Is.EqualTo("0 / 0"));
        }
    }
}
