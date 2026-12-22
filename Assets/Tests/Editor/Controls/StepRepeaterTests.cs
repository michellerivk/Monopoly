using GameControls;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class StepRepeaterTests
    {
        private readonly StepRepeater steps = new(0.4f, 0.1f);

        [SetUp]
        public void LetGo() => steps.Advance(Vector2.zero, 0f);

        [Test]
        public void AHeldStickStepsAtOnceThenWaitsThenRepeats()
        {
            Assert.That(steps.Advance(Vector2.up, 0.02f), Is.True);
            Assert.That(steps.Advance(Vector2.up, 0.3f), Is.False);
            Assert.That(steps.Advance(Vector2.up, 0.15f), Is.True);
            Assert.That(steps.Advance(Vector2.up, 0.02f), Is.False);
            Assert.That(steps.Advance(Vector2.up, 0.1f), Is.True);
        }

        [Test]
        public void ANewDirectionStepsAtOnce()
        {
            Assert.That(steps.Advance(Vector2.up, 0.02f), Is.True);
            Assert.That(steps.Advance(Vector2.left, 0.02f), Is.True);
            Assert.That(steps.Advance(Vector2.zero, 0.02f), Is.False);
            Assert.That(steps.Advance(Vector2.left, 0.02f), Is.True);
        }

        [Test]
        public void AStickThatIsBarelyTouchedDoesNothing() =>
            Assert.That(steps.Advance(new Vector2(0.2f, 0.1f), 0.02f), Is.False);
    }
}
