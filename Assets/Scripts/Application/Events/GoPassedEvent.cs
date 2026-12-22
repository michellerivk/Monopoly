public sealed class GoPassedEvent : MatchEvent
{
    public GoPassedEvent(int playerId, int amount)
    {
        PlayerId = playerId;
        Amount = amount;
    }

    public int PlayerId { get; }
    public int Amount { get; }
}
