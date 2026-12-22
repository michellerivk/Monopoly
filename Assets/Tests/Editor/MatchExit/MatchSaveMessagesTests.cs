using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class MatchSaveMessagesTests
    {
        [Test]
        public void EveryStateHasItsOwnMessage()
        {
            string[] messages = Enum.GetValues(typeof(MatchSaveState)).Cast<MatchSaveState>()
                .Select(MatchSaveMessages.Describe).ToArray();

            Assert.That(messages, Has.None.Empty);
            Assert.That(messages, Is.Unique);
        }
    }
}
