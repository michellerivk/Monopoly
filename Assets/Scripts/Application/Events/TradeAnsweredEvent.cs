public sealed class TradeAnsweredEvent : MatchEvent
{
    public TradeAnsweredEvent(int proposerId, int recipientId, bool accepted)
    {
        ProposerId = proposerId;
        RecipientId = recipientId;
        Accepted = accepted;
    }

    public int ProposerId { get; }
    public int RecipientId { get; }
    public bool Accepted { get; }
}
