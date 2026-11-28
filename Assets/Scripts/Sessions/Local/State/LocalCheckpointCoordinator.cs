using System;

internal sealed class LocalCheckpointCoordinator
{
    private readonly ISaveSystem saves;

    public LocalCheckpointCoordinator(ISaveSystem saves)
    {
        this.saves = saves ?? throw new ArgumentNullException(nameof(saves));
    }

    public CheckpointLoadResult Load() => saves.Load();

    public CheckpointSaveResult Save(Func<MatchSnapshot> capture)
    {
        MatchSnapshot snapshot;
        try { snapshot = capture(); }
        catch (InvalidOperationException)
        {
            return new CheckpointSaveResult(CheckpointStatus.MatchUnavailable,
                "The current match state could not be saved.");
        }

        return saves.Save(snapshot);
    }
}
