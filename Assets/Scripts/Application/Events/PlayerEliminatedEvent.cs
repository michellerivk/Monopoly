public sealed class PlayerEliminatedEvent : MatchEvent
{
    public PlayerEliminatedEvent(int playerId) => PlayerId = playerId;

    public int PlayerId { get; }
}
