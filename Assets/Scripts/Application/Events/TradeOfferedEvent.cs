public sealed class TradeOfferedEvent : MatchEvent
{
    public TradeOfferedEvent(int proposerId, int recipientId)
    {
        ProposerId = proposerId;
        RecipientId = recipientId;
    }

    public int ProposerId { get; }
    public int RecipientId { get; }
}
