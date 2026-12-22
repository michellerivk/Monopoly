using GameAudio;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class DecibelsTests
    {
        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.02f)]
        [TestCase(0.1f, -20f)]
        [TestCase(0.001f, -60f)]
        public void ALevelBecomesDecibels(float level, float expected) =>
            Assert.That(Decibels.FromLevel(level), Is.EqualTo(expected).Within(0.01f));

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(0.00001f)]
        public void NothingIsQuieterThanSilence(float level) =>
            Assert.That(Decibels.FromLevel(level), Is.EqualTo(Decibels.Silence));

        [Test]
        public void NothingIsLouderThanFullVolume() => Assert.That(Decibels.FromLevel(5f), Is.EqualTo(0f));
    }
}
