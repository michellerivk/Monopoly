using System;
using UnityEngine;

[Serializable]
public sealed class PlayerSetupEntry
{
    [SerializeField] private string displayName;
    [SerializeField] private string pawnId;

    public string DisplayName => displayName;
    public string PawnId => pawnId;

    public PlayerSetupEntry(string displayName, string pawnId)
    {
        this.displayName = displayName;
        this.pawnId = pawnId;

        Debug.Log("Name: " + displayName + ", PawnID: " + pawnId);
    }
}