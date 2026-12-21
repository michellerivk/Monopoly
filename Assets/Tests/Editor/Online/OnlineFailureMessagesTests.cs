using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class OnlineFailureMessagesTests
    {
        [Test]
        public void EveryFailureHasItsOwnMessage()
        {
            string[] messages = Enum.GetValues(typeof(SessionFailure)).Cast<SessionFailure>()
                .Where(failure => failure != SessionFailure.None).Select(OnlineFailureMessages.For).ToArray();

            Assert.That(messages, Has.All.Not.Empty);
            Assert.That(messages, Is.Unique);
        }

        [Test]
        public void NoFailureShowsNothing() =>
            Assert.That(OnlineFailureMessages.For(SessionFailure.None), Is.Empty);
    }
}
