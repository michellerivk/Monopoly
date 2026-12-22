// A house or hotel was built or sold.
public sealed class DevelopmentChangedEvent : MatchEvent
{
    public DevelopmentChangedEvent(int playerId, string spaceId, bool built)
    {
        PlayerId = playerId;
        SpaceId = spaceId;
        Built = built;
    }

    public int PlayerId { get; }
    public string SpaceId { get; }
    public bool Built { get; }
}
