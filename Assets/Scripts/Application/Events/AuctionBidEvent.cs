public sealed class AuctionBidEvent : MatchEvent
{
    public AuctionBidEvent(int playerId, int amount)
    {
        PlayerId = playerId;
        Amount = amount;
    }

    public int PlayerId { get; }
    public int Amount { get; }
}
