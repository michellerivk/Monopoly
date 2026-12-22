using System;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class GameCommandDispatcherTests
    {
        private readonly GameCommandActor seat = new(1);
        private readonly Guid decision = Guid.NewGuid();

        [Test]
        public void OnlyTheLatestCommandOfASeatCanBeRepeated()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);
            GameCommand first = Roll(0);
            GameCommand second = Roll(1);
            Assert.That(dispatcher.Dispatch(seat, first).Revision, Is.EqualTo(1));
            Assert.That(dispatcher.Dispatch(seat, second).Revision, Is.EqualTo(2));

            GameCommandResult replay = dispatcher.Dispatch(seat, second);

            Assert.That(replay.IsAccepted, Is.True);
            Assert.That(replay.Revision, Is.EqualTo(2));
            Assert.That(dispatcher.Dispatch(seat, first).Status, Is.EqualTo(GameCommandStatus.StaleRevision));
            Assert.That(dispatcher.Revision, Is.EqualTo(2));
            Assert.That(handler.Executions, Is.EqualTo(2));
        }

        [Test]
        public void ConflictingBodyIsRejectedAndReceiptIsScopedToActor()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);
            GameCommand command = Roll(0);
            Assert.That(dispatcher.Dispatch(seat, command).IsAccepted, Is.True);
            GameCommand conflict = new(GameCommandKind.RollDice, command.CommandId, 1, Guid.NewGuid());

            Assert.That(dispatcher.Dispatch(seat, conflict).Status, Is.EqualTo(GameCommandStatus.CommandIdConflict));
            Assert.That(dispatcher.Dispatch(new GameCommandActor(2), command).Status, Is.EqualTo(GameCommandStatus.StaleRevision));
            Assert.That(handler.Executions, Is.EqualTo(1));
        }

        [Test]
        public void RejectsInvalidActorShapeAndUnknownCommandBeforeExecuting()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);
            var malformed = new GameCommand(GameCommandKind.RollDice, Guid.NewGuid(), 0, decision, bid: 1);
            var unknown = new GameCommand(GameCommandKind.EndTurn, Guid.NewGuid(), 0, decision);

            Assert.That(dispatcher.Dispatch(new GameCommandActor(3), Roll(0)).Status, Is.EqualTo(GameCommandStatus.UnknownActor));
            Assert.That(dispatcher.Dispatch(seat, malformed).Status, Is.EqualTo(GameCommandStatus.InvalidCommand));
            Assert.That(dispatcher.Dispatch(seat, unknown).Status, Is.EqualTo(GameCommandStatus.UnknownCommand));
            Assert.That(dispatcher.Revision, Is.Zero);
            Assert.That(handler.Executions, Is.Zero);
        }

        [Test]
        public void ARejectedCommandLeavesRevisionAvailableForLaterActions()
        {
            RecordingGameCommandHandler handler = new() { Apply = (_, _) => GameCommandStatus.WrongActor };
            GameCommandDispatcher dispatcher = Create(handler);
            Assert.That(dispatcher.Dispatch(seat, Roll(0)).Status, Is.EqualTo(GameCommandStatus.WrongActor));
            Assert.That(dispatcher.Revision, Is.Zero);

            handler.Apply = null;
            Assert.That(dispatcher.Dispatch(seat, Roll(0)).Revision, Is.EqualTo(1));
        }

        [Test]
        public void ReentrantFreshDispatchIsRejected()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);
            GameCommandResult reentrant = default;
            handler.Apply = (_, _) =>
            {
                reentrant = dispatcher.Dispatch(seat, Roll(0));
                return GameCommandStatus.Accepted;
            };

            Assert.That(dispatcher.Dispatch(seat, Roll(0)).IsAccepted, Is.True);
            Assert.That(reentrant.Status, Is.EqualTo(GameCommandStatus.Busy));
            Assert.That(handler.Executions, Is.EqualTo(1));
        }

        [Test]
        public void ConcurrentCommandsAtTheSameRevisionApplyOnlyOnce()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);
            GameCommandResult first = default;
            GameCommandResult second = default;

            Parallel.Invoke(
                () => first = dispatcher.Dispatch(seat, Roll(0)),
                () => second = dispatcher.Dispatch(seat, Roll(0)));

            Assert.That(new[] { first.Status, second.Status },
                Is.EquivalentTo(new[] { GameCommandStatus.Accepted, GameCommandStatus.StaleRevision }));
            Assert.That(handler.Executions, Is.EqualTo(1));
            Assert.That(dispatcher.Revision, Is.EqualTo(1));
        }

        [Test]
        public void HandlerFaultStopsFreshCommandsAndPreservesAcceptedReceipts()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);
            GameCommand accepted = Roll(0);
            dispatcher.Dispatch(seat, accepted);
            handler.Apply = (_, _) => throw new InvalidOperationException("Injected failure");

            Assert.That(dispatcher.Dispatch(seat, Roll(1)).Status, Is.EqualTo(GameCommandStatus.MatchFaulted));
            Assert.That(dispatcher.Dispatch(seat, Roll(1)).Status, Is.EqualTo(GameCommandStatus.MatchFaulted));
            Assert.That(dispatcher.Dispatch(seat, accepted).IsAccepted, Is.True);
            Assert.That(dispatcher.Fault, Is.TypeOf<InvalidOperationException>());
            Assert.That(dispatcher.Revision, Is.EqualTo(1));
            Assert.That(handler.Executions, Is.EqualTo(2));
        }

        [Test]
        public void ReceiptsOfANewerStateReplaceTheOwnOnes()
        {
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = new(_ => true, handler);
            GameCommand own = Roll(0);
            dispatcher.Dispatch(new GameCommandActor(0), own);
            MatchSnapshot newer = CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 1);
            CommandReceiptSnapshot received = newer.Receipts[0];

            dispatcher.RestoreReceipts(newer);

            Assert.That(dispatcher.Revision, Is.EqualTo(newer.Revision));
            Assert.That(dispatcher.Dispatch(new GameCommandActor(0), received.Command).IsAccepted, Is.True);
            Assert.That(dispatcher.Dispatch(new GameCommandActor(0), own).Status, Is.EqualTo(GameCommandStatus.StaleRevision));
            Assert.That(handler.Executions, Is.EqualTo(1));
        }

        [Test]
        public void TradePayloadCopiesTermsAndReplaysByValue()
        {
            int[] selected = { 1, 3 };
            TradeCommandTerms terms = new(2, 10, 5, selected, Array.Empty<int>());
            GameCommand first = new(GameCommandKind.ProposeTrade, Guid.NewGuid(), 0, decision, trade: terms);
            selected[0] = 5;
            TradeCommandTerms equalTerms = new(2, 10, 5, new[] { 1, 3 }, Array.Empty<int>());
            GameCommand replay = new(GameCommandKind.ProposeTrade, first.CommandId, 0, decision, trade: equalTerms);
            RecordingGameCommandHandler handler = new();
            GameCommandDispatcher dispatcher = Create(handler);

            Assert.That(dispatcher.Dispatch(seat, first).IsAccepted, Is.True);
            Assert.That(dispatcher.Dispatch(seat, replay).IsAccepted, Is.True);
            Assert.That(handler.Executions, Is.EqualTo(1));
        }

        private GameCommand Roll(long revision) => new(GameCommandKind.RollDice, Guid.NewGuid(), revision, decision);

        private static GameCommandDispatcher Create(RecordingGameCommandHandler handler) =>
            new(seatId => seatId is 1 or 2, handler);
    }
}
