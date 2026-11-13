using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    internal static class PropertyAuctionTestDriver
    {
        public static IEnumerator WithdrawEveryoneAndContinue()
        {
            PropertyAuctionView view = Object.FindAnyObjectByType<PropertyAuctionView>();
            Assert.That(view, Is.Not.Null, "A declined/unaffordable property must open an auction.");
            Button withdraw = view.GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "Auction Withdraw Button");
            Button finish = view.GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "Auction Continue Button");
            float deadline = Time.realtimeSinceStartup + 5f;
            while (withdraw.gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(withdraw.interactable, Is.True);
                withdraw.onClick.Invoke();
                yield return null;
            }

            Assert.That(finish.gameObject.activeInHierarchy, Is.True);
            finish.onClick.Invoke();
            finish.onClick.Invoke();
            Assert.That(view.gameObject.activeSelf, Is.False);
        }
    }
}
