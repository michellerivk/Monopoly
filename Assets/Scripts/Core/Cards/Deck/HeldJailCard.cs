public sealed class HeldJailCard
{
    public CardDefinitionSO Card { get; }
    public CyclingCardDeck SourceDeck { get; }
    public HeldJailCard(CardDefinitionSO card, CyclingCardDeck sourceDeck)
    {
        Card = card;
        SourceDeck = sourceDeck;
    }
}
