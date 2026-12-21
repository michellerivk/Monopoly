using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class RoomPlayerNamesTests
    {
        [Test]
        public void NamesAreTrimmedLimitedAndStrippedOfControlCharacters()
        {
            Assert.That(RoomPlayerNames.Normalize("  Da\nna\t ", "Player"), Is.EqualTo("Dana"));
            Assert.That(RoomPlayerNames.Normalize(new string('a', 60), "Player"),
                Is.EqualTo(new string('a', RoomPlayerNames.MaximumLength)));
        }

        [TestCase(null)]
        [TestCase("   ")]
        [TestCase("\n\t")]
        public void EmptyNamesUseTheFallback(string name) =>
            Assert.That(RoomPlayerNames.Normalize(name, "Player 2"), Is.EqualTo("Player 2"));

        [Test]
        public void ConnectionTokensRoundTripAndRejectOversizedData()
        {
            byte[] token = RoomPlayerNames.EncodeToken("דנה 🎲");
            Assert.That(RoomPlayerNames.DecodeToken(token, "Player 2"), Is.EqualTo("דנה 🎲"));
            Assert.That(RoomPlayerNames.DecodeToken(null, "Player 2"), Is.EqualTo("Player 2"));
            Assert.That(RoomPlayerNames.DecodeToken(new byte[500], "Player 2"), Is.EqualTo("Player 2"));
        }

        [Test]
        public void RostersKeepOrderAndDuplicateNames()
        {
            string[] names = { "Dana", "Alex", "Dana" };
            Assert.That(RoomPlayerNames.TryDecodeRoster(RoomPlayerNames.EncodeRoster(names), 9, out string[] decoded), Is.True);
            Assert.That(decoded, Is.EqualTo(names));
        }

        [Test]
        public void InvalidRostersAreRejected()
        {
            byte[] tooMany = RoomPlayerNames.EncodeRoster(Enumerable.Repeat("A", 10).ToArray());
            byte[] tooLong = Encoding.UTF8.GetBytes(new string('a', 2000));

            Assert.That(RoomPlayerNames.TryDecodeRoster(new byte[0], 9, out _), Is.False);
            Assert.That(RoomPlayerNames.TryDecodeRoster(tooMany, 9, out _), Is.False);
            Assert.That(RoomPlayerNames.TryDecodeRoster(tooLong, 9, out _), Is.False);
        }
    }
}
