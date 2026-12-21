using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class RoomCodeTests
    {
        [Test]
        public void GeneratedCodesAreAlreadyValid()
        {
            for (int sample = 0; sample < 200; sample++)
            {
                string code = RoomCode.Generate();
                Assert.That(code, Does.Match("^[A-Z0-9]{6}$"));
                Assert.That(RoomCode.TryNormalize(code, out string normalized), Is.True);
                Assert.That(normalized, Is.EqualTo(code));
            }
        }

        [TestCase("abc123")]
        [TestCase("  ABC123 ")]
        [TestCase("abc 123")]
        public void CodesIgnoreCaseAndSpaces(string input)
        {
            Assert.That(RoomCode.TryNormalize(input, out string code), Is.True);
            Assert.That(code, Is.EqualTo("ABC123"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("ABC12")]
        [TestCase("ABC1234")]
        [TestCase("ABC-12")]
        [TestCase("ABCÉ12")]
        public void OtherInputIsRejected(string input)
        {
            Assert.That(RoomCode.TryNormalize(input, out string code), Is.False);
            Assert.That(code, Is.Null);
        }
    }
}
