using System;
using System.IO;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class SavedSeatStoreTests
    {
        private static readonly DateTime Now = new(2026, 12, 21, 20, 0, 0, DateTimeKind.Utc);

        private string path;
        private JsonSavedSeatStore store;

        [SetUp]
        public void UseATemporaryFile()
        {
            path = Path.Combine(Path.GetTempPath(), $"monopoly-seat-{Guid.NewGuid():N}.json");
            store = new JsonSavedSeatStore(path);
        }

        [Test]
        public void ASeatSurvivesClosingTheGameUntilItIsCleared()
        {
            var seat = new SavedSeat("K7QX2M", "eu", new byte[] { 1, 2, 250 }, Now);
            Assert.That(store.TrySave(seat), Is.True);
            SavedSeat read = new JsonSavedSeatStore(path).Load(Now.AddHours(1));
            Assert.That((read.RoomCode, read.Region, read.SavedAt), Is.EqualTo((seat.RoomCode, seat.Region, seat.SavedAt)));
            Assert.That(read.Secret, Is.EqualTo(seat.Secret));

            store.Clear();
            Assert.That(File.Exists(path), Is.False);
            Assert.That(store.Load(Now), Is.Null);
        }

        [Test]
        public void OldMissingAndDamagedSeatsAreIgnored()
        {
            Assert.That(store.Load(Now), Is.Null);
            store.TrySave(new SavedSeat("K7QX2M", "eu", new byte[] { 1 }, Now));
            Assert.That(store.Load(Now.AddHours(7)), Is.Null, "An old room is gone.");
            foreach (string damaged in new[] { "", "{}", "[1]", "{\"RoomCode\":\"K7QX2M\",\"Region\":\"eu\",\"Secret\":\"%\",\"SavedAt\":\"x\"}" })
            {
                File.WriteAllText(path, damaged);
                Assert.That(store.Load(Now), Is.Null, damaged);
            }
            store.Clear();
        }
    }
}
