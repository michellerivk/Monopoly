public sealed class HeldCardSnapshot
{
    public HeldCardSnapshot(
        int playerId, CardDeckType deck, string cardId)
    {
        PlayerId = playerId;
        Deck = deck;
        CardId = cardId;
    }

    public int PlayerId { get; }
    public CardDeckType Deck { get; }
    public string CardId { get; }
}
