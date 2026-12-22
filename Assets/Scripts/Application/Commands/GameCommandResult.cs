public readonly struct GameCommandResult
{
    public GameCommandResult(GameCommandStatus status, long revision)
    {
        Status = status;
        Revision = revision;
    }

    public GameCommandStatus Status { get; }
    public long Revision { get; }
    public bool IsAccepted => Status == GameCommandStatus.Accepted;
}
