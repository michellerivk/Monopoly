using UnityEngine;

internal static class LocalMatchRestoreInput
{
    private static MatchSnapshot pending;
    private static string notice;

    public static void Stage(MatchSnapshot snapshot, string restoreNotice = null)
    {
        pending = snapshot;
        notice = restoreNotice;
    }

    public static MatchSnapshot Take(out string restoreNotice)
    {
        MatchSnapshot snapshot = pending;
        restoreNotice = notice;
        Reset();
        return snapshot;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        pending = null;
        notice = null;
    }
}
