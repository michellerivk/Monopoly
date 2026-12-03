using UnityEngine;

internal static class LocalMatchLaunchInput
{
    private static MatchSnapshot pending;
    private static string notice;
    private static bool autosaveEnabled;

    public static void Stage(MatchSnapshot snapshot, string restoreNotice = null, bool enableAutosave = false)
    {
        pending = snapshot;
        notice = restoreNotice;
        autosaveEnabled = enableAutosave;
    }

    public static MatchSnapshot Take(out string restoreNotice, out bool enableAutosave)
    {
        MatchSnapshot snapshot = pending;
        restoreNotice = notice;
        enableAutosave = autosaveEnabled;
        Reset();
        return snapshot;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        pending = null;
        notice = null;
        autosaveEnabled = false;
    }
}
