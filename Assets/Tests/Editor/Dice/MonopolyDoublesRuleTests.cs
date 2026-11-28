using System;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class MonopolyDoublesRuleTests
    {
        [Test]
        public void UnequalDiceEndTheTurnAfterResolution()
        {
            MonopolyDoublesRule rule = new();
            rule.BeginTurn();

            Assert.That(rule.Evaluate(new DiceRoll(2, 3)),
                Is.EqualTo(DoublesRollOutcome.EndTurnAfterResolution));
        }

        [Test]
        public void FirstTwoDoublesGrantExtraRollsAndThirdSendsThePlayerToJail()
        {
            MonopolyDoublesRule rule = new();
            rule.BeginTurn();

            Assert.That(rule.Evaluate(new DiceRoll(2, 2)),
                Is.EqualTo(DoublesRollOutcome.ExtraRollAfterResolution));
            Assert.That(rule.Evaluate(new DiceRoll(3, 3)),
                Is.EqualTo(DoublesRollOutcome.ExtraRollAfterResolution));
            Assert.That(rule.Evaluate(new DiceRoll(4, 4)),
                Is.EqualTo(DoublesRollOutcome.GoDirectlyToJail));
        }

        [Test]
        public void BeginningATurnResetsTheDoublesCounter()
        {
            MonopolyDoublesRule rule = new();
            rule.BeginTurn();
            rule.Evaluate(new DiceRoll(2, 2));
            rule.Evaluate(new DiceRoll(3, 3));

            rule.BeginTurn();

            Assert.That(rule.Evaluate(new DiceRoll(4, 4)),
                Is.EqualTo(DoublesRollOutcome.ExtraRollAfterResolution));
        }

        [Test]
        public void DiceRollKeepsBothFaceValuesAndTheirTotal()
        {
            DiceRoll roll = new(1, 6);

            Assert.That(roll.DieA, Is.EqualTo(1));
            Assert.That(roll.DieB, Is.EqualTo(6));
            Assert.That(roll.Total, Is.EqualTo(7));
        }

        [TestCase(0, 1, "dieA")]
        [TestCase(7, 1, "dieA")]
        [TestCase(1, 0, "dieB")]
        [TestCase(1, 7, "dieB")]
        public void DiceRollRejectsFaceValuesOutsideOneThroughSix(int dieA, int dieB, string parameter)
        {
            Assert.That(() => new DiceRoll(dieA, dieB),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(parameter));
        }
    }
}
