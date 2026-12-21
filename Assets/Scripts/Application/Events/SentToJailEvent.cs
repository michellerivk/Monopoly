public sealed class SentToJailEvent : MatchEvent
{
    public SentToJailEvent(int playerId) => PlayerId = playerId;

    public int PlayerId { get; }
}
