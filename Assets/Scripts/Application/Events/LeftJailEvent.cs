public sealed class LeftJailEvent : MatchEvent
{
    public LeftJailEvent(int playerId, JailExit exit, int finePaid = 0)
    {
        PlayerId = playerId;
        Exit = exit;
        FinePaid = finePaid;
    }

    public int PlayerId { get; }
    public JailExit Exit { get; }
    public int FinePaid { get; }
}
