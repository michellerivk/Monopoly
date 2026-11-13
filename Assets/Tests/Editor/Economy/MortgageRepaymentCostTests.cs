using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class MortgageRepaymentCostTests
    {
        [TestCase(0, 0)]
        [TestCase(1, 2)]
        [TestCase(9, 10)]
        [TestCase(10, 11)]
        [TestCase(75, 83)]
        [TestCase(100, 110)]
        public void PrincipalPlusTenPercentRoundsTheFeeUp(int principal, int expected) =>
            Assert.That(MortgageRepaymentCost.Calculate(principal), Is.EqualTo(expected));

        [Test]
        public void InvalidOrOverflowingPrincipalIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MortgageRepaymentCost.Calculate(-1));
            Assert.Throws<OverflowException>(() => MortgageRepaymentCost.Calculate(int.MaxValue));
        }
    }
}
