using System;
using UnityEngine;

public static class PlayerSetupDataStore
{
    public static PlayerSetupData Current { get; private set; }

    public static bool HasSetup => Current != null;

    public static void Set(PlayerSetupData setup)
    {
        Current = setup ?? throw new ArgumentNullException(nameof(setup));
    }

    public static void Clear()
    {
        Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlayStart()
    {
        Clear();
    }
}