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
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException(
                "A player setup entry needs a display name.", nameof(displayName));
        }

        if (string.IsNullOrWhiteSpace(pawnId))
        {
            throw new ArgumentException(
                "A player setup entry needs a pawn ID.", nameof(pawnId));
        }

        this.displayName = displayName.Trim();
        this.pawnId = pawnId.Trim();
    }
}
