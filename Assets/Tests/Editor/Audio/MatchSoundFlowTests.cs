using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Monopoly.Tests.MatchSnapshotTestDriver;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Plays real moves and counts every sound.
    public sealed class MatchSoundFlowTests : PlayModeFlowFixture
    {
        private static readonly string[] RollOfThree = { "dieHit", "dieHit", "pawnStep", "pawnStep", "pawnStep" };

        private readonly MatchSoundListener listener = new();

        [TearDown]
        public void StopListening() => listener.Dispose();

        [UnityTest]
        public IEnumerator ARollIsHeardOncePerDieAndOncePerSpace()
        {
            yield return Load(2);
            listener.Listen();

            Turns.RollDice(new DiceRoll(1, 2));
            Assert.That(listener.Heard, Is.Empty, "The rules are done, but nothing has moved yet.");
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(listener.Heard, Is.EqualTo(RollOfThree));

            Object.FindAnyObjectByType<PropertyUIController>().Buy();
            Assert.That(listener.Heard, Is.EqualTo(RollOfThree.Append("propertyBought")));
            Turns.EndTurn();
            Assert.That(listener.Heard, Is.EqualTo(RollOfThree.Append("propertyBought").Append("turnStarted")));
        }

        [UnityTest]
        public IEnumerator AnAuctionResultIsHeardWhileItsWindowIsStillOpen()
        {
            yield return Load(2);
            listener.Listen();
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            Assert.That(listener.Times("auctionStarted"), Is.EqualTo(1));

            PropertyAuctionView view = Object.FindAnyObjectByType<PropertyAuctionView>();
            view.GetComponentInChildren<TMP_InputField>(true).text = "10";
            ButtonOf(view, "Auction Bid Button").onClick.Invoke();
            Assert.That(listener.Times("auctionBid"), Is.EqualTo(1));
            Assert.That(listener.Times("auctionWon"), Is.Zero);

            ButtonOf(view, "Auction Withdraw Button").onClick.Invoke();
            Assert.That(ButtonOf(view, "Auction Continue Button").gameObject.activeInHierarchy, Is.True);
            Assert.That(listener.Times("auctionWon"), Is.EqualTo(1));
            Assert.That(listener.Times("auctionBid"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ATradeIsHeardWhenItIsOfferedAndAnswered()
        {
            yield return Load(2);
            listener.Listen();
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "75";
            Assert.That(listener.Heard, Is.Empty);

            TradeFlowTestDriver.Choose(TradeAction.Propose);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "tradeOffered" }));

            TradeFlowTestDriver.Choose(TradeAction.Accept);
            Assert.That(TradeFlowTestDriver.View.gameObject.activeInHierarchy, Is.True);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "tradeAccepted", "tradeOffered" }));
        }

        [UnityTest]
        public IEnumerator BuildingAndMortgagingAreHeard()
        {
            yield return Load(2);
            foreach (int space in new[] { 1, 3 }) Board.BoardState.TrySetOwner(PropertyAt(space), Game.CurrentPlayer);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            listener.Listen();

            Manage(GameCommandKind.BuyDevelopment, 3);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "buildingBought" }));
            Manage(GameCommandKind.SellDevelopment, 3);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "buildingBought", "buildingSold" }));
            Manage(GameCommandKind.MortgageProperty, 1);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "buildingBought", "buildingSold", "propertyMortgaged" }));
            Manage(GameCommandKind.RedeemMortgage, 1);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "buildingBought", "buildingSold", "mortgageRedeemed", "propertyMortgaged" }));
        }

        [UnityTest]
        public IEnumerator ADrawnCardIsHeard()
        {
            yield return Load(2);
            listener.Listen();
            Turns.RollDice(new DiceRoll(3, 4));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);

            Assert.That(listener.Times("cardDrawn"), Is.EqualTo(1));
            Assert.That(listener.Times("pawnStep"), Is.EqualTo(7));
        }

        private static Button ButtonOf(PropertyAuctionView view, string name) =>
            view.GetComponentsInChildren<Button>(true).Single(button => button.name == name);
    }
}
