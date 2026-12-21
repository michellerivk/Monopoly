using UnityEngine;

// Hands the launch description over to the Gameplay scene that opens next.
public static class MatchLaunchInput
{
    private static MatchLaunch pending;

    public static void Stage(MatchLaunch launch) => pending = launch;

    public static MatchLaunch Take()
    {
        MatchLaunch launch = pending ?? MatchLaunch.Local();
        Reset();
        return launch;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => pending = null;
}
