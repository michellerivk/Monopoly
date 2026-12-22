using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class DriftPathTests
    {
        [TestCase(50f, 50f)]
        [TestCase(103f, -97f)]
        [TestCase(-103f, 97f)]
        public void WhatLeavesOnOneSideComesBackOnTheOther(float position, float expected) =>
            Assert.That(DriftPath.Wrap(position, -100f, 100f), Is.EqualTo(expected).Within(0.001f));
    }
}
