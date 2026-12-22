using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    // Plays a local game, then shows its states to a guest who is once a spectator and once the acting player.
    public sealed class OnlineScreensTests : PlayModeFlowFixture
    {
        private static readonly PlayerSetupData Players = new(new[]
        {
            new PlayerSetupEntry("First", "red"), new PlayerSetupEntry("Second", "blue"), new PlayerSetupEntry("Third", "green")
        });

        private RecordingMatchLink link;

        [UnityTest]
        public IEnumerator EveryoneSeesADecisionButOnlyOnePlayerCanTakeIt()
        {
            yield return Load(3);
            int active = Game.ActivePlayerIndex, next = (active + 1) % 3, last = (active + 2) % 3;
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            MatchSnapshot purchase = Game.CaptureSnapshot();
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            MatchSnapshot auction = Game.CaptureSnapshot();
            for (int bidder = 0; bidder < 3; bidder++) AuctionButton("Auction Withdraw Button").onClick.Invoke();
            AuctionButton("Auction Continue Button").onClick.Invoke();

            TradeFlowTestDriver.Choose(TradeAction.Open);
            MatchSnapshot draft = Game.CaptureSnapshot();
            TradeFlowTestDriver.Cash(true).text = "75";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            MatchSnapshot review = Game.CaptureSnapshot();
            TradeFlowTestDriver.Choose(TradeAction.Decline);
            TradeFlowTestDriver.Choose(TradeAction.Close);
            Turns.EndTurn();

            DebtTestCardDeck.SetNext(Object.FindAnyObjectByType<CardResolutionController>(), CardDeckType.Chance,
                "Assets/Data/Cards/Chance/08 Bank Dividend.asset", preserveDeck: true);
            Turns.RollDice(new DiceRoll(1, 6));
            yield return WaitFor(IsOpen<CardPopupView>);
            MatchSnapshot card = Game.CaptureSnapshot();
            CardButton().onClick.Invoke();
            Turns.EndTurn();

            GameplayTestPlayers.SetCash(Player(last), 0);
            Player(last).MoveToSpace(1);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingDebt);
            MatchSnapshot debt = Game.CaptureSnapshot();

            yield return OpenGuest(purchase);
            foreach (int seat in new[] { next, active })
            {
                bool isActing = seat == active;
                ShowTo(seat, purchase);
                Assert.That(PurchaseButton("buyButton").interactable, Is.EqualTo(isActing));
                Assert.That(PurchaseButton("declineButton").interactable, Is.EqualTo(isActing));
                Assert.That(HudText("playerNameText"), Is.EqualTo($"You · {Player(seat).DisplayName}"));
                Assert.That(HudText("currentPlayerText"), Is.EqualTo(isActing ? "Your turn" : $"{Player(active).DisplayName}'s turn"));
                string waitingFor = isActing ? null : $"{Player(active).DisplayName} is deciding about {PropertyAt(3).DisplayName}";
                yield return WaitFor(() => ActivityText() == waitingFor);

                ShowTo(seat, auction);
                Assert.That(AuctionButton("Auction Bid Button").interactable, Is.EqualTo(isActing));
                Assert.That(AuctionButton("Auction Withdraw Button").interactable, Is.EqualTo(isActing));
            }

            int recipient = review.Trade.RecipientId.Value, watcher = 3 - active - recipient;
            foreach (int seat in new[] { watcher, recipient, active })
            {
                ShowTo(seat, draft);
                Assert.That(IsOpen<TradeView>(), Is.EqualTo(seat == active), "Only its author sees an offer that is being written.");
                ShowTo(seat, review);
                Assert.That(IsOpen<TradeView>(), Is.True);
                Assert.That(TradeFlowTestDriver.Button(TradeAction.Accept).gameObject.activeSelf, Is.EqualTo(seat == recipient));
                Assert.That(TradeFlowTestDriver.Button(TradeAction.Decline).gameObject.activeSelf, Is.EqualTo(seat == recipient));
                Assert.That(TradeFlowTestDriver.Button(TradeAction.Edit).gameObject.activeSelf, Is.EqualTo(seat == active));
            }

            foreach (int seat in new[] { active, next })
            {
                ShowTo(seat, card);
                Assert.That(CardButton().interactable, Is.EqualTo(seat == next));
            }

            foreach (int seat in new[] { active, last })
            {
                ShowTo(seat, debt);
                Assert.That(IsOpen<PropertyFinanceView>(), Is.EqualTo(seat == last), "Only the debtor settles a debt.");
            }
            Assert.That(link.Sent, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ResultsCloseByThemselvesForAPlayerWhoDoesNothing()
        {
            yield return Load(3);
            MatchSnapshot start = Game.CaptureSnapshot();
            var states = new List<byte[]>();
            Game.Updated += update => states.Add(JsonMatchStateCodec.Write(Game.CaptureSnapshot(), update));
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            for (int bidder = 0; bidder < 3; bidder++) AuctionButton("Auction Withdraw Button").onClick.Invoke();
            AuctionButton("Auction Continue Button").onClick.Invoke();
            int auctionEnded = states.Count;
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "75";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            TradeFlowTestDriver.Choose(TradeAction.Accept);

            yield return OpenGuest(start);
            ShowTo((start.ActiveSeatId + 1) % 3, start);
            foreach (byte[] state in states.Take(auctionEnded)) Show(state);
            yield return WaitFor(() => IsOpen<PropertyAuctionView>() && AuctionButton("Auction Continue Button").gameObject.activeSelf);
            yield return WaitFor(() => !IsOpen<PropertyAuctionView>() && Turns.Phase == TurnPhase.WaitingForEndTurn);

            foreach (byte[] state in states.Skip(auctionEnded).Take(2)) Show(state);
            Assert.That(IsOpen<TradeView>(), Is.True);
            Show(states.Last());
            Assert.That(IsOpen<TradeView>(), Is.True, "The answer stays readable for a moment.");
            yield return WaitFor(() => !IsOpen<TradeView>() && Turns.Phase == TurnPhase.WaitingForEndTurn);
        }

        private IEnumerator OpenGuest(MatchSnapshot snapshot)
        {
            link = new RecordingMatchLink();
            MatchLaunchInput.Stage(MatchLaunch.Online(snapshot.MatchId, Players, link));
            yield return GameplayFlowScene.ReplaceScene();
            yield return null;
        }

        private void ShowTo(int seat, MatchSnapshot snapshot)
        {
            link.LocalSeat = seat;
            Show(JsonMatchStateCodec.Write(snapshot));
        }

        private static void Show(byte[] content)
        {
            Assert.That(JsonMatchStateCodec.TryRead(content, out MatchSnapshot snapshot, out MatchUpdate update), Is.True);
            Game.ApplySnapshot(snapshot, update);
        }

        private static bool IsOpen<T>() where T : Component => Object.FindAnyObjectByType<T>() != null;

        private static Button AuctionButton(string name) => Object.FindAnyObjectByType<PropertyAuctionView>()
            .GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private static Button CardButton() => Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single();

        private static Button PurchaseButton(string field) => Read<Button>(Object.FindAnyObjectByType<PropertyUIController>(), field);

        private static string HudText(string field) => Read<TMP_Text>(Object.FindAnyObjectByType<PlayerHUDController>(), field).text;

        private static string ActivityText()
        {
            var label = Object.FindAnyObjectByType<MatchActivityLabel>();
            return Read<GameObject>(label, "box").activeSelf ? Read<TMP_Text>(label, "label").text : null;
        }

        private static T Read<T>(Object owner, string field) where T : Object
        {
            using SerializedObject serialized = new(owner);
            return (T)serialized.FindProperty(field).objectReferenceValue;
        }
    }
}
