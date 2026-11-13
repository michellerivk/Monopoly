using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    public sealed class DebtFlowTests : PlayModeFlowFixture
    {
        private LocalGameSession session;
        private TurnController turns;
        private BoardSpaceResolver resolver;
        private BoardView board;
        private PlayerState player;
        private PlayerState other;

        [UnitySetUp]
        public IEnumerator StartMatch() => LoadMatch(2);

        private IEnumerator LoadMatch(int playerCount)
        {
            string[] ids = { "red", "blue", "green" };
            PlayerSetupDataStore.Set(new PlayerSetupData(ids.Take(playerCount)
                .Select((id, index) => new PlayerSetupEntry($"Player {index + 1}", id))));
            yield return GameplayFlowScene.Load(playerCount);
            session = Object.FindAnyObjectByType<LocalGameSession>();
            turns = Object.FindAnyObjectByType<TurnController>();
            resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            board = Object.FindAnyObjectByType<BoardView>();
            GameplayTestPlayers.Arrange(session);
            player = session.CurrentPlayer;
            other = session.PawnControllers.Select(pawn => pawn.PlayerState).First(candidate => candidate != player);
            Assert.That(DebtFlowTestDriver.View.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator MortgagePaysTaxAndAllThreePropertyDisplaysRefresh()
        {
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            resolver.BoardState.TrySetOwner(rail, player);
            GameplayTestPlayers.SetCash(player, 100);
            LogAssert.Expect(LogType.Log, "Landed on: Tax");
            turns.RollDice(new DiceRoll(1, 3));
            yield return WaitFor(() => turns.Phase == TurnPhase.ResolvingDebt);
            Assert.That(resolver.Payments.CurrentDebt.Payment.Amount, Is.EqualTo(200));
            Assert.That(player.IsBankrupt, Is.False);
            Assert.That(DebtFlowTestDriver.Button(FinanceAction.Close).gameObject.activeSelf, Is.False);
            Assert.That(DebtFlowTestDriver.Button(FinanceAction.DeclareBankruptcy).interactable, Is.False);
            Assert.That(Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>().interactable, Is.False);
            Assert.That(Object.FindAnyObjectByType<EndTurnButtonController>().GetComponent<Button>().interactable, Is.False);
            Assert.That(Object.FindAnyObjectByType<BoardSpaceInteractionRouter>(FindObjectsInactive.Include).enabled, Is.False);
            LogAssert.Expect(LogType.Warning, "The dice cannot be rolled during this turn phase.");
            turns.RollDice(new DiceRoll(6, 6));
            LogAssert.Expect(LogType.Warning, "The turn cannot end before board-space resolution is complete.");
            turns.EndTurn();
            DebtFlowTestDriver.Choose(FinanceAction.Mortgage);
            Assert.That(player.Money, Is.EqualTo(200));
            Assert.That(resolver.BoardState.Mortgages.IsMortgaged(rail), Is.True);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(player.Money, Is.Zero);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            Assert.That(DebtFlowTestDriver.View.gameObject.activeSelf, Is.False);
            Assert.That(board.GetSpaceView(rail).GetComponentsInChildren<TMP_Text>(true)
                .Any(text => text.text.Contains("MORTGAGED")), Is.True, "Board tile must show the mortgage.");
            Assert.That(Object.FindAnyObjectByType<PropertiesWindowView>().GetComponentsInChildren<TMP_Text>(true)
                .Any(text => text.text.Contains("[MORTGAGED]")), Is.True, "Owned-property list must show the mortgage.");
            Object.FindAnyObjectByType<BoardSpaceInteractionRouter>().Click(rail);
            PropertyDetailsView details = Object.FindAnyObjectByType<PropertyDetailsView>();
            Assert.That(details.GetComponentsInChildren<TMP_Text>().Any(text => text.text.Contains("MORTGAGED | Repay $110")), Is.True);
            Assert.That(details.GetComponentsInChildren<TMP_Text>().Any(text => text.text == "No rent while mortgaged."), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BuildingsCanBeSoldDuringDebtBeforePaying()
        {
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            foreach (PropertyDefinitionSO member in new PropertyGroupCatalog(board.Definition).GetProperties(street.Group))
            {
                resolver.BoardState.TrySetOwner(member, player);
                resolver.BoardState.SetDevelopmentLevel(member, 1);
            }
            GameplayTestPlayers.SetCash(player, 175);
            LogAssert.Expect(LogType.Log, "Landed on: Tax");
            turns.RollDice(new DiceRoll(1, 3));
            yield return WaitFor(() => turns.Phase == TurnPhase.ResolvingDebt);
            Assert.That(DebtFlowTestDriver.Button(FinanceAction.Mortgage).interactable, Is.False);
            DebtFlowTestDriver.Choose(FinanceAction.SellBuilding);
            Assert.That(player.Money, Is.EqualTo(200));
            Assert.That(DebtFlowTestDriver.Button(FinanceAction.Mortgage).interactable, Is.False,
                "A building remains on the other street.");
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(player.IsBankrupt, Is.False);
            Assert.That(player.Money, Is.Zero);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PlayerBankruptcyTransfersMortgageCashAndHeldCardAndEndsTheMatchOnce()
        {
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            resolver.BoardState.TrySetOwner(street, player);
            resolver.BoardState.TrySetOwner(rail, other);
            new MortgageService(resolver.BoardState, new PropertyGroupCatalog(board.Definition)).TryMortgage(player, street);
            GameplayTestPlayers.SetCash(player, 10);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            CyclingCardDeck deck = JailChoiceTestCards.GiveRetainedCard(cards, player, CardDeckType.Chance);
            int deckCount = deck.Count;
            int bankruptcies = 0;
            int endings = 0;
            resolver.Payments.BankruptcySettled += _ => bankruptcies++;
            session.GameEnded += _ => endings++;
            LogAssert.Expect(LogType.Log, "Landed on: Railroad");
            LogAssert.Expect(LogType.Log,
                $"[Property] {player.DisplayName} could not pay $25 rent for {rail.DisplayName} and was declared bankrupt.");
            turns.RollDice(new DiceRoll(1, 4));
            yield return WaitFor(() => turns.Phase == TurnPhase.ResolvingDebt);
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            Assert.That(session.Winner, Is.SameAs(other));
            Assert.That(session.GetPawnForPlayer(player).gameObject.activeSelf, Is.False);
            Assert.That(resolver.BoardState.GetOwner(street), Is.SameAs(other));
            Assert.That(resolver.BoardState.Mortgages.IsMortgaged(street), Is.True);
            Assert.That(other.Money, Is.EqualTo(1510));
            Assert.That(other.MatchStatistics.RentCollected, Is.EqualTo(10));
            Assert.That(player.OwnedProperties, Is.Empty);
            Assert.That(player.GetOutOfJailCardCount, Is.Zero);
            Assert.That(other.GetOutOfJailCardCount, Is.EqualTo(1));
            Assert.That(deck.Count, Is.EqualTo(deckCount), "Transferred cards remain out of their source deck.");
            other.EnterJail();
            Assert.That(cards.TryUseGetOutOfJailCard(other), Is.True);
            Assert.That(deck.Count, Is.EqualTo(deckCount + 1));
            Assert.That(resolver.Payments.TryDeclareBankruptcy(), Is.False);
            session.CheckForGameEnd();
            Assert.That(bankruptcies, Is.EqualTo(1));
            Assert.That(endings, Is.EqualTo(1));
            Assert.That(DebtFlowTestDriver.View.gameObject.activeSelf, Is.False);
            Object.FindAnyObjectByType<GameFinishedView>().GetComponentsInChildren<Button>()
                .Single(button => button.name == "Play Again Button").onClick.Invoke();
            yield return WaitFor(() => session == null);
            yield return GameplayFlowScene.WaitUntilReady(2);
            LocalGameSession freshSession = Object.FindAnyObjectByType<LocalGameSession>();
            BoardSpaceResolver freshResolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            Assert.That(freshSession.IsGameOver, Is.False);
            Assert.That(freshResolver.Payments.CurrentDebt, Is.Null);
            Assert.That(freshResolver.BoardState.GetOwner(street), Is.Null);
            Assert.That(freshResolver.BoardState.Mortgages.IsMortgaged(street), Is.False);
            Assert.That(DebtFlowTestDriver.View.gameObject.activeSelf, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BankBankruptcyReturnsPropertiesAndCardsToTheirDecks()
        {
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            resolver.BoardState.TrySetOwner(street, player);
            new MortgageService(resolver.BoardState, new PropertyGroupCatalog(board.Definition)).TryMortgage(player, street);
            GameplayTestPlayers.SetCash(player, 0);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            CyclingCardDeck chance = JailChoiceTestCards.GiveRetainedCard(cards, player, CardDeckType.Chance);
            CyclingCardDeck chest = JailChoiceTestCards.GiveRetainedCard(cards, player, CardDeckType.CommunityChest);
            int chanceCount = chance.Count;
            int chestCount = chest.Count;
            LogAssert.Expect(LogType.Log, "Landed on: Tax");
            turns.RollDice(new DiceRoll(1, 3));
            yield return WaitFor(() => turns.Phase == TurnPhase.ResolvingDebt);
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            Assert.That(resolver.BoardState.GetOwner(street), Is.Null);
            Assert.That(resolver.BoardState.Mortgages.IsMortgaged(street), Is.False);
            Assert.That(player.GetOutOfJailCardCount, Is.Zero);
            Assert.That(chance.Count, Is.EqualTo(chanceCount + 1));
            Assert.That(chest.Count, Is.EqualTo(chestCount + 1));
            Assert.That(session.IsGameOver, Is.True);
            Assert.That(session.GetPawnForPlayer(player).gameObject.activeSelf, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NegativeMoneyCardWaitsForDebtAndReturnsToItsDeckAfterPayment()
        {
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            resolver.BoardState.TrySetOwner(street, player);
            GameplayTestPlayers.SetCash(player, 0);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            CyclingCardDeck deck = DebtTestCardDeck.SetNext(cards, CardDeckType.Chance,
                "Assets/Data/Cards/Chance/13 Speeding Fine.asset");
            LogAssert.Expect(LogType.Log, "Landed on: Chance");
            turns.RollDice(new DiceRoll(1, 6));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single().onClick.Invoke();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingDebt));
            Assert.That(resolver.Payments.CurrentDebt.Payment.Reason, Is.EqualTo(PaymentReason.Card));
            Assert.That(deck.Count, Is.Zero, "The active card stays out of the deck until its payment completes.");
            DebtFlowTestDriver.Choose(FinanceAction.Mortgage);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(player.Money, Is.EqualTo(15));
            Assert.That(deck.Count, Is.EqualTo(1));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            Assert.That(player.IsBankrupt, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DetailCardOpensNormalMortgageManagementAndRedemptionChargesTheFee()
        {
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            resolver.BoardState.TrySetOwner(rail, player);
            GameplayTestPlayers.SetCash(player, 100);
            Object.FindAnyObjectByType<BoardSpaceInteractionRouter>().Click(rail);
            PropertyDetailsView details = Object.FindAnyObjectByType<PropertyDetailsView>();
            details.GetComponentsInChildren<Button>().Single(button => button.name == "Manage Mortgage").onClick.Invoke();
            Assert.That(DebtFlowTestDriver.View.gameObject.activeSelf, Is.True);
            DebtFlowTestDriver.Choose(FinanceAction.Mortgage);
            Assert.That(player.Money, Is.EqualTo(200));
            DebtFlowTestDriver.Choose(FinanceAction.Unmortgage);
            Assert.That(player.Money, Is.EqualTo(90));
            Assert.That(resolver.BoardState.Mortgages.IsMortgaged(rail), Is.False);
            DebtFlowTestDriver.Choose(FinanceAction.Close);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(Object.FindAnyObjectByType<BoardSpaceInteractionRouter>().enabled, Is.True);
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BankruptActivePlayerIsSkippedWhenTwoOpponentsRemain()
        {
            yield return LoadMatch(3);
            GameplayTestPlayers.SetCash(player, 0);
            LogAssert.Expect(LogType.Log, "Landed on: Tax");
            turns.RollDice(new DiceRoll(1, 3));
            yield return WaitFor(() => turns.Phase == TurnPhase.ResolvingDebt);
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            Assert.That(player.IsBankrupt, Is.True);
            Assert.That(session.GetPawnForPlayer(player).gameObject.activeSelf, Is.False);
            Assert.That(session.IsGameOver, Is.False);
            Assert.That(session.CurrentPlayer, Is.Not.SameAs(player));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(DebtFlowTestDriver.View.gameObject.activeSelf, Is.False);
            Assert.That(Object.FindAnyObjectByType<BoardSpaceInteractionRouter>().enabled, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CollectingCardFinishesBothOffTurnDebtsBeforeShowingTheWinner()
        {
            yield return LoadMatch(3);
            foreach (PawnController pawn in session.PawnControllers)
                if (pawn.PlayerState != player) GameplayTestPlayers.SetCash(pawn.PlayerState, 0);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            CyclingCardDeck deck = DebtTestCardDeck.SetNext(cards, CardDeckType.CommunityChest,
                "Assets/Data/Cards/CommunityChest/09 Birthday.asset");
            int bankruptcies = 0;
            int endings = 0;
            resolver.Payments.BankruptcySettled += _ => bankruptcies++;
            session.GameEnded += _ => endings++;
            player.MoveToSpace(14);
            LogAssert.Expect(LogType.Log, "Landed on: CommunityChest");
            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single().onClick.Invoke();
            Assert.That(resolver.Payments.CurrentDebt.Payment.Debtor, Is.Not.SameAs(player));
            Assert.That(resolver.Payments.CurrentDebt.Payment.Creditor, Is.SameAs(player));
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            Assert.That(session.IsGameOver, Is.False);
            Assert.That(bankruptcies, Is.EqualTo(1));
            Assert.That(deck.Count, Is.Zero);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingDebt));
            DebtFlowTestDriver.Choose(FinanceAction.DeclareBankruptcy);
            Assert.That(bankruptcies, Is.EqualTo(2));
            Assert.That(endings, Is.EqualTo(1));
            Assert.That(deck.Count, Is.EqualTo(1));
            Assert.That(session.Winner, Is.SameAs(player));
            Assert.That(player.Money, Is.EqualTo(1500));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.GameOver));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RepairsKeepTheirOriginalBillWhileBuildingsAreSoldToPayIt()
        {
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            resolver.BoardState.TrySetOwner(street, player);
            resolver.BoardState.SetDevelopmentLevel(street, 1);
            GameplayTestPlayers.SetCash(player, 0);
            DebtTestCardDeck.SetNext(Object.FindAnyObjectByType<CardResolutionController>(), CardDeckType.Chance,
                "Assets/Data/Cards/Chance/12 General Repairs.asset");
            LogAssert.Expect(LogType.Log, "Landed on: Chance");
            turns.RollDice(new DiceRoll(1, 6));
            yield return WaitFor(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single().onClick.Invoke();
            Assert.That(resolver.Payments.CurrentDebt.Payment.Reason, Is.EqualTo(PaymentReason.Repairs));
            Assert.That(resolver.Payments.CurrentDebt.Payment.Amount, Is.EqualTo(25));
            DebtFlowTestDriver.Choose(FinanceAction.SellBuilding);
            Assert.That(resolver.BoardState.GetDevelopmentLevel(street), Is.Zero);
            Assert.That(resolver.Payments.CurrentDebt.Payment.Amount, Is.EqualTo(25));
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(player.Money, Is.Zero);
            Assert.That(player.IsBankrupt, Is.False);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            LogAssert.NoUnexpectedReceived();
        }

        private static IEnumerator WaitFor(Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "The expected debt/board state was not reached.");
        }
    }
}
