using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace Monopoly.Tests
{
    internal static class DebtTestCardDeck
    {
        public static CyclingCardDeck SetNext(CardResolutionController controller, CardDeckType type, string assetPath,
            bool preserveDeck = false)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            CyclingCardDeck deck = GetDeck(controller, type);
            Queue<CardDefinitionSO> queue = (Queue<CardDefinitionSO>)typeof(CyclingCardDeck).GetField("cards", flags).GetValue(deck);
            CardDefinitionSO card = AssetDatabase.LoadAssetAtPath<CardDefinitionSO>(assetPath);
            Assert.That(card, Is.Not.Null);
            CardDefinitionSO[] remaining = preserveDeck ? queue.Where(value => value != card).ToArray()
                : System.Array.Empty<CardDefinitionSO>();
            queue.Clear();
            queue.Enqueue(card);
            foreach (CardDefinitionSO next in remaining) queue.Enqueue(next);
            return deck;
        }

        public static object Authority(CardResolutionController controller) => typeof(CardResolutionController)
            .GetProperty("Authority", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);

        public static CyclingCardDeck GetDeck(CardResolutionController controller, CardDeckType deck)
        {
            object authority = Authority(controller);
            return (CyclingCardDeck)authority.GetType().GetMethod("GetDeck").Invoke(authority, new object[] { deck });
        }
    }
}
