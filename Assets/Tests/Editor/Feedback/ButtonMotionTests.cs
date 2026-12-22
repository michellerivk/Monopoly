using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class ButtonMotionTests
    {
        private const float Frame = 1f / 60f;
        private readonly ButtonFeel feel = new();
        private ButtonMotion motion;

        [SetUp]
        public void CreateMotion() => motion = new ButtonMotion(feel);

        [TestCase((int)ButtonState.Resting, 1f)]
        [TestCase((int)ButtonState.Disabled, 1f)]
        [TestCase((int)ButtonState.Hovered, 1.05f)]
        [TestCase((int)ButtonState.Pressed, 0.96f)]
        public void EveryStateHasItsSize(int state, float size)
        {
            Run((ButtonState)state, 0.5f);
            Assert.That(motion.Size, Is.EqualTo(size).Within(0.0001f));
        }

        [Test]
        public void TheSizeChangesSmoothlyAndReturnsToNormal()
        {
            motion.Advance(ButtonState.Hovered, Frame);
            Assert.That(motion.Size, Is.GreaterThan(1f).And.LessThan(feel.HoverSize));

            Run(ButtonState.Hovered, 0.5f);
            Run(ButtonState.Pressed, 0.5f);
            Run(ButtonState.Resting, 0.5f);
            Assert.That(motion.Size, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void AButtonThatAsksForAttentionGrowsAndShrinksAgain()
        {
            Run(ButtonState.Calling, feel.PulseSeconds / 2f);
            Assert.That(motion.Size, Is.EqualTo(feel.PulseSize).Within(0.005f));

            Run(ButtonState.Calling, feel.PulseSeconds / 2f);
            Assert.That(motion.Size, Is.EqualTo(1f).Within(0.005f));
        }

        [Test]
        public void ResetGivesTheNormalSizeAtOnce()
        {
            Run(ButtonState.Hovered, 0.5f);
            motion.Reset();
            Assert.That(motion.Size, Is.EqualTo(1f));
        }

        private void Run(ButtonState state, float seconds)
        {
            for (float time = 0f; time < seconds - Frame / 2f; time += Frame) motion.Advance(state, Frame);
        }
    }
}
