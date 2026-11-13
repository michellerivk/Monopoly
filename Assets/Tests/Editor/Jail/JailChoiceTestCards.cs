using System.Reflection;
using NUnit.Framework;

namespace Monopoly.Tests
{
    internal static class JailChoiceTestCards
    {
        public static CyclingCardDeck GiveRetainedCard(
            CardResolutionController controller, PlayerState player, CardDeckType deckType)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            string deckField = deckType == CardDeckType.Chance ? "chanceCards" : "communityChestCards";
            CyclingCardDeck deck = (CyclingCardDeck)typeof(CardResolutionController)
                .GetField(deckField, flags).GetValue(controller);
            GetOutOfJailCardStore store = (GetOutOfJailCardStore)typeof(CardResolutionController)
                .GetField("getOutOfJailCards", flags).GetValue(controller);
            int count = deck.Count;
            for (int index = 0; index < count; index++)
            {
                CardDefinitionSO card = deck.DrawNext();
                if (card.Effect.RetainCardAfterResolution)
                {
                    store.Hold(player, card, deck);
                    player.ReceiveGetOutOfJailCard();
                    return deck;
                }

                deck.ReturnToBottom(card);
            }

            Assert.Fail($"The {deckType} test deck has no retained jail card.");
            return null;
        }
    }
}
