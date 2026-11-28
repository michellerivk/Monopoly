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
    public sealed class TradeFlowTests : PlayModeFlowFixture
    {
        private LocalGameSession game;
        private TurnController turns;
        private BoardSpaceResolver resolver;
        private PlayerState player;
        private PlayerState partner;
        private PlayerState third;
        private PropertyDefinitionSO street;
        private PropertyDefinitionSO rail;
        private PropertyDefinitionSO utility;

        [UnitySetUp]
        public IEnumerator StartMatch()
        {
            PlayerSetupDataStore.Set(new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("First", "red"), new PlayerSetupEntry("Second", "blue"),
                new PlayerSetupEntry("Third", "green")
            }));
            yield return GameplayFlowScene.Load(3);
            game = Object.FindAnyObjectByType<LocalGameSession>();
            turns = Object.FindAnyObjectByType<TurnController>();
            resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            GameplayTestPlayers.Arrange(game);
            player = game.CurrentPlayer;
            PlayerState[] others = game.PawnControllers.Select(pawn => pawn.PlayerState).Where(state => state != player).ToArray();
            partner = others[0];
            third = others[1];
            street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            utility = GameFinishedTestAssets.Property("Space_12-Electric_Company");
            resolver.BoardState.TrySetOwner(street, player);
            resolver.BoardState.TrySetOwner(rail, player);
            resolver.BoardState.TrySetOwner(utility, partner);
            Assert.That(TradeFlowTestDriver.View.gameObject.activeSelf, Is.False);
            Assert.That(TradeFlowTestDriver.Entry.IsInteractable(), Is.True);
        }

        [UnityTest]
        public IEnumerator PropertyCashAndMortgageExchangeWaitsForReviewAndAcceptsOnce()
        {
            new MortgageService(resolver.BoardState, new PropertyGroupCatalog(TradeTestServices.Board)).TryMortgage(player, rail);
            GameplayTestPlayers.SetCash(player, 1500);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Property(street).isOn = true;
            TradeFlowTestDriver.Property(rail).isOn = true;
            TradeFlowTestDriver.Property(utility).isOn = true;
            TradeFlowTestDriver.Cash(true).text = "100";
            TradeFlowTestDriver.Cash(false).text = "50";
            Assert.That(player.Money, Is.EqualTo(1500));
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            Assert.That(TradeFlowTestDriver.Cash(true).interactable, Is.False);
            Assert.That(TradeFlowTestDriver.Property(street).interactable, Is.False);
            Assert.That(resolver.BoardState.GetOwner(street), Is.SameAs(player));
            Assert.That(TradeFlowTestDriver.View.GetComponentsInChildren<TMP_Text>()
                .Any(label => label.text == "REVIEW OFFER — " + partner.DisplayName), Is.True);
            TradeFlowTestDriver.Choose(TradeAction.Accept);
            TradeFlowTestDriver.Button(TradeAction.Accept).onClick.Invoke();
            Assert.That(player.Money, Is.EqualTo(1450));
            Assert.That(partner.Money, Is.EqualTo(1550));
            Assert.That(resolver.BoardState.GetOwner(street), Is.SameAs(partner));
            Assert.That(resolver.BoardState.GetOwner(rail), Is.SameAs(partner));
            Assert.That(resolver.BoardState.GetOwner(utility), Is.SameAs(player));
            Assert.That(resolver.BoardState.Mortgages.IsMortgaged(rail), Is.True);
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForRoll));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.Trading));
            TradeFlowTestDriver.Choose(TradeAction.Close);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(Object.FindAnyObjectByType<BoardSpaceInteractionRouter>().enabled, Is.True);
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeclineAndCancelLeaveAssetsUntouchedAndReopeningStartsFresh()
        {
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Property(street).isOn = true;
            TradeFlowTestDriver.Cash(false).text = "100";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            TradeFlowTestDriver.Choose(TradeAction.Edit);
            Assert.That(TradeFlowTestDriver.Property(street).isOn, Is.True);
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            TradeFlowTestDriver.Choose(TradeAction.Decline);
            TradeFlowTestDriver.Button(TradeAction.Accept).onClick.Invoke();
            Assert.That(resolver.BoardState.GetOwner(street), Is.SameAs(player));
            Assert.That(player.Money, Is.EqualTo(1500));
            Assert.That(partner.Money, Is.EqualTo(1500));
            TradeFlowTestDriver.Choose(TradeAction.Close);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            Assert.That(TradeFlowTestDriver.Cash(false).text, Is.EqualTo("0"));
            Assert.That(TradeFlowTestDriver.Property(street).isOn, Is.False);
            Assert.That(TradeFlowTestDriver.Button(TradeAction.Propose).interactable, Is.False);
            TradeFlowTestDriver.Choose(TradeAction.Close);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BuildingsAndUnaffordableCashDisableUnavailableChoices()
        {
            foreach (PropertyDefinitionSO property in new PropertyGroupCatalog(TradeTestServices.Board).GetProperties(street.Group))
            {
                if (property == street) continue;
                resolver.BoardState.TrySetOwner(property, player);
                resolver.BoardState.SetDevelopmentLevel(property, 1);
            }
            TradeFlowTestDriver.Choose(TradeAction.Open);
            Assert.That(TradeFlowTestDriver.Property(street).interactable, Is.False);
            Assert.That(TradeFlowTestDriver.Property(rail).interactable, Is.True);
            TradeFlowTestDriver.Property(rail).isOn = true;
            TradeFlowTestDriver.Cash(true).text = "1501";
            Assert.That(TradeFlowTestDriver.Button(TradeAction.Propose).interactable, Is.False);
            TradeFlowTestDriver.Cash(true).text = "100";
            Assert.That(TradeFlowTestDriver.Button(TradeAction.Propose).interactable, Is.True);
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            GameplayTestPlayers.SetCash(player, 0);
            Assert.That(TradeFlowTestDriver.Button(TradeAction.Accept).interactable, Is.False);
            TradeFlowTestDriver.Button(TradeAction.Accept).onClick.Invoke();
            Assert.That(resolver.BoardState.GetOwner(rail), Is.SameAs(player));
            Assert.That(partner.Money, Is.EqualTo(1500));
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ChangingPartnerClearsTheirSelectionsAndBankruptPlayersAreSkipped()
        {
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Property(street).isOn = true;
            TradeFlowTestDriver.Property(utility).isOn = true;
            TradeFlowTestDriver.Cash(false).text = "100";
            TradeFlowTestDriver.Choose(TradeAction.NextPartner);
            Assert.That(TradeFlowTestDriver.Cash(false).text, Is.EqualTo("0"));
            Assert.That(TradeFlowTestDriver.Property(street).isOn, Is.True);
            TradeFlowTestDriver.Choose(TradeAction.PreviousPartner);
            Assert.That(TradeFlowTestDriver.Property(utility).isOn, Is.False);
            TradeFlowTestDriver.Choose(TradeAction.Close);
            third.DeclareBankrupt();
            TradeFlowTestDriver.Choose(TradeAction.Open);
            Assert.That(TradeFlowTestDriver.Button(TradeAction.NextPartner).interactable, Is.False);
            Assert.That(TradeFlowTestDriver.View.GetComponentsInChildren<TMP_Text>()
                .Any(text => text.text == "Trade with " + partner.DisplayName), Is.True);
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TradingBlocksDiceEndTurnAndBoardCommands()
        {
            TradeFlowTestDriver.Choose(TradeAction.Open);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.Trading));
            Assert.That(Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>().IsInteractable(), Is.False);
            Assert.That(Object.FindAnyObjectByType<EndTurnButtonController>().GetComponent<Button>().IsInteractable(), Is.False);
            int clicks = 0;
            BoardSpaceInteractionRouter router = Object.FindAnyObjectByType<BoardSpaceInteractionRouter>(FindObjectsInactive.Include);
            router.PropertyClicked += _ => clicks++;
            router.Click(street);
            Assert.That(clicks, Is.Zero);
            LogAssert.Expect(LogType.Warning, "The dice cannot be rolled during this turn phase.");
            turns.RollDice(new DiceRoll(1, 3));
            LogAssert.Expect(LogType.Warning, "The turn cannot end before board-space resolution is complete.");
            turns.EndTurn();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.Trading));
            Assert.That(TradeFlowTestDriver.View.gameObject.activeSelf, Is.True);
            TradeFlowTestDriver.Choose(TradeAction.Close);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClosingATradeRestoresEndTurnInsteadOfAllowingAnExtraRoll()
        {
            player.MoveToSpace(17);
            LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => turns.Phase == TurnPhase.WaitingForEndTurn);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Choose(TradeAction.Close);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            Assert.That(Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>().IsInteractable(), Is.False);
            turns.EndTurn();
            Assert.That(game.CurrentPlayer, Is.Not.SameAs(player));
            Assert.That(TradeFlowTestDriver.Entry.IsInteractable(), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DebtCancelsTheOfferAndResumesTheOriginalTurnPhaseAfterPayment()
        {
            GameplayTestPlayers.SetCash(player, 100);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Property(street).isOn = true;
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            int completions = 0;
            resolver.Payments.Request(new PaymentRequest(player, null, 200, PaymentReason.Tax), _ => completions++);
            Assert.That(TradeFlowTestDriver.View.gameObject.activeSelf, Is.False);
            Assert.That(TradeFlowTestDriver.Entry.IsInteractable(), Is.False);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingDebt));
            Assert.That(resolver.BoardState.GetOwner(street), Is.SameAs(player));
            player.AddMoney(100);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            yield return null;
            Assert.That(TradeFlowTestDriver.Entry.IsInteractable(), Is.True);
            Assert.That(Object.FindAnyObjectByType<BoardSpaceInteractionRouter>().enabled, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator GameOverClosesAnUnacceptedTradeWithoutTransferringAnything()
        {
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Property(street).isOn = true;
            TradeFlowTestDriver.Cash(false).text = "100";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            partner.DeclareBankrupt();
            third.DeclareBankrupt();
            game.CheckForGameEnd();
            Assert.That(game.IsGameOver, Is.True);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.GameOver));
            Assert.That(TradeFlowTestDriver.View.gameObject.activeSelf, Is.False);
            Assert.That(TradeFlowTestDriver.Entry.IsInteractable(), Is.False);
            Assert.That(resolver.BoardState.GetOwner(street), Is.SameAs(player));
            Assert.That(player.Money, Is.EqualTo(1500));
            Assert.That(partner.Money, Is.EqualTo(1500));
            Assert.That(Object.FindAnyObjectByType<GameFinishedView>().gameObject.activeSelf, Is.True);
            LogAssert.NoUnexpectedReceived();
            yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True);
        }
    }
}
