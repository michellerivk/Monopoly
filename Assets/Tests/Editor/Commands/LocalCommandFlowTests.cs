using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    public sealed class LocalCommandFlowTests : PlayModeFlowFixture
    {
        private LocalGameSession game;
        private TurnController turns;
        private BoardSpaceResolver resolver;
        private IGameCommandDispatcher dispatcher;
        private PlayerState owner;
        private PlayerState other;

        [UnitySetUp]
        public IEnumerator LoadMatch()
        {
            PlayerSetupDataStore.Set(new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("First", "red"), new PlayerSetupEntry("Second", "blue")
            }));
            yield return GameplayFlowScene.Load(2);
            game = Object.FindAnyObjectByType<LocalGameSession>();
            turns = Object.FindAnyObjectByType<TurnController>();
            resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            GameplayTestPlayers.Arrange(game);
            dispatcher = DispatcherFor(game);
            owner = game.CurrentPlayer;
            other = game.PawnControllers.Select(pawn => pawn.PlayerState).Single(player => player != owner);
            Assert.That(dispatcher.Revision, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TurnRejectsAWrongActorAndAnEarlierDecisionWindow()
        {
            Guid firstWindow = Read<Guid>(turns, "CommandWindow");
            Assert.That(Send(other, GameCommandKind.RollDice, firstWindow), Is.EqualTo(GameCommandStatus.WrongActor));
            Assert.That(dispatcher.Revision, Is.Zero);

            owner.MoveToSpace(17);
            LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
            turns.RollDice(new DiceRoll(1, 2));
            Assert.That(dispatcher.Revision, Is.EqualTo(1));
            yield return WaitUntil(() => turns.Phase == TurnPhase.WaitingForEndTurn);
            turns.EndTurn();

            Assert.That(game.CurrentPlayer, Is.SameAs(other));
            Assert.That(Send(other, GameCommandKind.RollDice, firstWindow),
                Is.EqualTo(GameCommandStatus.InvalidDecision));
            Assert.That(dispatcher.Revision, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator PurchaseRequiresTheOfferedPropertyAndBuyerAndChargesOnce()
        {
            PropertyDefinitionSO property = (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(3);
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            LogAssert.Expect(LogType.Log, $"[Property] {owner.DisplayName} landed on unowned {property.DisplayName} (${property.PurchasePrice}).");
            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitUntil(() => turns.Phase == TurnPhase.ResolvingSpace);

            PropertyUIController purchase = Object.FindAnyObjectByType<PropertyUIController>();
            Guid decision = Read<Guid>(ReadField<object>(purchase, "pendingDecision"), "DecisionId");
            Assert.That(Send(other, GameCommandKind.BuyProperty, decision, propertyIndex: 3),
                Is.EqualTo(GameCommandStatus.WrongActor));
            Assert.That(Send(owner, GameCommandKind.BuyProperty, decision, propertyIndex: 1),
                Is.EqualTo(GameCommandStatus.InvalidTarget));
            Assert.That(dispatcher.Revision, Is.EqualTo(1));
            Assert.That(owner.Money, Is.EqualTo(1500));

            int remaining = owner.Money - property.PurchasePrice;
            LogAssert.Expect(LogType.Log, $"[Property] {owner.DisplayName} purchased {property.DisplayName} for ${property.PurchasePrice} and now has {remaining}.");
            purchase.Buy();
            purchase.Buy();

            Assert.That(resolver.BoardState.GetOwner(property), Is.SameAs(owner));
            Assert.That(owner.Money, Is.EqualTo(remaining));
            Assert.That(dispatcher.Revision, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator BidderHandoffRejectsOldOpportunityWhenBidderReturns()
        {
            GameplayTestPlayers.SetCash(owner, 100);
            GameplayTestPlayers.SetCash(other, 100);
            PropertyDefinitionSO property = (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(3);
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            LogAssert.Expect(LogType.Log, $"[Property] {owner.DisplayName} landed on unowned {property.DisplayName} (${property.PurchasePrice}).");
            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitUntil(() => turns.Phase == TurnPhase.ResolvingSpace);
            LogAssert.Expect(LogType.Log, $"[Property] {owner.DisplayName} declined {property.DisplayName} and still has 100.");
            Object.FindAnyObjectByType<PropertyUIController>().Decline();

            PropertyAuctionView view = Object.FindAnyObjectByType<PropertyAuctionView>();
            Assert.That(view, Is.Not.Null);
            object auction = Read<object>(resolver, "AuctionCommands");
            Guid firstOpportunity = Read<Guid>(auction, "DecisionId");
            Assert.That(Send(other, GameCommandKind.PlaceAuctionBid, firstOpportunity, bid: 10),
                Is.EqualTo(GameCommandStatus.WrongActor));

            Bid(view, 10);
            Guid secondOpportunity = Read<Guid>(auction, "DecisionId");
            Assert.That(Send(owner, GameCommandKind.PlaceAuctionBid, secondOpportunity, bid: 20),
                Is.EqualTo(GameCommandStatus.WrongActor));
            Bid(view, 20);

            Assert.That(Send(owner, GameCommandKind.PlaceAuctionBid, firstOpportunity, bid: 30),
                Is.EqualTo(GameCommandStatus.InvalidDecision));
            Assert.That(dispatcher.Revision, Is.EqualTo(4));
            Assert.That(owner.Money, Is.EqualTo(100));
            Assert.That(other.Money, Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator TradeReviewRequiresTheRecipientAndCurrentOffer()
        {
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "100";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            object trade = Read<object>(game, "TradeCommands");
            Guid firstOffer = Read<Guid>(trade, "DecisionId");
            TradeFlowTestDriver.Choose(TradeAction.Edit);
            TradeFlowTestDriver.Cash(true).text = "50";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            Guid currentOffer = Read<Guid>(trade, "DecisionId");

            Assert.That(Send(owner, GameCommandKind.AcceptTrade, currentOffer), Is.EqualTo(GameCommandStatus.WrongActor));
            Assert.That(Send(other, GameCommandKind.AcceptTrade, firstOffer), Is.EqualTo(GameCommandStatus.InvalidDecision));
            Assert.That(owner.Money, Is.EqualTo(1500));
            Assert.That(dispatcher.Revision, Is.EqualTo(4));

            TradeFlowTestDriver.Choose(TradeAction.Accept);
            Assert.That(owner.Money, Is.EqualTo(1450));
            Assert.That(other.Money, Is.EqualTo(1550));
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForRoll));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.Trading));
            Assert.That(dispatcher.Revision, Is.EqualTo(5));
            TradeFlowTestDriver.Choose(TradeAction.Close);
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(dispatcher.Revision, Is.EqualTo(5));
            yield return null;
        }

        [UnityTest]
        public IEnumerator OffTurnDebtorPaysAndAnEarlierBillCannotAuthorizeTheNextPayment()
        {
            GameplayTestPlayers.SetCash(other, 0);
            int completions = 0;
            resolver.Payments.Request(new PaymentRequest(other, null, 25, PaymentReason.Card), _ =>
            {
                completions++;
                resolver.Payments.Request(new PaymentRequest(other, null, 50, PaymentReason.Card), _ => completions++);
            });
            Guid firstBill = resolver.Payments.CurrentDebt.DecisionId;
            Assert.That(Send(owner, GameCommandKind.PayDebt, firstBill), Is.EqualTo(GameCommandStatus.WrongActor));

            other.AddMoney(25);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(game.CurrentPlayer, Is.SameAs(owner));
            Assert.That(resolver.Payments.CurrentDebt.DecisionId, Is.Not.EqualTo(firstBill));
            Assert.That(Send(other, GameCommandKind.PayDebt, firstBill), Is.EqualTo(GameCommandStatus.InvalidDecision));

            other.AddMoney(50);
            DebtFlowTestDriver.Choose(FinanceAction.PayDebt);
            Assert.That(completions, Is.EqualTo(2));
            Assert.That(dispatcher.Revision, Is.EqualTo(2));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReloadingGameplayCreatesAFreshCommandScope()
        {
            Guid oldWindow = Read<Guid>(turns, "CommandWindow");
            TradeFlowTestDriver.Choose(TradeAction.Open);
            Assert.That(dispatcher.Revision, Is.EqualTo(1));

            yield return GameplayFlowScene.Load(2);

            LocalGameSession fresh = Object.FindAnyObjectByType<LocalGameSession>();
            IGameCommandDispatcher newDispatcher = DispatcherFor(fresh);
            var oldTurn = new GameCommand(GameCommandKind.RollDice, Guid.NewGuid(), 0, oldWindow);
            Assert.That(newDispatcher, Is.Not.SameAs(dispatcher));
            Assert.That(newDispatcher.Dispatch(new GameCommandActor(fresh.CurrentPlayer.PlayerId), oldTurn).Status,
                Is.EqualTo(GameCommandStatus.InvalidDecision));
            Assert.That(newDispatcher.Revision, Is.Zero);
        }

        internal static IGameCommandDispatcher DispatcherFor(LocalGameSession session) =>
            Read<IGameCommandDispatcher>(Read<object>(session, "CommandInput"), "Dispatcher");

        private GameCommandStatus Send(PlayerState player, GameCommandKind kind, Guid decision,
            int? bid = null, int? propertyIndex = null) =>
            dispatcher.Dispatch(new GameCommandActor(player.PlayerId),
                new GameCommand(kind, Guid.NewGuid(), dispatcher.Revision, decision, propertyIndex, bid)).Status;

        private static void Bid(PropertyAuctionView view, int amount)
        {
            view.GetComponentInChildren<TMP_InputField>().text = amount.ToString();
            Button button = view.GetComponentsInChildren<Button>().Single(item => item.name == "Auction Bid Button");
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
        }

        private static T Read<T>(object target, string property) => (T)target.GetType()
            .GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .GetValue(target);

        private static T ReadField<T>(object target, string field) => (T)target.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(target);

        private static IEnumerator WaitUntil(Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True);
        }
    }
}
