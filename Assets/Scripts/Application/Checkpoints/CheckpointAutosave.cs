using System;

public sealed class CheckpointAutosave
{
    private readonly Func<CheckpointSaveResult> save;
    private long attemptedRevision;

    public CheckpointAutosave(long initialRevision, Func<CheckpointSaveResult> save)
    {
        attemptedRevision = initialRevision;
        this.save = save ?? throw new ArgumentNullException(nameof(save));
    }

    public CheckpointSaveResult SaveIfChanged(long revision)
    {
        if (revision <= attemptedRevision) return null;

        attemptedRevision = revision;
        return save();
    }
}
