using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    public sealed class MatchReplayTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator APlayedMatchReachesEveryStateAgainFromItsUpdates()
        {
            yield return Load(2);
            int winner = Game.ActivePlayerIndex;
            RecordedMatch match = new(Game);
            yield return PlayAMatchToTheEnd();
            Assert.That(match.Steps.Select(step => step.Update.Revision),
                Is.EqualTo(Enumerable.Range(1, match.Steps.Count).Select(revision => (long)revision)));
            TestContext.WriteLine($"{match.Steps.Count} states, largest {match.Steps.Max(step => step.State.Length)} bytes.");

            yield return Restore(match.Start, TurnPhase.WaitingForRoll);
            foreach ((string state, MatchUpdate update) in match.Steps)
            {
                byte[] content = JsonMatchStateCodec.Write(RecordedMatch.Decode(state), update);
                Assert.That(JsonMatchStateCodec.TryRead(content, out MatchSnapshot snapshot, out MatchUpdate received), Is.True);
                Game.ApplySnapshot(snapshot, received);
                Assert.That(RecordedMatch.Encode(Game.CaptureSnapshot()), Is.EqualTo(state), $"Revision {update.Revision}");
                yield return WaitUntilShown(snapshot);
            }

            Assert.That(Game.Winner, Is.SameAs(Player(winner)));
            Assert.That(Object.FindAnyObjectByType<GameFinishedView>(), Is.Not.Null);
            Assert.That(Game.PawnControllers[winner].gameObject.activeSelf, Is.True);
            Assert.That(Game.PawnControllers[1 - winner].gameObject.activeSelf, Is.False);
            AssertPawnStandsOn(winner, Player(winner).CurrentSpaceIndex);
        }

        [UnityTest]
        public IEnumerator AJumpShowsTheStateAtOnceAndDropsRunningAnimations()
        {
            yield return Load(2);
            int seat = Game.ActivePlayerIndex;
            MatchSnapshot start = Game.CaptureSnapshot();
            Turns.RollDice(new DiceRoll(1, 2));
            MatchSnapshot rolled = Game.CaptureSnapshot();
            DicePairView dice = Object.FindAnyObjectByType<DicePairView>();
            Assert.That(dice.IsRolling, Is.True);

            Game.ApplySnapshot(start);
            Assert.That(dice.IsRolling, Is.False);
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll), "Nothing of the dropped roll may still play.");
            Assert.That(PurchasePanelIsOpen(), Is.False);
            AssertPawnStandsOn(seat, 0);

            Game.ApplySnapshot(rolled);
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            Assert.That(PurchasePanelIsOpen(), Is.True);
            AssertPawnStandsOn(seat, 3);

            Buy(Player(seat), 3);
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(Player(seat)));
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));

            string foreign = RecordedMatch.Encode(rolled).Replace(rolled.MatchId.ToString(), Guid.NewGuid().ToString());
            Assert.Throws<InvalidOperationException>(() => Game.ApplySnapshot(RecordedMatch.Decode(foreign)));
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
        }

        // Covers a purchase, rent, an auction, a trade, a card, jail and a bankruptcy.
        private static IEnumerator PlayAMatchToTheEnd()
        {
            PlayerState first = Game.CurrentPlayer;
            PlayerState second = Player(1 - first.PlayerId);

            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(PurchasePanelIsOpen);
            Buy(first, 3);
            Turns.EndTurn();

            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Assert.That(second.Money, Is.LessThan(1500), "The visitor must have paid rent.");
            Turns.EndTurn();

            Turns.RollDice(new DiceRoll(1, 1));
            yield return WaitFor(PurchasePanelIsOpen);
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            Object.FindAnyObjectByType<PropertyAuctionView>().GetComponentInChildren<TMP_InputField>(true).text = "40";
            AuctionButton("Auction Bid Button").onClick.Invoke();
            AuctionButton("Auction Withdraw Button").onClick.Invoke();
            AuctionButton("Auction Continue Button").onClick.Invoke();
            Assert.That(Board.BoardState.GetOwner(PropertyAt(5)), Is.SameAs(first));

            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "75";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            TradeFlowTestDriver.Choose(TradeAction.Accept);
            TradeFlowTestDriver.Choose(TradeAction.Close);

            DebtTestCardDeck.SetNext(Object.FindAnyObjectByType<CardResolutionController>(), CardDeckType.Chance,
                "Assets/Data/Cards/Chance/03 Advance To Bialik Street.asset", preserveDeck: true);
            Turns.RollDice(new DiceRoll(1, 1));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single().onClick.Invoke();
            yield return WaitFor(PurchasePanelIsOpen);
            Buy(first, 24);

            Turns.RollDice(new DiceRoll(2, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Assert.That(first.IsInJail, Is.True, "The third double must lead to jail.");
            Turns.EndTurn();

            GameplayTestPlayers.SetCash(second, 0);
            second.MoveToSpace(1);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingDebt);
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            Assert.That(Game.IsGameOver, Is.True);
        }

        private static IEnumerator WaitUntilShown(MatchSnapshot snapshot)
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!IsShown(snapshot) && Time.realtimeSinceStartup < deadline)
            {
                CloseResults();
                yield return null;
            }
            Assert.That(IsShown(snapshot), Is.True, $"Revision {snapshot.Revision} ({snapshot.Turn.Phase}) is not on screen. " +
                $"Phase={Turns.Phase}, purchase={PurchasePanelIsOpen()}, card={IsOpen<CardPopupView>()}, " +
                $"auction={IsOpen<PropertyAuctionView>()}, trade={IsOpen<TradeView>()}, finance={IsOpen<PropertyFinanceView>()}");
        }

        private static bool IsShown(MatchSnapshot snapshot) =>
            Turns.Phase == PhaseOf(snapshot) &&
            PurchasePanelIsOpen() == (snapshot.Purchase != null) &&
            IsOpen<CardPopupView>() == (snapshot.Card?.Stage == CardProgressStage.AwaitingAcknowledgement) &&
            IsOpen<PropertyAuctionView>() == (snapshot.Auction?.Settled == false) &&
            IsOpen<TradeView>() == (snapshot.Turn.Phase == LogicalTurnPhase.Trading) &&
            IsOpen<PropertyFinanceView>() == (snapshot.Debt != null);

        private static TurnPhase PhaseOf(MatchSnapshot snapshot) =>
            snapshot.Turn.Phase == LogicalTurnPhase.ResolvingLanding
                ? TurnPhase.ResolvingSpace
                : (TurnPhase)Enum.Parse(typeof(TurnPhase), snapshot.Turn.Phase.ToString());

        // The results of an auction and a trade stay on screen until someone closes them.
        private static void CloseResults()
        {
            if (IsOpen<PropertyAuctionView>() && AuctionButton("Auction Continue Button").gameObject.activeSelf)
                AuctionButton("Auction Continue Button").onClick.Invoke();
            if (IsOpen<TradeView>() && Game.CaptureSnapshot().Trade?.Stage == TradeStage.Accepted)
                TradeFlowTestDriver.Choose(TradeAction.Close);
        }

        private static bool IsOpen<T>() where T : Component => Object.FindAnyObjectByType<T>() != null;

        private static Button AuctionButton(string name) => Object.FindAnyObjectByType<PropertyAuctionView>()
            .GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private static bool PurchasePanelIsOpen()
        {
            using SerializedObject panel = new(Object.FindAnyObjectByType<PropertyUIController>(FindObjectsInactive.Include));
            return ((GameObject)panel.FindProperty("purchasePanel").objectReferenceValue).activeSelf;
        }

        // Several pawns on one space stand next to its middle.
        private static void AssertPawnStandsOn(int seat, int space) =>
            Assert.That(Vector3.Distance(Game.PawnControllers[seat].GetComponentInChildren<PawnView>().transform.position,
                Object.FindAnyObjectByType<BoardView>().GetSpaceViewAt(space).PawnAnchor.position), Is.LessThan(0.6f));
    }
}
