using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class TradeSummaryTextTests
    {
        [Test]
        public void ASentenceNamesOnePropertyAndCountsSeveral()
        {
            Assert.That(TradeSummaryText.Sentence("Maya", Array.Empty<string>(), 0), Is.EqualTo("Maya gives nothing."));
            Assert.That(TradeSummaryText.Sentence("Maya", Array.Empty<string>(), 1500), Is.EqualTo("Maya gives $1,500."));
            Assert.That(TradeSummaryText.Sentence("Maya", new[] { "Eilat Road" }, 0), Is.EqualTo("Maya gives Eilat Road."));
            Assert.That(TradeSummaryText.Sentence("Maya", new[] { "Eilat Road", "Short Line" }, 100),
                Is.EqualTo("Maya gives 2 properties and $100."));
        }

        [Test]
        public void AnEmptyOfferAsksWhatToTrade()
        {
            PlayerState maya = new(0, "Maya", 100);
            PlayerState noam = new(1, "Noam", 100);
            Assert.That(TradeSummaryText.Describe(null), Is.EqualTo(TradeSummaryText.Question));
            Assert.That(TradeSummaryText.Describe(new TradeOffer(maya, noam, 0, 0)), Is.EqualTo(TradeSummaryText.Question));
            Assert.That(TradeSummaryText.Describe(new TradeOffer(maya, noam, 0, 50)),
                Is.EqualTo("Maya gives nothing.  Noam gives $50."));
        }
    }
}
