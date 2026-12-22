using System;
using System.IO;

public sealed class JsonCheckpointStore : ISaveSystem
{
    private static readonly object FileGate = new();

    private readonly string primary;
    private readonly string previous;
    private readonly Func<MatchSnapshot, string> validate;
    private readonly string contentVersion;

    public JsonCheckpointStore(string filePath, string contentVersion, Func<MatchSnapshot, string> validate)
    {
        primary = Path.GetFullPath(filePath);
        previous = primary + ".previous";
        this.contentVersion = contentVersion ?? throw new ArgumentNullException(nameof(contentVersion));
        this.validate = validate ?? throw new ArgumentNullException(nameof(validate));
    }

    public CheckpointSaveResult Save(MatchSnapshot snapshot)
    {
        lock (FileGate)
        {
            if (snapshot == null)
                return new CheckpointSaveResult(CheckpointStatus.Invalid, "No match state is available to save.");

            CheckpointLoadResult candidate = Validate(snapshot);
            if (!candidate.Succeeded) return new CheckpointSaveResult(candidate.Status, candidate.Message);

            CheckpointLoadResult current = Read(primary);
            CheckpointLoadResult backup = Read(previous);
            if (IsNewer(current, snapshot) || IsNewer(backup, snapshot))
                return new CheckpointSaveResult(CheckpointStatus.StaleRevision, "A newer checkpoint already exists.");
            if (current.Status == CheckpointStatus.StorageUnavailable || backup.Status == CheckpointStatus.StorageUnavailable)
                return new CheckpointSaveResult(CheckpointStatus.StorageUnavailable, "An existing checkpoint could not be read.");

            return Write(snapshot, current.Succeeded);
        }
    }

    public CheckpointLoadResult Load()
    {
        lock (FileGate)
        {
            CheckpointLoadResult current = Read(primary);
            if (current.Succeeded) return current;

            CheckpointLoadResult backup = Read(previous);
            if (backup.Succeeded)
                return new CheckpointLoadResult(CheckpointStatus.Recovered,
                    "Recovered the previous local checkpoint.", backup.Snapshot);

            return current.Status == CheckpointStatus.Missing ? backup : current;
        }
    }

    private CheckpointSaveResult Write(MatchSnapshot snapshot, bool retainPrimary)
    {
        string temporary = primary + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(primary));
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonCheckpointCodec.Write(stream, snapshot);
                stream.Flush(true);
            }

            if (File.Exists(primary)) File.Replace(temporary, primary, retainPrimary ? previous : null);
            else File.Move(temporary, primary);

            return new CheckpointSaveResult(CheckpointStatus.Saved, "Local game saved.");
        }
        catch (Exception error) when (IsStorageError(error))
        {
            return new CheckpointSaveResult(CheckpointStatus.StorageUnavailable, "The checkpoint could not be written.");
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (IsStorageError(error)) { }
        }
    }

    private CheckpointLoadResult Read(string path)
    {
        try
        {
            using FileStream stream = File.OpenRead(path);
            CheckpointLoadResult decoded = JsonCheckpointCodec.Read(stream);
            return decoded.Succeeded ? Validate(decoded.Snapshot) : decoded;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return new CheckpointLoadResult(CheckpointStatus.Missing, "There is no local checkpoint.");
        }
        catch (Exception error) when (IsStorageError(error))
        {
            return new CheckpointLoadResult(CheckpointStatus.StorageUnavailable, "The checkpoint could not be read.");
        }
    }

    private CheckpointLoadResult Validate(MatchSnapshot snapshot)
    {
        if (snapshot.SchemaVersion != MatchSnapshot.CurrentSchema || snapshot.ContentVersion != contentVersion)
            return new CheckpointLoadResult(CheckpointStatus.Incompatible, "The checkpoint uses different game content or schema.");

        string error = validate(snapshot);
        return error == null
            ? new CheckpointLoadResult(CheckpointStatus.Loaded, "Checkpoint loaded.", snapshot)
            : new CheckpointLoadResult(CheckpointStatus.Invalid, error);
    }

    private static bool IsNewer(CheckpointLoadResult saved, MatchSnapshot candidate) =>
        saved.Succeeded && saved.Snapshot.MatchId == candidate.MatchId && saved.Snapshot.Revision > candidate.Revision;

    private static bool IsStorageError(Exception error) =>
        error is IOException or UnauthorizedAccessException or NotSupportedException;
}
