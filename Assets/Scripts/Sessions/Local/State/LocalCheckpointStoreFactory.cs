using System.IO;
using UnityEngine;

internal static class LocalCheckpointStoreFactory
{
    internal const string FileName = "local-match.json";

    public static ISaveSystem Create(IMatchContentCatalog content)
    {
        var validator = new MatchSnapshotValidator(content);
        return new JsonCheckpointStore(Path.Combine(Application.persistentDataPath, FileName),
            content.Version, validator.Validate);
    }
}
