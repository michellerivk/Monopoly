using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AuctionBidParserTests
    {
        [TestCase(null, false, 0)]
        [TestCase("", false, 0)]
        [TestCase("0", false, 0)]
        [TestCase("-1", false, 0)]
        [TestCase("+1", false, 0)]
        [TestCase("1.5", false, 0)]
        [TestCase("1,000", false, 0)]
        [TestCase("$1", false, 0)]
        [TestCase(" 1 ", false, 0)]
        [TestCase("2147483648", false, 0)]
        [TestCase("1", true, 1)]
        [TestCase("25", true, 25)]
        [TestCase("2147483647", true, int.MaxValue)]
        public void OnlyPositiveWholeDollarAmountsAreAccepted(string text, bool accepted, int expected)
        {
            Assert.That(AuctionBidParser.TryParse(text, out int amount), Is.EqualTo(accepted));
            Assert.That(amount, Is.EqualTo(expected));
        }
    }
}
