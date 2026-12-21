using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class PlayerNameTests
    {
        [Test]
        public void NamesAreTrimmedLimitedAndStrippedOfControlCharacters()
        {
            Assert.That(PlayerName.Normalize("  Da\nna\t ", "Player"), Is.EqualTo("Dana"));
            Assert.That(PlayerName.Normalize("דנה 🎲", "Player"), Is.EqualTo("דנה 🎲"));
            Assert.That(PlayerName.Normalize("<size=300>Dana</size>", "Player"), Is.EqualTo("size=300Dana/size"));
            Assert.That(PlayerName.Normalize(new string('a', 60), "Player"),
                Is.EqualTo(new string('a', PlayerName.MaximumLength)));
        }

        [Test]
        public void ALimitNeverCutsAnEmojiInHalf() =>
            Assert.That(PlayerName.Normalize(new string('a', PlayerName.MaximumLength - 1) + "🎲", "Player"),
                Is.EqualTo(new string('a', PlayerName.MaximumLength - 1)));

        [TestCase(null)]
        [TestCase("   ")]
        [TestCase("\n\t")]
        public void EmptyNamesUseTheFallback(string name) =>
            Assert.That(PlayerName.Normalize(name, "Player 2"), Is.EqualTo("Player 2"));
    }
}
