using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace Monopoly.Tests
{
    internal static class DebtTestCardDeck
    {
        public static CyclingCardDeck SetNext(CardResolutionController controller, CardDeckType type, string assetPath)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            string field = type == CardDeckType.Chance ? "chanceCards" : "communityChestCards";
            CyclingCardDeck deck = (CyclingCardDeck)typeof(CardResolutionController).GetField(field, flags).GetValue(controller);
            Queue<CardDefinitionSO> queue = (Queue<CardDefinitionSO>)typeof(CyclingCardDeck).GetField("cards", flags).GetValue(deck);
            CardDefinitionSO card = AssetDatabase.LoadAssetAtPath<CardDefinitionSO>(assetPath);
            Assert.That(card, Is.Not.Null);
            queue.Clear();
            queue.Enqueue(card);
            return deck;
        }
    }
}
