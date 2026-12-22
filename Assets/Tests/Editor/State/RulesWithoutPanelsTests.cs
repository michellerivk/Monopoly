using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    public sealed class RulesWithoutPanelsTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator APurchaseWaitsWhileItsPanelIsOff()
        {
            yield return Load(2);
            PlayerState buyer = Game.CurrentPlayer;
            PropertyUIController panel = Object.FindAnyObjectByType<PropertyUIController>();
            panel.enabled = false;
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(buyer, 3);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(Game.CaptureSnapshot().Purchase?.BuyerId, Is.EqualTo(buyer.PlayerId));

            panel.enabled = true;
            yield return null;
            panel.enabled = false;
            Assert.That(Game.CaptureSnapshot().Purchase, Is.Not.Null, "Hiding the panel must not decline the offer.");

            panel.enabled = true;
            yield return null;
            Buy(buyer, 3);
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(buyer));
        }

        [UnityTest]
        public IEnumerator AnAuctionStartsWhileItsPanelIsOff()
        {
            yield return Load(2);
            PlayerState buyer = Game.CurrentPlayer;
            PropertyAuctionController panel = Object.FindAnyObjectByType<PropertyAuctionController>();
            panel.enabled = false;
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(buyer, 3);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            LogAssert.Expect(LogType.Log,
                $"[Property] {buyer.DisplayName} declined {PropertyAt(3).DisplayName} and still has {buyer.Money}.");
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            Assert.That(Game.CaptureSnapshot().Auction?.CurrentBidderId, Is.EqualTo(buyer.PlayerId));

            panel.enabled = true;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<PropertyAuctionView>(), Is.Not.Null, "The running auction must appear.");
        }
    }
}
