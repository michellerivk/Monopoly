public sealed class CheckpointLoadResult
{
    public CheckpointLoadResult(CheckpointStatus status, string message, MatchSnapshot snapshot = null)
    {
        Status = status;
        Message = message;
        Snapshot = snapshot;
    }

    public CheckpointStatus Status { get; }
    public string Message { get; }
    public MatchSnapshot Snapshot { get; }
    public bool Succeeded => Snapshot != null && Status is CheckpointStatus.Loaded or CheckpointStatus.Recovered;
}
