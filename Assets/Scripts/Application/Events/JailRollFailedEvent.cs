public sealed class JailRollFailedEvent : MatchEvent
{
    public JailRollFailedEvent(int playerId, int turnsRemaining)
    {
        PlayerId = playerId;
        TurnsRemaining = turnsRemaining;
    }

    public int PlayerId { get; }
    public int TurnsRemaining { get; }
}
