using UnityEngine;

internal static class LocalMatchRestoreInput
{
    private static MatchSnapshot pending;

    public static void Stage(MatchSnapshot snapshot) => pending = snapshot;

    public static MatchSnapshot Take()
    {
        MatchSnapshot snapshot = pending;
        pending = null;
        return snapshot;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => pending = null;
}
