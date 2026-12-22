using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class CheckpointJsonCodecTests
    {
        [Test]
        public void PendingPurchaseAndAcceptedReceiptKeepTheirIdentifiers()
        {
            MatchSnapshot saved = CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 1);
            using var stream = new MemoryStream();
            JsonCheckpointCodec.Write(stream, saved);
            stream.Position = 0;

            CheckpointLoadResult result = JsonCheckpointCodec.Read(stream);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Snapshot.MatchId, Is.EqualTo(saved.MatchId));
            Assert.That(result.Snapshot.Purchase.DecisionId, Is.EqualTo(saved.Purchase.DecisionId));
            Assert.That(result.Snapshot.Landing.Id, Is.EqualTo(saved.Landing.Id));
            Assert.That(result.Snapshot.Decks[0].Cards, Is.EqualTo(saved.Decks[0].Cards));
            Assert.That(result.Snapshot.Turn.Roll.Value.Total, Is.EqualTo(saved.Turn.Roll.Value.Total));
            Assert.That(result.Snapshot.Receipts[0].Command.CommandId, Is.EqualTo(saved.Receipts[0].Command.CommandId));
            Assert.That(result.Snapshot.Receipts[0].Result.Revision, Is.EqualTo(1));
        }

        [Test]
        public void ASaveInTheOldFormatLoadsWithTheLatestReceiptOfEachSeat()
        {
            // Written by the version of the game that kept every receipt.
            using FileStream stream = File.OpenRead("Assets/Tests/Editor/Checkpoints/SchemaOneMatch.json");

            CheckpointLoadResult result = JsonCheckpointCodec.Read(stream);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.Snapshot.SchemaVersion, Is.EqualTo(MatchSnapshot.CurrentSchema));
            Assert.That(result.Snapshot.Revision, Is.EqualTo(5));
            Assert.That(result.Snapshot.Players[0].Money, Is.EqualTo(1440));
            Assert.That(result.Snapshot.Purchase, Is.Not.Null);
            Assert.That(result.Snapshot.Receipts.Select(receipt => (receipt.ActorSeatId, receipt.Result.Revision)),
                Is.EqualTo(new[] { (0, 4L), (1, 5L) }));
        }

        [TestCase("{", CheckpointStatus.Invalid)]
        [TestCase("{\"formatVersion\":99}", CheckpointStatus.Incompatible)]
        [TestCase("{\"formatVersion\":1,\"snapshot\":{\"SchemaVersion\":99}}", CheckpointStatus.Incompatible)]
        public void InvalidOrUnsupportedDocumentsReturnStructuredResults(string json, CheckpointStatus expected)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            Assert.That(JsonCheckpointCodec.Read(stream).Status, Is.EqualTo(expected));
        }
    }
}
