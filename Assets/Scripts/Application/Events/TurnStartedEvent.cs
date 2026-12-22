public sealed class TurnStartedEvent : MatchEvent
{
    public TurnStartedEvent(int playerId) => PlayerId = playerId;

    public int PlayerId { get; }
}
