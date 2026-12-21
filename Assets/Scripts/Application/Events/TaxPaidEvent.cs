public sealed class TaxPaidEvent : MatchEvent
{
    public TaxPaidEvent(int playerId, int amount)
    {
        PlayerId = playerId;
        Amount = amount;
    }

    public int PlayerId { get; }
    public int Amount { get; }
}
