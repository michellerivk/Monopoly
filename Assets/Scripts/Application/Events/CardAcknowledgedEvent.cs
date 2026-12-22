public sealed class CardAcknowledgedEvent : MatchEvent
{
    public CardAcknowledgedEvent(int playerId, string cardId)
    {
        PlayerId = playerId;
        CardId = cardId;
    }

    public int PlayerId { get; }
    public string CardId { get; }
}
