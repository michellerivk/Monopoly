using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class CommandTransactionTests
    {
        [Test]
        public void RejectionAndFaultRollBackPartialWritesWithoutPublishing()
        {
            var transaction = new RecordingCommandTransaction { Value = 10 };
            var handler = new RecordingGameCommandHandler
            {
                Apply = (_, _) =>
                {
                    transaction.Value = 20;
                    return GameCommandStatus.RuleRejected;
                }
            };
            var dispatcher = new GameCommandDispatcher(_ => true, transaction, handler);
            var actor = new GameCommandActor(0);

            Assert.That(dispatcher.Dispatch(actor, Roll()).Status, Is.EqualTo(GameCommandStatus.RuleRejected));
            Assert.That(transaction.Value, Is.EqualTo(10));
            Assert.That(dispatcher.Revision, Is.Zero);

            handler.Apply = (_, _) =>
            {
                transaction.Value = 30;
                throw new InvalidOperationException("An authority write failed.");
            };
            Assert.That(dispatcher.Dispatch(actor, Roll()).Status, Is.EqualTo(GameCommandStatus.MatchFaulted));
            Assert.That(transaction.Value, Is.EqualTo(10));
            Assert.That(transaction.Publications, Is.Zero);
            Assert.That(dispatcher.Revision, Is.Zero);
        }

        [Test]
        public void PublicationSeesTheCommittedReceiptAndCannotUndoAnAcceptance()
        {
            var transaction = new RecordingCommandTransaction();
            var handler = new RecordingGameCommandHandler();
            var dispatcher = new GameCommandDispatcher(_ => true, transaction, handler);
            var actor = new GameCommandActor(0);
            GameCommand command = Roll();
            long observedRevision = -1;
            GameCommandStatus nested = default;
            GameCommandStatus replay = default;

            transaction.Observe = () =>
            {
                observedRevision = dispatcher.ReadAtBoundary(revision => revision);
                replay = dispatcher.Dispatch(actor, command).Status;
                nested = dispatcher.Dispatch(actor, Roll()).Status;
                throw new InvalidOperationException("The observer failed.");
            };

            Assert.That(dispatcher.Dispatch(actor, command).IsAccepted, Is.True);
            Assert.That(observedRevision, Is.EqualTo(1));
            Assert.That(replay, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(nested, Is.EqualTo(GameCommandStatus.Busy));
            Assert.That(dispatcher.PublicationFault, Is.TypeOf<InvalidOperationException>());
            Assert.That(dispatcher.Fault, Is.Null);
            Assert.That(handler.Executions, Is.EqualTo(1));
            Assert.That(transaction.Publications, Is.EqualTo(1));
        }

        private static GameCommand Roll() => new(GameCommandKind.RollDice, Guid.NewGuid(), 0, Guid.NewGuid());
    }
}
