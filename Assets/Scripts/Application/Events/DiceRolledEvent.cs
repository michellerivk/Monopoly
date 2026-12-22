public sealed class DiceRolledEvent : MatchEvent
{
    public DiceRolledEvent(int playerId, DiceRoll roll)
    {
        PlayerId = playerId;
        Roll = roll;
    }

    public int PlayerId { get; }
    public DiceRoll Roll { get; }
}
