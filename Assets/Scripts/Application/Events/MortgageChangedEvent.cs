// A property was mortgaged or redeemed.
public sealed class MortgageChangedEvent : MatchEvent
{
    public MortgageChangedEvent(int playerId, string spaceId, bool mortgaged)
    {
        PlayerId = playerId;
        SpaceId = spaceId;
        Mortgaged = mortgaged;
    }

    public int PlayerId { get; }
    public string SpaceId { get; }
    public bool Mortgaged { get; }
}
