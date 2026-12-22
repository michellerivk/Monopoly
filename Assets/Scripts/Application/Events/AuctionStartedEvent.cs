public sealed class AuctionStartedEvent : MatchEvent
{
    public AuctionStartedEvent(string spaceId) => SpaceId = spaceId;

    public string SpaceId { get; }
}
