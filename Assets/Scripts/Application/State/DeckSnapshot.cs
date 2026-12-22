using System;
using System.Collections.Generic;
using System.Linq;

public sealed class DeckSnapshot
{
    public DeckSnapshot(
        CardDeckType deck, IEnumerable<string> cards)
    {
        Deck = deck;
        Cards = Array.AsReadOnly(cards.ToArray());
    }

    public CardDeckType Deck { get; }
    public IReadOnlyList<string> Cards { get; }
}
