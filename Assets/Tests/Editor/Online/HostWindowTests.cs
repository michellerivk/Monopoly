using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    // The host's computer decides the moves of its guests. Its own windows have to follow, although nobody clicked them.
    public sealed class HostWindowTests : PlayModeFlowFixture
    {
        private static readonly PlayerSetupData Players = new(new[]
        {
            new PlayerSetupEntry("Dana", "white"),
            new PlayerSetupEntry("Alex", "cyan"),
            new PlayerSetupEntry("Noa", "black")
        });

        private RecordingMatchLink link;

        [UnityTest]
        public IEnumerator ThePropertyCardClosesWhenAGuestDecides()
        {
            yield return LoadAsHost();
            int buyer = Game.ActivePlayerIndex, other = (buyer + 1) % 3, host = (buyer + 2) % 3;

            GuestRolls(new DiceRoll(1, 2), host);
            yield return WaitFor(() => PropertyCard().activeSelf);
            Decide(buyer, GameCommandKind.BuyProperty, 3);
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Assert.That(PropertyCard().activeSelf, Is.False, "The guest bought it, so there is nothing left to show.");

            Decide(buyer, GameCommandKind.EndTurn);
            GuestRolls(new DiceRoll(2, 3), host);
            yield return WaitFor(() => PropertyCard().activeSelf);
            Decide(other, GameCommandKind.DeclinePurchase, 5);
            yield return WaitFor(() => Object.FindAnyObjectByType<PropertyAuctionView>() != null);
            Assert.That(PropertyCard().activeSelf, Is.False, "The auction takes the place of the card.");
        }

        [UnityTest]
        public IEnumerator AGuestsOfferReachesTheHost()
        {
            yield return LoadAsHost();
            int guest = Game.ActivePlayerIndex, host = (guest + 1) % 3;
            link.LocalSeat = host;
            Game.ApplySnapshot(Game.CaptureSnapshot());

            Decide(guest, GameCommandKind.OpenTrade);
            yield return null;
            Assert.That(IsTradeShown(), Is.False, "An offer is private while it is being written.");
            Offer(guest, host, 75);
            yield return WaitFor(IsTradeShown);

            Decide(guest, GameCommandKind.EditTrade);
            yield return WaitFor(() => !IsTradeShown());
            Offer(guest, host, 80);
            yield return WaitFor(IsTradeShown);
            TradeFlowTestDriver.Choose(TradeAction.Accept);
            Assert.That(Player(host).Money, Is.EqualTo(1580));
            Assert.That(IsTradeShown(), Is.True, "The result stays for a moment.");
            yield return WaitFor(() => !IsTradeShown() && Turns.Phase == TurnPhase.WaitingForRoll);

            Decide(guest, GameCommandKind.OpenTrade);
            Offer(guest, (guest + 2) % 3, 10);
            yield return WaitFor(IsTradeShown);
            Assert.That(TradeFlowTestDriver.Button(TradeAction.Accept).gameObject.activeSelf, Is.False, "Only the recipient answers.");
            Decide(guest, GameCommandKind.CancelTrade);
            yield return WaitFor(() => !IsTradeShown() && Turns.Phase == TurnPhase.WaitingForRoll);
        }

        private IEnumerator LoadAsHost()
        {
            link = new RecordingMatchLink { IsHost = true };
            MatchLaunchInput.Stage(MatchLaunch.Online(Guid.NewGuid(), Players, link));
            yield return GameplayFlowScene.Load(3);
        }

        // Only the player at this computer can choose the dice, so the host sits in the guest's seat for that moment.
        private void GuestRolls(DiceRoll roll, int host)
        {
            link.LocalSeat = Game.ActivePlayerIndex;
            Game.ApplySnapshot(Game.CaptureSnapshot());
            Turns.RollDice(roll);
            link.LocalSeat = host;
        }

        private static void Offer(int from, int to, int cash) => Decide(from, GameCommandKind.ProposeTrade,
            terms: new TradeCommandTerms(to, cash, 0, Array.Empty<int>(), Array.Empty<int>()));

        // The way a guest's move arrives at the host.
        private static void Decide(int seat, GameCommandKind kind, int? space = null, TradeCommandTerms terms = null)
        {
            MatchSnapshot match = Game.CaptureSnapshot();
            Guid decision = match.Purchase?.DecisionId ??
                (match.Turn.Phase == LogicalTurnPhase.Trading ? match.Trade.DecisionId : match.Turn.DecisionId);
            var move = new GameCommand(kind, Guid.NewGuid(), match.Revision, decision, space, trade: terms);
            Assert.That(Game.Execute(seat, move).Status, Is.EqualTo(GameCommandStatus.Accepted), kind.ToString());
        }

        private static bool IsTradeShown() => TradeFlowTestDriver.View.gameObject.activeSelf;

        private static GameObject PropertyCard()
        {
            using UnityEditor.SerializedObject card = new(Object.FindAnyObjectByType<PropertyUIController>());
            return (GameObject)card.FindProperty("purchasePanel").objectReferenceValue;
        }
    }
}
