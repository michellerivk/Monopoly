public sealed class AuctionEndedEvent : MatchEvent
{
    public AuctionEndedEvent(int? winnerId, int price)
    {
        WinnerId = winnerId;
        Price = price;
    }

    // Empty when nobody bought the property.
    public int? WinnerId { get; }
    public int Price { get; }
}
