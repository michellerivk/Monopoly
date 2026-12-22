using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class CheckpointAutosaveTests
    {
        [Test]
        public void StartingAMatchKeepsThePriorCheckpointUntilPlayAdvances()
        {
            using var files = new CheckpointTestFiles();
            var store = new JsonCheckpointStore(files.Primary, CheckpointTestSnapshots.ContentVersion, _ => null);
            MatchSnapshot previous = CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 3);
            MatchSnapshot next = CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 1);
            Assert.That(store.Save(previous).Succeeded, Is.True);

            CheckpointAutosave autosave = new(0, () => store.Save(next));
            Assert.That(autosave.SaveIfChanged(0), Is.Null);
            Assert.That(store.Load().Snapshot.MatchId, Is.EqualTo(previous.MatchId));

            Assert.That(autosave.SaveIfChanged(1).Succeeded, Is.True);
            Assert.That(store.Load().Snapshot.MatchId, Is.EqualTo(next.MatchId));
            Assert.That(autosave.SaveIfChanged(1), Is.Null);
        }

        [Test]
        public void ResumingWaitsForNewProgressAndReportsAFailedWriteOncePerRevision()
        {
            int attempts = 0;
            CheckpointAutosave autosave = new(5, () =>
            {
                attempts++;
                return attempts == 1
                    ? new CheckpointSaveResult(CheckpointStatus.StorageUnavailable, "Could not save.")
                    : new CheckpointSaveResult(CheckpointStatus.Saved, "Local game saved.");
            });

            Assert.That(autosave.SaveIfChanged(5), Is.Null);
            Assert.That(autosave.SaveIfChanged(6).Status, Is.EqualTo(CheckpointStatus.StorageUnavailable));
            Assert.That(autosave.SaveIfChanged(6), Is.Null);
            Assert.That(autosave.SaveIfChanged(7).Succeeded, Is.True);
            Assert.That(attempts, Is.EqualTo(2));
        }

        [Test]
        public void TellsWhetherPlayersCanComeBackToTheMatch()
        {
            CheckpointStatus next = CheckpointStatus.Saved;
            CheckpointAutosave fresh = new(0, () => new CheckpointSaveResult(next, string.Empty));
            Assert.That(fresh.State, Is.EqualTo(MatchSaveState.NotSaved));
            fresh.SaveIfChanged(1);
            Assert.That(fresh.State, Is.EqualTo(MatchSaveState.Saved));
            next = CheckpointStatus.StorageUnavailable;
            fresh.SaveIfChanged(2);
            Assert.That(fresh.State, Is.EqualTo(MatchSaveState.LastSaveFailed));
            next = CheckpointStatus.Saved;
            fresh.SaveIfChanged(3);
            Assert.That(fresh.State, Is.EqualTo(MatchSaveState.Saved));

            CheckpointAutosave continued = new(5, () => new CheckpointSaveResult(next, string.Empty));
            Assert.That(continued.State, Is.EqualTo(MatchSaveState.Saved));
        }
    }
}
