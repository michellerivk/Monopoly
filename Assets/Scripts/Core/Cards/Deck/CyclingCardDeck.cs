using System;
using System.Collections.Generic;

public sealed class CyclingCardDeck
{
    private readonly Queue<CardDefinitionSO> cards;

    public int Count => cards.Count;
    public IEnumerable<CardDefinitionSO> ReadCards() => cards.ToArray();

    internal void Restore(IEnumerable<CardDefinitionSO> orderedCards)
    {
        cards.Clear();
        foreach (CardDefinitionSO card in orderedCards) cards.Enqueue(card);
    }

    internal CyclingCardDeck(IEnumerable<CardDefinitionSO> orderedCards)
    {
        cards = new Queue<CardDefinitionSO>(orderedCards);
    }

    public CyclingCardDeck(CardDeckSO deck, CardDeckType expectedDeckType, Random random)
    {
        if (deck == null)
        {
            throw new ArgumentNullException(nameof(deck));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        if (deck.DeckType != expectedDeckType)
        {
            throw new ArgumentException(
                $"{deck.name} is a {deck.DeckType} deck, not {expectedDeckType}.",
                nameof(deck));
        }

        var shuffledCards = new List<CardDefinitionSO>(deck.Cards);
        ValidateCards(shuffledCards, expectedDeckType, deck.name);
        Shuffle(shuffledCards, random);

        cards = new Queue<CardDefinitionSO>(shuffledCards);
    }

    public CardDefinitionSO DrawNext()
    {
        if (cards.Count == 0)
        {
            throw new InvalidOperationException(
                "The deck has no cards available to draw.");
        }

        return cards.Dequeue();
    }

    public void ReturnToBottom(CardDefinitionSO card)
    {
        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        cards.Enqueue(card);
    }

    private static void Shuffle(IList<CardDefinitionSO> cardsToShuffle, Random random)
    {
        for (int index = cardsToShuffle.Count - 1; index > 0; index--)
        {
            int randomIndex = random.Next(index + 1);

            (cardsToShuffle[index], cardsToShuffle[randomIndex]) =
                (cardsToShuffle[randomIndex], cardsToShuffle[index]);
        }
    }

    private static void ValidateCards(IReadOnlyList<CardDefinitionSO> cardsToValidate, CardDeckType expectedDeckType, string deckName)
    {
        if (cardsToValidate.Count == 0)
        {
            throw new InvalidOperationException($"{deckName} contains no cards.");
        }

        for (int index = 0; index < cardsToValidate.Count; index++)
        {
            CardDefinitionSO card = cardsToValidate[index];

            if (card == null)
            {
                throw new InvalidOperationException(
                    $"{deckName} contains an empty card at index {index}.");
            }

            if (card.DeckType != expectedDeckType)
            {
                throw new InvalidOperationException(
                    $"{card.name} belongs to {card.DeckType}, not {expectedDeckType}.");
            }

            if (card.Effect == null)
            {
                throw new InvalidOperationException(
                    $"{card.name} has no card effect assigned.");
            }
        }
    }
}
