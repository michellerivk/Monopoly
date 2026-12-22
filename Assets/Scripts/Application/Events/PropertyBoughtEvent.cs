public sealed class PropertyBoughtEvent : MatchEvent
{
    public PropertyBoughtEvent(int playerId, string spaceId, int price)
    {
        PlayerId = playerId;
        SpaceId = spaceId;
        Price = price;
    }

    public int PlayerId { get; }
    public string SpaceId { get; }
    public int Price { get; }
}
