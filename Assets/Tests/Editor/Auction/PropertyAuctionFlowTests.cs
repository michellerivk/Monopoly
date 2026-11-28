using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    public sealed class PropertyAuctionFlowTests : PlayModeFlowFixture
    {
        private TurnController turns;
        private LocalGameSession session;
        private BoardSpaceResolver resolver;
        private PropertyAuctionView view;
        private PlayerState landingPlayer;
        private PlayerState otherPlayer;

        [UnitySetUp]
        public IEnumerator StartLocalMatch()
        {
            PlayerSetupDataStore.Set(new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("Red bidder", "red"),
                new PlayerSetupEntry("Blue bidder", "blue")
            }));
            yield return GameplayFlowScene.Load(2);
            session = Object.FindAnyObjectByType<LocalGameSession>();
            turns = Object.FindAnyObjectByType<TurnController>();
            resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            view = Object.FindAnyObjectByType<PropertyAuctionView>(FindObjectsInactive.Include);
            GameplayTestPlayers.Arrange(session);
            landingPlayer = turns.ActivePlayer;
            otherPlayer = session.PawnControllers.Select(pawn => pawn.PlayerState).Single(player => player != landingPlayer);
            Assert.That(view.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator DecliningPlayerCanWinAndOnlyPaysTheWinningBid()
        {
            SetMoney(landingPlayer, 100);
            SetMoney(otherPlayer, 100);
            yield return LandOnStreet(true);
            Assert.That(FindButton("Auction Continue Button").gameObject.activeSelf, Is.False);
            SetBid("0");
            Assert.That(FindButton("Auction Bid Button").interactable, Is.False);
            SetBid("101");
            Assert.That(FindButton("Auction Bid Button").interactable, Is.False);
            Bid(10);
            Assert.That(landingPlayer.Money, Is.EqualTo(100));
            Bid(20);
            Bid(30);
            int resolutions = 0;
            resolver.HandleBoardSpaceResolved += space => resolutions++;
            FindButton("Auction Withdraw Button").onClick.Invoke();
            PropertyDefinitionSO property = (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(3);
            Assert.That(resolver.BoardState.GetOwner(property), Is.SameAs(landingPlayer));
            Assert.That(landingPlayer.Money, Is.EqualTo(70));
            Assert.That(otherPlayer.Money, Is.EqualTo(100));
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            Assert.That(resolutions, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<EndTurnButtonController>().GetComponent<Button>().interactable, Is.False);
            Assert.That(view.GetComponentsInChildren<TMP_Text>().Any(label => label.text.Contains("won for $30")), Is.True);
            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(session);
            long settlementRevision = dispatcher.Revision;
            Finish();
            Finish();
            Assert.That(resolutions, Is.EqualTo(1));
            Assert.That(dispatcher.Revision, Is.EqualTo(settlementRevision));
            Assert.That(resolver.BoardState.GetOwner(property), Is.SameAs(landingPlayer));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            turns.EndTurn();
            Assert.That(session.CurrentPlayer, Is.SameAs(otherPlayer));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AnUnaffordablePropertyAuctionsImmediatelyAndCanSellForLess()
        {
            SetMoney(landingPlayer, 10);
            SetMoney(otherPlayer, 9);
            int purchaseOffers = 0;
            resolver.PurchaseOffered += (buyer, property, decide) => purchaseOffers++;
            yield return LandOnStreet(false);
            Assert.That(purchaseOffers, Is.Zero);
            Bid(10);
            Assert.That(landingPlayer.Money, Is.Zero);
            Assert.That(otherPlayer.Money, Is.EqualTo(9));
            Assert.That(landingPlayer.OwnedProperties.Count, Is.EqualTo(1));
            Assert.That(FindButton("Auction Continue Button").gameObject.activeSelf, Is.True);
            Finish();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            Assert.That(session.IsGameOver, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AllWithdrawalsLeaveThePropertyWithTheBank()
        {
            SetMoney(landingPlayer, 100);
            SetMoney(otherPlayer, 100);
            yield return LandOnStreet(true);
            yield return PropertyAuctionTestDriver.WithdrawEveryoneAndContinue();
            Assert.That(landingPlayer.OwnedProperties, Is.Empty);
            Assert.That(otherPlayer.OwnedProperties, Is.Empty);
            Assert.That(landingPlayer.Money, Is.EqualTo(100));
            Assert.That(otherPlayer.Money, Is.EqualTo(100));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NoEligibleBiddersShowsAnUnsoldResultWithoutGettingStuck()
        {
            SetMoney(landingPlayer, 0);
            SetMoney(otherPlayer, 0);
            yield return LandOnStreet(false);
            Assert.That(FindButton("Auction Continue Button").gameObject.activeSelf, Is.True);
            Assert.That(FindButton("Auction Withdraw Button").gameObject.activeSelf, Is.False);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            Finish();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            Assert.That(landingPlayer.OwnedProperties, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DisablingAndReenablingTheControllerPreservesTheAuction()
        {
            SetMoney(landingPlayer, 100);
            SetMoney(otherPlayer, 100);
            yield return LandOnStreet(true);
            Bid(10);
            PropertyAuctionController controller = Object.FindAnyObjectByType<PropertyAuctionController>();
            controller.enabled = false;
            Assert.That(view.gameObject.activeSelf, Is.False);
            controller.enabled = true;
            Assert.That(view.gameObject.activeSelf, Is.True);
            FindButton("Auction Withdraw Button").onClick.Invoke();
            Assert.That(landingPlayer.Money, Is.EqualTo(90));
            controller.enabled = false;
            Assert.That(view.gameObject.activeSelf, Is.False);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            controller.enabled = true;
            Assert.That(FindButton("Auction Continue Button").gameObject.activeInHierarchy, Is.True);
            Finish();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator GameOverClosesAnUnfinishedAuctionWithoutChargingABid()
        {
            SetMoney(landingPlayer, 100);
            SetMoney(otherPlayer, 100);
            yield return LandOnStreet(true);
            Bid(10);
            otherPlayer.DeclareBankrupt();
            session.BeginNextTurn();
            Assert.That(session.IsGameOver, Is.True);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.GameOver));
            Assert.That(view.gameObject.activeSelf, Is.False);
            Assert.That(landingPlayer.Money, Is.EqualTo(100));
            Assert.That(landingPlayer.OwnedProperties, Is.Empty);
            Assert.That(Object.FindAnyObjectByType<GameFinishedView>().gameObject.activeSelf, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CardDestinationAlsoWaitsForItsAuction()
        {
            SetMoney(landingPlayer, 0);
            SetMoney(otherPlayer, 100);
            CardResolutionController cards = Object.FindAnyObjectByType<CardResolutionController>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            CyclingCardDeck deck = (CyclingCardDeck)typeof(CardResolutionController).GetField("chanceCards", flags).GetValue(cards);
            Queue<CardDefinitionSO> queue = (Queue<CardDefinitionSO>)typeof(CyclingCardDeck).GetField("cards", flags).GetValue(deck);
            queue.Clear();
            queue.Enqueue(AssetDatabase.LoadAssetAtPath<CardDefinitionSO>("Assets/Data/Cards/Chance/03 Advance To Bialik Street.asset"));
            PropertyDefinitionSO property = (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(24);
            LogAssert.Expect(LogType.Log, "Landed on: Chance");
            LogAssert.Expect(LogType.Log,
                $"[Property] {landingPlayer.DisplayName} landed on unowned {property.DisplayName} (${property.PurchasePrice}).");
            turns.RollDice(new DiceRoll(1, 6));
            yield return WaitUntil(() => Object.FindAnyObjectByType<CardPopupView>() != null);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            Object.FindAnyObjectByType<CardPopupView>().GetComponentsInChildren<Button>().Single().onClick.Invoke();
            yield return WaitUntil(() => view.gameObject.activeInHierarchy);
            Assert.That(landingPlayer.CurrentSpaceIndex, Is.EqualTo(24));
            Bid(20);
            Assert.That(resolver.BoardState.GetOwner(property), Is.SameAs(otherPlayer));
            Assert.That(otherPlayer.Money, Is.EqualTo(80));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            Finish();
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForEndTurn));
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator LandOnStreet(bool decline)
        {
            PropertyDefinitionSO property = (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(3);
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            LogAssert.Expect(LogType.Log,
                $"[Property] {landingPlayer.DisplayName} landed on unowned {property.DisplayName} (${property.PurchasePrice}).");
            if (decline)
            {
                LogAssert.Expect(LogType.Log,
                    $"[Property] {landingPlayer.DisplayName} declined {property.DisplayName} and still has {landingPlayer.Money}.");
            }

            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitUntil(() => turns.Phase == TurnPhase.ResolvingSpace);
            if (decline) Object.FindAnyObjectByType<PropertyUIController>().Decline();
            yield return WaitUntil(() => view.gameObject.activeInHierarchy);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingSpace));
            Assert.That(Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>().interactable, Is.False);
            Assert.That(Object.FindAnyObjectByType<EndTurnButtonController>().GetComponent<Button>().interactable, Is.False);
        }

        private IEnumerator WaitUntil(Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "The expected auction/board state was not reached.");
        }

        private Button FindButton(string name) => view.GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private void SetBid(string text) => view.GetComponentInChildren<TMP_InputField>(true).text = text;

        private void Bid(int amount)
        {
            SetBid(amount.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.That(FindButton("Auction Bid Button").interactable, Is.True);
            FindButton("Auction Bid Button").onClick.Invoke();
        }

        private void Finish() => FindButton("Auction Continue Button").onClick.Invoke();

        private static void SetMoney(PlayerState player, int amount)
        {
            GameplayTestPlayers.SetCash(player, amount);
        }
    }
}
