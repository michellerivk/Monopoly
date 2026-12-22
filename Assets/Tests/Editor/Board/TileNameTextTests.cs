using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class TileNameTextTests
    {
        [Test]
        public void TheLastWordOfANameGetsALineOfItsOwn()
        {
            Assert.That(TileNameText.BreakBeforeLastWord("Eilat Road"), Is.EqualTo("Eilat\nRoad"));
            Assert.That(TileNameText.BreakBeforeLastWord("Ben Yehuda Street"), Is.EqualTo("Ben Yehuda\nStreet"));
            Assert.That(TileNameText.BreakBeforeLastWord(" Short  Line "), Is.EqualTo("Short\nLine"));
            Assert.That(TileNameText.BreakBeforeLastWord("Chance"), Is.EqualTo("Chance"));
            Assert.That(TileNameText.BreakBeforeLastWord(string.Empty), Is.Empty);
        }
    }
}
