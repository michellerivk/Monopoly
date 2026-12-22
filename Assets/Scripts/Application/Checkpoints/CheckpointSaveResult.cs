public sealed class CheckpointSaveResult
{
    public CheckpointSaveResult(CheckpointStatus status, string message)
    {
        Status = status;
        Message = message;
    }

    public CheckpointStatus Status { get; }
    public string Message { get; }
    public bool Succeeded => Status == CheckpointStatus.Saved;
}
