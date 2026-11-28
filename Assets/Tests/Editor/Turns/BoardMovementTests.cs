using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class BoardMovementTests
    {
        [Test]
        public void ForwardMovementAwardsGoOnEveryWrap()
        {
            BoardMovementStep[] steps = BoardMovement.Forward(3, 6, 4).ToArray();

            Assert.That(steps.Select(step => step.SpaceIndex), Is.EqualTo(new[] { 0, 1, 2, 3, 0, 1 }));
            Assert.That(steps.Select(step => step.AwardsGo),
                Is.EqualTo(new[] { true, false, false, false, true, false }));
        }

        [Test]
        public void ZeroForwardStepsProduceNoMovementOrReward()
        {
            Assert.That(BoardMovement.Forward(0, 0, 40), Is.Empty);
        }

        [Test]
        public void DirectAndBackwardMoveWithoutAwardingGo()
        {
            BoardMovementStep direct = BoardMovement.Direct(0, 40);
            BoardMovementStep backward = BoardMovement.Backward(2, -3, 40);

            Assert.That(direct.SpaceIndex, Is.Zero);
            Assert.That(direct.AwardsGo, Is.False);
            Assert.That(backward.SpaceIndex, Is.EqualTo(39));
            Assert.That(backward.AwardsGo, Is.False);
        }

        [Test]
        public void InvalidMovementFailsBeforeProducingAStep()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardMovement.Forward(40, 1, 40).ToArray());
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardMovement.Forward(0, -1, 40).ToArray());
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardMovement.Direct(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardMovement.Backward(0, 1, 40));
        }
    }
}
