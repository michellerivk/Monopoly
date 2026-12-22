public sealed class MatchEndedEvent : MatchEvent
{
    public MatchEndedEvent(int? winnerId) => WinnerId = winnerId;

    public int? WinnerId { get; }
}
