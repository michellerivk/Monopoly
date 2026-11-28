using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    public sealed class LocalCheckpointFlowTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator FileCheckpointResumesThePurchaseAndReplaysTheAcceptedRoll()
        {
            yield return Load(2);
            yield return OpenPurchase();
            MatchSnapshot snapshot = Game.CaptureSnapshot();

            using var files = new CheckpointTestFiles();
            var saves = new JsonCheckpointStore(files.Primary, snapshot.ContentVersion, _ => null);
            Assert.That(saves.Save(snapshot).Succeeded, Is.True);

            CheckpointLoadResult restored = saves.Load();
            Assert.That(restored.Succeeded, Is.True);
            yield return Restore(restored.Snapshot, TurnPhase.ResolvingSpace);

            CommandReceiptSnapshot roll = snapshot.Receipts[0];
            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(Game);
            Assert.That(dispatcher.Dispatch(new GameCommandActor(roll.ActorSeatId), roll.Command).Revision,
                Is.EqualTo(roll.Result.Revision));
            Assert.That(Game.CaptureSnapshot().Purchase.DecisionId, Is.EqualTo(snapshot.Purchase.DecisionId));
            Buy(Game.CurrentPlayer, 3);
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(Game.CurrentPlayer));
        }

        [UnityTest]
        public IEnumerator BankruptcyOverflowRevertsTheDebtorDebitAndKeepsThePriorDebt()
        {
            yield return Load(2);
            int debtorSeat = Game.ActivePlayerIndex;
            PlayerState debtor = Player(debtorSeat);
            PlayerState creditor = Player(1 - debtorSeat);
            Board.BoardState.TrySetOwner(PropertyAt(3), creditor);
            GameplayTestPlayers.SetCash(debtor, 1);
            GameplayTestPlayers.SetCash(creditor, int.MaxValue);
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingDebt);
            MatchSnapshot snapshot = Game.CaptureSnapshot();
            int notifications = 0;
            debtor.OnMoneyChanged += () => notifications++;

            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(Game);
            var command = new GameCommand(GameCommandKind.DeclareBankruptcy, Guid.NewGuid(), snapshot.Revision,
                snapshot.Debt.DecisionId);
            GameCommandResult result = dispatcher.Dispatch(new GameCommandActor(debtorSeat), command);

            Assert.That(result.Status, Is.EqualTo(GameCommandStatus.MatchFaulted));
            Assert.That(result.Revision, Is.EqualTo(snapshot.Revision));
            Assert.That(debtor.Money, Is.EqualTo(1));
            Assert.That(creditor.Money, Is.EqualTo(int.MaxValue));
            Assert.That(debtor.IsBankrupt, Is.False);
            Assert.That(Board.Payments.CurrentDebt.DecisionId, Is.EqualTo(snapshot.Debt.DecisionId));
            Assert.That(notifications, Is.Zero);
        }

        private static IEnumerator OpenPurchase()
        {
            LogAssert.Expect(LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(Game.CurrentPlayer, 3);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
        }
    }
}
