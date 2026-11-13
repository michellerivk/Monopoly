using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    internal static class DebtFlowTestDriver
    {
        public static PropertyFinanceView View => Object.FindAnyObjectByType<PropertyFinanceView>(FindObjectsInactive.Include);
        public static Button Button(FinanceAction action) => View.GetComponentsInChildren<Button>(true)
            .Single(button => button.name == action.ToString());
        public static void Choose(FinanceAction action)
        {
            Button button = Button(action);
            Assert.That(button.gameObject.activeInHierarchy, Is.True);
            Assert.That(button.interactable, Is.True, $"{action} must be available.");
            button.onClick.Invoke();
        }
    }
}
