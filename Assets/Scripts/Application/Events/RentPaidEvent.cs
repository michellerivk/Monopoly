public sealed class RentPaidEvent : MatchEvent
{
    public RentPaidEvent(int payerId, int ownerId, string spaceId, int amount)
    {
        PayerId = payerId;
        OwnerId = ownerId;
        SpaceId = spaceId;
        Amount = amount;
    }

    public int PayerId { get; }
    public int OwnerId { get; }
    public string SpaceId { get; }
    public int Amount { get; }
}
