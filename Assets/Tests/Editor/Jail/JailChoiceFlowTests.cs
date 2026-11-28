using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    public sealed class JailChoiceFlowTests : PlayModeFlowFixture
    {
        private TurnController turns;
        private LocalGameSession session;
        private JailChoiceView view;
        private PlayerState player;

        [UnitySetUp]
        public IEnumerator ReachJailedPlayersNextTurn()
        {
            PlayerSetupDataStore.Set(new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("First player", "red"),
                new PlayerSetupEntry("Second player", "blue")
            }));
            yield return GameplayFlowScene.Load(2);
            turns = Object.FindAnyObjectByType<TurnController>();
            session = Object.FindAnyObjectByType<LocalGameSession>();
            view = Object.FindAnyObjectByType<JailChoiceView>(FindObjectsInactive.Include);
            GameplayTestPlayers.Arrange(session);
            player = turns.ActivePlayer;
            Assert.That(view.gameObject.activeSelf, Is.False);

            // Arrange a real Go To Jail landing, then wait for this player's next turn.
            player.MoveToSpace(26);
            LogAssert.Expect(LogType.Log, "Landed on: GoToJail");
            turns.RollDice(new DiceRoll(1, 3));
            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            Assert.That(player.IsInJail, Is.True);
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(10));
            turns.EndTurn();
            yield return CompleteOtherPlayersTurn();
            Assert.That(turns.ActivePlayer, Is.SameAs(player));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForJailChoice));
            Assert.That(view.gameObject.activeInHierarchy, Is.True);
            Assert.That(Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>().interactable, Is.False);
        }

        [UnityTest]
        public IEnumerator UnavailableChoicesAreDisabledAndOrdinaryRollCannotBypassThePanel()
        {
            SetMoney(0);
            Assert.That(FindButton("Pay Fine Button").interactable, Is.False);
            Assert.That(FindButton("Use Card Button").interactable, Is.False);
            Assert.That(FindButton("Roll For Doubles Button").interactable, Is.True);
            FindButton("Pay Fine Button").onClick.Invoke();
            FindButton("Use Card Button").onClick.Invoke();
            Assert.That(turns.TryPayJailFine(), Is.False);
            Assert.That(turns.TryUseGetOutOfJailCard(), Is.False);
            LogAssert.Expect(LogType.Warning, "The dice cannot be rolled during this turn phase.");
            turns.RollDice(new DiceRoll(1, 3));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForJailChoice));
            Assert.That(player.IsInJail, Is.True);
            // The button uses live dice. Seed a failed attempt (1, 3) and restore the shared RNG.
            UnityEngine.Random.State randomState = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(12345);
                FindButton("Roll For Doubles Button").onClick.Invoke();
            }
            finally { UnityEngine.Random.state = randomState; }

            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.RollingDice));
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
            Assert.That(player.JailTurnCount, Is.EqualTo(1));
            Assert.That(view.gameObject.activeSelf, Is.False);
            Assert.That(turns.TryPayJailFine(), Is.False);
            Assert.That(turns.TryUseGetOutOfJailCard(), Is.False);
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PayingChargesOnceAndRestoresANormalRollWithDoubles()
        {
            SetMoney(50);
            Button pay = FindButton("Pay Fine Button");
            Assert.That(pay.interactable, Is.True);
            pay.onClick.Invoke();
            pay.onClick.Invoke();
            Assert.That(player.Money, Is.Zero);
            Assert.That(player.IsInJail, Is.False);
            Assert.That(player.JailTurnCount, Is.Zero);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(view.gameObject.activeSelf, Is.False);
            Assert.That(turns.TryPayJailFine(), Is.False);
            yield return ResolvePropertyLanding(
                () => turns.RollDice(new DiceRoll(2, 2)), 14, TurnPhase.WaitingForRoll, 0);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ChanceCardReturnsToItsDeckAndRestoresANormalRoll() => VerifyCardUse(CardDeckType.Chance);

        [UnityTest]
        public IEnumerator CommunityChestCardReturnsToItsDeckAndRestoresANormalRoll() => VerifyCardUse(CardDeckType.CommunityChest);

        [UnityTest]
        public IEnumerator DoublesReleaseThePlayerWithoutAnExtraRoll()
        {
            int cash = player.Money;
            yield return ResolvePropertyLanding(
                () => Assert.That(turns.TryRollForDoubles(new DiceRoll(2, 2)), Is.True),
                14, TurnPhase.WaitingForEndTurn, cash);
            Assert.That(player.IsInJail, Is.False);
            Assert.That(player.Money, Is.EqualTo(cash));
            Assert.That(turns.TryRollForDoubles(), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FailedDoublesAttemptKeepsThePlayerJailedAndShowsChoicesNextTurn()
        {
            int cash = player.Money;
            Assert.That(turns.TryRollForDoubles(new DiceRoll(1, 3)), Is.True);
            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            Assert.That(player.IsInJail, Is.True);
            Assert.That(player.JailTurnCount, Is.EqualTo(1));
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(10));
            Assert.That(player.Money, Is.EqualTo(cash));
            Assert.That(view.gameObject.activeSelf, Is.False);
            turns.EndTurn();
            yield return CompleteOtherPlayersTurn();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForJailChoice));
            Assert.That(view.gameObject.activeSelf, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ThirdFailedAttemptPaysTheFineAndMovesUsingThatRoll()
        {
            SetMoney(50);
            player.RecordJailTurn();
            player.RecordJailTurn();
            yield return ResolvePropertyLanding(
                () => Assert.That(turns.TryRollForDoubles(new DiceRoll(1, 2)), Is.True),
                13, TurnPhase.WaitingForEndTurn, 0);
            Assert.That(player.IsInJail, Is.False);
            Assert.That(player.Money, Is.Zero);
            Assert.That(player.JailTurnCount, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ThirdFailedAttemptWithoutCashCanEndTheMatch()
        {
            SetMoney(0);
            player.RecordJailTurn();
            player.RecordJailTurn();
            Assert.That(turns.TryRollForDoubles(new DiceRoll(1, 2)), Is.True);
            yield return WaitForPhase(TurnPhase.ResolvingDebt);
            Assert.That(player.IsBankrupt, Is.False);
            Assert.That(Object.FindAnyObjectByType<BoardSpaceResolver>().Payments.TryDeclareBankruptcy(), Is.True);
            Assert.That(player.IsBankrupt, Is.True);
            Assert.That(session.IsGameOver, Is.True);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.GameOver));
            Assert.That(view.gameObject.activeSelf, Is.False);
            Assert.That(Object.FindAnyObjectByType<GameFinishedView>().gameObject.activeSelf, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator VerifyCardUse(CardDeckType deckType)
        {
            SetMoney(0);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            CyclingCardDeck deck = JailChoiceTestCards.GiveRetainedCard(cards, player, deckType);
            int countWhileHeld = deck.Count;
            Button useCard = FindButton("Use Card Button");
            Assert.That(useCard.interactable, Is.True, "Card-count changes must refresh the open panel.");
            useCard.onClick.Invoke();
            useCard.onClick.Invoke();
            Assert.That(player.IsInJail, Is.False);
            Assert.That(player.GetOutOfJailCardCount, Is.Zero);
            Assert.That(player.Money, Is.Zero);
            Assert.That(deck.Count, Is.EqualTo(countWhileHeld + 1));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(cards.TryUseGetOutOfJailCard(player), Is.False);
            Assert.That(view.gameObject.activeSelf, Is.False);
            yield return ResolvePropertyLanding(
                () => turns.RollDice(new DiceRoll(2, 2)), 14, TurnPhase.WaitingForRoll, 0);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ThirdFailedAttemptCanMortgageBeforeLeavingJailAndMoving()
        {
            SetMoney(0);
            BoardSpaceResolver resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            resolver.BoardState.TrySetOwner(GameFinishedTestAssets.Property("Space_05-Reading_Railroad"), player);
            player.RecordJailTurn();
            player.RecordJailTurn();
            Assert.That(turns.TryRollForDoubles(new DiceRoll(1, 2)), Is.True);
            yield return WaitForPhase(TurnPhase.ResolvingDebt);
            Assert.That(player.IsInJail, Is.True);
            Assert.That(resolver.Payments.CurrentDebt.Payment.Reason, Is.EqualTo(PaymentReason.JailFine));
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(10));
            DebtFlowTestDriver.Choose(FinanceAction.Mortgage);
            PropertyDefinitionSO destination = (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(13);
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            LogAssert.Expect(LogType.Log,
                $"[Property] {player.DisplayName} landed on unowned {destination.DisplayName} (${destination.PurchasePrice}).");
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            yield return WaitForPhase(TurnPhase.ResolvingSpace);
            yield return PropertyAuctionTestDriver.WithdrawEveryoneAndContinue();
            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            Assert.That(player.IsInJail, Is.False);
            Assert.That(player.IsBankrupt, Is.False);
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(13));
            Assert.That(player.Money, Is.EqualTo(50));
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator CompleteOtherPlayersTurn()
        {
            turns.ActivePlayer.MoveToSpace(17);
            LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            turns.EndTurn();
        }

        private IEnumerator ResolvePropertyLanding(Action roll, int destination, TurnPhase expectedPhase, int cash)
        {
            BoardView board = Object.FindAnyObjectByType<BoardView>();
            PropertyDefinitionSO property = (PropertyDefinitionSO)board.Definition.GetSpaceAt(destination);
            LogAssert.Expect(LogType.Log, "Landed on: " + property.SpaceType);
            LogAssert.Expect(LogType.Log,
                $"[Property] {player.DisplayName} landed on unowned {property.DisplayName} (${property.PurchasePrice}).");
            bool canPurchase = cash >= property.PurchasePrice;
            if (canPurchase)
            {
                LogAssert.Expect(LogType.Log,
                    $"[Property] {player.DisplayName} declined {property.DisplayName} and still has {cash}.");
            }
            roll();
            yield return WaitForPhase(TurnPhase.ResolvingSpace);
            if (canPurchase) Object.FindAnyObjectByType<PropertyUIController>().Decline();
            yield return PropertyAuctionTestDriver.WithdrawEveryoneAndContinue();
            yield return WaitForPhase(expectedPhase);
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(destination));
        }

        private IEnumerator WaitForPhase(TurnPhase phase)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (turns.Phase != phase && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(turns.Phase, Is.EqualTo(phase));
        }

        private Button FindButton(string name) => view.GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private void SetMoney(int amount)
        {
            GameplayTestPlayers.SetCash(player, amount);
        }
    }
}
