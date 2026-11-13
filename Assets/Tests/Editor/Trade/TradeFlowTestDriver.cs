using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    internal static class TradeFlowTestDriver
    {
        public static TradeView View => Object.FindAnyObjectByType<TradeView>(FindObjectsInactive.Include);
        public static Button Entry => Object.FindObjectsByType<Button>(FindObjectsInactive.Include)
            .Single(button => button.name == "Trade Button");
        public static Button Button(TradeAction action) => View.GetComponentsInChildren<Button>(true)
            .Single(button => button.name == "Trade " + action);
        public static void Choose(TradeAction action)
        {
            Button button = action == TradeAction.Open ? Entry : Button(action);
            Assert.That(button.gameObject.activeInHierarchy && button.IsInteractable(), Is.True, $"{action} must be available.");
            button.onClick.Invoke();
        }
        public static TMP_InputField Cash(bool offered) => View.GetComponentsInChildren<TMP_InputField>(true)
            .Single(input => input.name == (offered ? "Offered Cash Input" : "Requested Cash Input"));
        public static Toggle Property(PropertyDefinitionSO property) => View.GetComponentsInChildren<TradePropertyRowView>(true)
            .Single(row => row.Property == property).GetComponent<Toggle>();
    }
}
