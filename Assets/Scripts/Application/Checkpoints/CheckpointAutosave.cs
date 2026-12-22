using System;

public sealed class CheckpointAutosave
{
    private readonly Func<CheckpointSaveResult> save;
    private long attemptedRevision;

    public CheckpointAutosave(long initialRevision, Func<CheckpointSaveResult> save)
    {
        attemptedRevision = initialRevision;
        State = initialRevision > 0 ? MatchSaveState.Saved : MatchSaveState.NotSaved;
        this.save = save ?? throw new ArgumentNullException(nameof(save));
    }

    public MatchSaveState State { get; private set; }

    public CheckpointSaveResult SaveIfChanged(long revision)
    {
        if (revision <= attemptedRevision) return null;

        attemptedRevision = revision;
        CheckpointSaveResult result = save();
        State = result.Succeeded ? MatchSaveState.Saved : MatchSaveState.LastSaveFailed;
        return result;
    }
}
