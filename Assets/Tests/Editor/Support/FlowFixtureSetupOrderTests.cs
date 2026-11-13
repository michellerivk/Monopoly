using System;
using System.Reflection;
using NUnit.Framework;
using NUnit.Framework.Internal;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    public sealed class FlowFixtureSetupOrderTests
    {
        [TestCase(typeof(GameFinishedFlowTests), 1)]
        [TestCase(typeof(JailChoiceFlowTests), 2)]
        [TestCase(typeof(PropertyAuctionFlowTests), 2)]
        [TestCase(typeof(DebtFlowTests), 2)]
        [TestCase(typeof(TradeFlowTests), 2)]
        [TestCase(typeof(GameplaySceneLifecycleTests), 1)]
        public void PlayModeEntryHasItsOwnSetupBeforeScenePreparation(Type fixture, int expectedSetups)
        {
            MethodInfo[] setups = Reflect.GetMethodsWithAttribute(fixture, typeof(UnitySetUpAttribute), true);

            Assert.That(setups.Length, Is.EqualTo(expectedSetups));
            Assert.That(setups[0].DeclaringType, Is.EqualTo(typeof(PlayModeFlowFixture)));
            Assert.That(setups[0].Name, Is.EqualTo(nameof(PlayModeFlowFixture.EnterPlayModeForFlow)));
            for (int index = 1; index < setups.Length; index++)
            {
                Assert.That(setups[index].DeclaringType, Is.EqualTo(fixture));
            }
        }
    }
}
