using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    public sealed class MatchSnapshotFlowTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator PurchaseMatchesUninterruptedPlayAndRetainsAcceptedCommandReceipt()
        {
            yield return Load(2);
            int seat = Game.ActivePlayerIndex;
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(Game.CurrentPlayer, 3);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            MatchSnapshot checkpoint = Game.CaptureSnapshot();
            CommandReceiptSnapshot roll = checkpoint.Receipts.Single();
            Assert.That(ViewFor(seat).DecisionId, Is.EqualTo(checkpoint.Purchase.DecisionId));
            Assert.That(ViewFor(1 - seat).DecisionId, Is.Null);

            Buy(Player(seat), 3);
            MatchSnapshot uninterrupted = Game.CaptureSnapshot();
            yield return Restore(checkpoint, TurnPhase.ResolvingSpace);
            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(Game);
            Assert.That(dispatcher.Dispatch(new GameCommandActor(seat), roll.Command).Revision, Is.EqualTo(roll.Result.Revision));
            Assert.That(dispatcher.Revision, Is.EqualTo(checkpoint.Revision));
            Assert.That(Game.CaptureSnapshot().Purchase.DecisionId, Is.EqualTo(checkpoint.Purchase.DecisionId));

            Buy(Player(seat), 3);
            MatchSnapshot resumed = Game.CaptureSnapshot();
            Assert.That(resumed.Revision, Is.EqualTo(uninterrupted.Revision));
            Assert.That(resumed.Turn.Phase, Is.EqualTo(uninterrupted.Turn.Phase));
            Assert.That(resumed.Players[seat].Money, Is.EqualTo(uninterrupted.Players[seat].Money));
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(Player(seat)));
            Assert.That(resumed.Purchase, Is.Null);
        }

        [UnityTest]
        public IEnumerator OffTurnBidderResumesAndTheWinningBidSettlesOnce()
        {
            yield return Load(2);
            PlayerState buyer = Game.CurrentPlayer;
            int ownerSeat = buyer.PlayerId;
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(buyer, 3);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            LogAssert.Expect(LogType.Log, $"[Property] {buyer.DisplayName} declined {PropertyAt(3).DisplayName} and still has {buyer.Money}.");
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            AuctionView().GetComponentInChildren<TMP_InputField>(true).text = "40";
            AuctionButton("Auction Bid Button").onClick.Invoke();
            MatchSnapshot checkpoint = Game.CaptureSnapshot();
            Assert.That(checkpoint.Auction.CurrentBidderId, Is.EqualTo(1 - ownerSeat));
            Assert.That(ViewFor(ownerSeat).DecisionId, Is.Null);

            yield return Restore(checkpoint, TurnPhase.ResolvingSpace);
            Assert.That(ViewFor(1 - ownerSeat).DecisionId, Is.EqualTo(checkpoint.Auction.DecisionId));
            AuctionButton("Auction Withdraw Button").onClick.Invoke();
            AuctionButton("Auction Continue Button").onClick.Invoke();
            MatchSnapshot settled = Game.CaptureSnapshot();
            Assert.That(settled.Auction.Awarded, Is.True);
            Assert.That(Player(ownerSeat).Money, Is.EqualTo(1460));
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(Player(ownerSeat)));

            yield return Restore(settled, TurnPhase.WaitingForEndTurn);
            Assert.That(Object.FindAnyObjectByType<PropertyAuctionView>(), Is.Null);
            Assert.That(Player(ownerSeat).Money, Is.EqualTo(1460));
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(Player(ownerSeat)));
        }

        [UnityTest]
        public IEnumerator SubmittedTradeReopensForTheRecipientWithTheOriginalTerms()
        {
            yield return Load(2);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "75";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            MatchSnapshot checkpoint = Game.CaptureSnapshot();
            Assert.That(checkpoint.Trade.Stage, Is.EqualTo(TradeStage.Review));

            yield return Restore(checkpoint, TurnPhase.Trading);
            TradeSnapshot restored = Game.CaptureSnapshot().Trade;
            Assert.That(restored.DecisionId, Is.EqualTo(checkpoint.Trade.DecisionId));
            Assert.That(restored.OfferedCash, Is.EqualTo(75));
            TradeFlowTestDriver.Choose(TradeAction.Accept);
            Assert.That(Player(restored.ProposerId).Money, Is.EqualTo(1425));
            Assert.That(Player(restored.RecipientId.Value).Money, Is.EqualTo(1575));

            MatchSnapshot settled = Game.CaptureSnapshot();
            yield return Restore(settled, TurnPhase.WaitingForRoll);
            Assert.That(Player(restored.RecipientId.Value).Money, Is.EqualTo(1575));
        }

        [UnityTest]
        public IEnumerator AwaitingCardAndItsRedirectedPurchaseEachResumeOnce()
        {
            yield return Load(2);
            SetNextCard(CardDeckType.Chance, "03 Advance To Bialik Street");
            LogAssert.Expect(LogType.Log, "Landed on: Chance");
            Turns.RollDice(new DiceRoll(1, 6));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            MatchSnapshot beforeCard = Game.CaptureSnapshot();
            Assert.That(beforeCard.Card.Stage, Is.EqualTo(CardProgressStage.AwaitingAcknowledgement));

            yield return Restore(beforeCard, TurnPhase.ResolvingSpace);
            Assert.That(Game.CaptureSnapshot().Card.Id, Is.EqualTo(beforeCard.Card.Id));
            ExpectPurchaseOffer(Game.CurrentPlayer, 24);
            AcknowledgeCard();
            yield return WaitFor(() => Game.CurrentPlayer.CurrentSpaceIndex == 24 && Turns.Phase == TurnPhase.ResolvingSpace);
            MatchSnapshot redirected = Game.CaptureSnapshot();
            Assert.That(redirected.Card, Is.Null);
            Assert.That(redirected.Decks.Single(deck => deck.Deck == CardDeckType.Chance).Cards.Last(),
                Is.EqualTo(beforeCard.Card.CardId));

            yield return Restore(redirected, TurnPhase.ResolvingSpace);
            Assert.That(Game.CurrentPlayer.CurrentSpaceIndex, Is.EqualTo(24));
            Buy(Game.CurrentPlayer, 24);
            Assert.That(Board.BoardState.GetOwner(PropertyAt(24)), Is.SameAs(Game.CurrentPlayer));
        }

        [UnityTest]
        public IEnumerator CollectionBatchResumesAtTheNextOffTurnDebt()
        {
            yield return Load(3);
            int activeSeat = Game.ActivePlayerIndex;
            foreach (PawnController pawn in Game.PawnControllers)
                if (pawn.PlayerId != activeSeat) GameplayTestPlayers.SetCash(pawn.PlayerState, 0);
            Game.CurrentPlayer.MoveToSpace(14);
            SetNextCard(CardDeckType.CommunityChest, "09 Birthday");
            LogAssert.Expect(LogType.Log, "Landed on: CommunityChest");
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            AcknowledgeCard();
            MatchSnapshot first = Game.CaptureSnapshot();
            Player(first.Debt.DebtorId).AddMoney(first.Debt.Amount);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            MatchSnapshot second = Game.CaptureSnapshot();
            Assert.That(second.Debt.DecisionId, Is.Not.EqualTo(first.Debt.DecisionId));
            Assert.That(second.Debt.DebtorId, Is.Not.EqualTo(first.Debt.DebtorId));
            Assert.That(Player(activeSeat).Money, Is.EqualTo(1500 + first.Debt.Amount));

            yield return Restore(second, TurnPhase.ResolvingDebt);
            Assert.That(ViewFor(activeSeat).DecisionId, Is.Null);
            Assert.That(ViewFor(second.Debt.DebtorId).DecisionId, Is.EqualTo(second.Debt.DecisionId));
            Player(second.Debt.DebtorId).AddMoney(second.Debt.Amount);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            MatchSnapshot finished = Game.CaptureSnapshot();
            Assert.That(finished.Debt, Is.Null);
            Assert.That(finished.Card, Is.Null);
            Assert.That(Player(activeSeat).Money, Is.EqualTo(1500 + first.Debt.Amount + second.Debt.Amount));
            Assert.That(Player(first.Debt.DebtorId).Money, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ThirdJailAttemptRetainsTheRollAndMovesAfterTheRestoredFine()
        {
            yield return Load(2);
            int seat = Game.ActivePlayerIndex;
            Game.CurrentPlayer.MoveToSpace(26);
            LogAssert.Expect(LogType.Log, "Landed on: GoToJail");
            Turns.RollDice(new DiceRoll(1, 3));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Turns.EndTurn();
            Game.CurrentPlayer.MoveToSpace(17);
            LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Turns.EndTurn();
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForJailChoice));
            PlayerState jailed = Player(seat);
            jailed.RecordJailTurn();
            jailed.RecordJailTurn();
            GameplayTestPlayers.SetCash(jailed, 0);
            Assert.That(Turns.TryRollForDoubles(new DiceRoll(1, 2)), Is.True);
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingDebt);
            MatchSnapshot checkpoint = Game.CaptureSnapshot();

            yield return Restore(checkpoint, TurnPhase.ResolvingDebt);
            Assert.That(Player(seat).IsInJail, Is.True);
            Assert.That(Game.CaptureSnapshot().Turn.Roll.Value.Total, Is.EqualTo(3));
            Player(seat).AddMoney(500);
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(Player(seat), 13);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(Player(seat).CurrentSpaceIndex, Is.EqualTo(13));
            Assert.That(Player(seat).Money, Is.EqualTo(450));
            Assert.That(Player(seat).IsInJail, Is.False);
        }

        [UnityTest]
        public IEnumerator RepairsKeepTheRecordedBillAfterLiquidationAndRestore()
        {
            yield return Load(2);
            PlayerState player = Game.CurrentPlayer;
            Board.BoardState.TrySetOwner(PropertyAt(1), player);
            Board.BoardState.SetDevelopmentLevel(PropertyAt(1), 1);
            GameplayTestPlayers.SetCash(player, 0);
            SetNextCard(CardDeckType.Chance, "12 General Repairs");
            LogAssert.Expect(LogType.Log, "Landed on: Chance");
            Turns.RollDice(new DiceRoll(1, 6));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            AcknowledgeCard();
            DebtFlowTestDriver.Choose(FinanceAction.SellBuilding);
            MatchSnapshot checkpoint = Game.CaptureSnapshot();
            Assert.That(checkpoint.Debt.Amount, Is.EqualTo(25));

            yield return Restore(checkpoint, TurnPhase.ResolvingDebt);
            Assert.That(Board.BoardState.GetDevelopmentLevel(PropertyAt(1)), Is.Zero);
            Assert.That(Board.Payments.CurrentDebt.Payment.Amount, Is.EqualTo(25));
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(Game.CurrentPlayer.Money, Is.Zero);
            Assert.That(Game.CaptureSnapshot().Card, Is.Null);
        }

        [UnityTest]
        public IEnumerator PropertyOrderDevelopmentMortgageAndPawnPositionAreHydrated()
        {
            yield return Load(2);
            int seat = Game.ActivePlayerIndex;
            PlayerState player = Game.CurrentPlayer;
            BoardView view = Object.FindAnyObjectByType<BoardView>();
            Board.BoardState.TrySetOwner(PropertyAt(5), player);
            Board.BoardState.TrySetOwner(PropertyAt(1), player);
            Board.BoardState.SetDevelopmentLevel(PropertyAt(1), 2);
            var mortgage = new MortgageService(Board.BoardState, new PropertyGroupCatalog(view.Definition));
            Assert.That(mortgage.TryMortgage(player, PropertyAt(5)), Is.True);
            player.MatchStatistics.RecordRentCollected(17);
            player.MoveToSpace(27);
            MatchSnapshot checkpoint = Game.CaptureSnapshot();

            yield return Restore(checkpoint, TurnPhase.WaitingForRoll);
            player = Player(seat);
            Assert.That(player.OwnedProperties, Is.EqualTo(new[] { PropertyAt(5), PropertyAt(1) }));
            Assert.That(player.Money, Is.EqualTo(checkpoint.Players[seat].Money));
            Assert.That(player.MatchStatistics.RentCollected, Is.EqualTo(17));
            Assert.That(Board.BoardState.GetDevelopmentLevel(PropertyAt(1)), Is.EqualTo(2));
            Assert.That(Board.BoardState.Mortgages.IsMortgaged(PropertyAt(5)), Is.True);
            view = Object.FindAnyObjectByType<BoardView>();
            PawnView pawn = Game.PawnControllers[seat].GetComponentInChildren<PawnView>();
            Assert.That(pawn.transform.position, Is.EqualTo(view.GetSpaceViewAt(27).PawnAnchor.position));
        }

        [UnityTest]
        public IEnumerator DoublesAndHeldCardKeepTheirStateAcrossRestore()
        {
            yield return Load(2);
            int seat = Game.ActivePlayerIndex;
            PlayerState player = Player(seat);
            JailChoiceTestCards.GiveRetainedCard(Object.FindAnyObjectByType<CardResolutionController>(), player, CardDeckType.Chance);
            for (int index = 0; index < 2; index++)
            {
                player.MoveToSpace(16);
                LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
                Turns.RollDice(new DiceRoll(2, 2));
                yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForRoll);
            }
            MatchSnapshot checkpoint = Game.CaptureSnapshot();
            Assert.That(checkpoint.Turn.ConsecutiveDoubles, Is.EqualTo(2));
            HeldCardSnapshot held = checkpoint.HeldCards.Single();

            yield return Restore(checkpoint, TurnPhase.WaitingForRoll);
            Assert.That(Player(seat).GetOutOfJailCardCount, Is.EqualTo(1));
            Assert.That(Game.CaptureSnapshot().HeldCards.Single().CardId, Is.EqualTo(held.CardId));
            Turns.RollDice(new DiceRoll(2, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Assert.That(Player(seat).IsInJail, Is.True);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            Assert.That(cards.TryUseGetOutOfJailCard(Player(seat)), Is.True);
            Assert.That(cards.TryUseGetOutOfJailCard(Player(seat)), Is.False);
            MatchSnapshot returned = Game.CaptureSnapshot();
            Assert.That(returned.Decks.Single(deck => deck.Deck == held.Deck).Cards.Last(), Is.EqualTo(held.CardId));
            Assert.That(returned.HeldCards, Is.Empty);
        }

        [UnityTest]
        public IEnumerator DeferredBankruptcyAndCompletedMatchRestoreWithHiddenPawns()
        {
            yield return Load(3);
            int winner = Game.ActivePlayerIndex;
            foreach (PawnController pawn in Game.PawnControllers)
                if (pawn.PlayerId != winner) GameplayTestPlayers.SetCash(pawn.PlayerState, 0);
            Game.CurrentPlayer.MoveToSpace(14);
            SetNextCard(CardDeckType.CommunityChest, "09 Birthday");
            LogAssert.Expect(LogType.Log, "Landed on: CommunityChest");
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            AcknowledgeCard();
            int firstBankrupt = Game.CaptureSnapshot().Debt.DebtorId;
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            MatchSnapshot checkpoint = Game.CaptureSnapshot();
            Assert.That(checkpoint.BankruptcyPending, Is.True);

            yield return Restore(checkpoint, TurnPhase.ResolvingDebt);
            Assert.That(Game.PawnControllers[firstBankrupt].gameObject.activeSelf, Is.False);
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            MatchSnapshot finished = Game.CaptureSnapshot();
            Assert.That(finished.WinnerId, Is.EqualTo(winner));
            Assert.That(finished.BankruptcyPending, Is.False);

            yield return Restore(finished, TurnPhase.GameOver);
            Assert.That(Game.Winner, Is.SameAs(Player(winner)));
            Assert.That(Game.PawnControllers.Where(pawn => pawn.PlayerId != winner)
                .All(pawn => !pawn.gameObject.activeSelf), Is.True);
            Assert.That(Object.FindAnyObjectByType<GameFinishedView>(), Is.Not.Null);
        }

        private static PropertyAuctionView AuctionView() => Object.FindAnyObjectByType<PropertyAuctionView>();

        private static Button AuctionButton(string name) =>
            AuctionView().GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private static void SetNextCard(CardDeckType type, string name) => DebtTestCardDeck.SetNext(
            Object.FindAnyObjectByType<CardResolutionController>(), type, $"Assets/Data/Cards/{type}/{name}.asset", preserveDeck: true);

        private static void AcknowledgeCard() =>
            Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single().onClick.Invoke();
    }
}
