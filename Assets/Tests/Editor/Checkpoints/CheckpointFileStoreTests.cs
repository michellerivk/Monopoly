using System;
using System.IO;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class CheckpointFileStoreTests
    {
        [Test]
        public void DamagedPrimaryRecoversThePreviousSaveAndKeepsItWhenRepaired()
        {
            using var files = new CheckpointTestFiles();
            ISaveSystem saves = Store(files);
            Guid match = Guid.NewGuid();
            Assert.That(Save(saves, match, 1), Is.EqualTo(CheckpointStatus.Saved));
            Assert.That(Save(saves, match, 2), Is.EqualTo(CheckpointStatus.Saved));
            File.WriteAllText(files.Primary, "{");
            File.WriteAllText(files.Primary + ".interrupted.tmp", "{}");

            CheckpointLoadResult recovered = saves.Load();
            Assert.That(recovered.Status, Is.EqualTo(CheckpointStatus.Recovered));
            Assert.That(recovered.Snapshot.Revision, Is.EqualTo(1));
            Assert.That(Save(saves, match, 3), Is.EqualTo(CheckpointStatus.Saved));

            File.WriteAllText(files.Primary, "{}");
            Assert.That(saves.Load().Snapshot.Revision, Is.EqualTo(1));
            File.WriteAllText(files.Backup, "{}");
            Assert.That(saves.Load().Status, Is.EqualTo(CheckpointStatus.Invalid));
        }

        [Test]
        public void OlderOrIncompatibleWritesPreserveTheCurrentRevision()
        {
            using var files = new CheckpointTestFiles();
            ISaveSystem saves = Store(files);
            Guid match = Guid.NewGuid();
            Assert.That(Save(saves, match, 3), Is.EqualTo(CheckpointStatus.Saved));
            Assert.That(Save(saves, match, 2), Is.EqualTo(CheckpointStatus.StaleRevision));
            MatchSnapshot differentContent = CheckpointTestSnapshots.Purchase(match, 4, "unknown-content");
            Assert.That(saves.Save(differentContent).Status, Is.EqualTo(CheckpointStatus.Incompatible));
            Assert.That(saves.Load().Snapshot.Revision, Is.EqualTo(3));
        }

        private static ISaveSystem Store(CheckpointTestFiles files) =>
            new JsonCheckpointStore(files.Primary, CheckpointTestSnapshots.ContentVersion, _ => null);

        private static CheckpointStatus Save(ISaveSystem saves, Guid match, int revision) =>
            saves.Save(CheckpointTestSnapshots.Purchase(match, revision)).Status;
    }
}
