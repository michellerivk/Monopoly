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
            CyclingCardDeck deck = DebtTestCardDeck.GetDeck(controller, deckType);
            object authority = DebtTestCardDeck.Authority(controller);
            GetOutOfJailCardStore store = (GetOutOfJailCardStore)authority.GetType()
                .GetField("heldCards", flags).GetValue(authority);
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
