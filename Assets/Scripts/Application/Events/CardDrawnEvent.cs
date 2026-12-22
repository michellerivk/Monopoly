public sealed class CardDrawnEvent : MatchEvent
{
    public CardDrawnEvent(int playerId, string cardId)
    {
        PlayerId = playerId;
        CardId = cardId;
    }

    public int PlayerId { get; }
    public string CardId { get; }
}
