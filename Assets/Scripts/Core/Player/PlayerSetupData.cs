using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PlayerSetupData
{
    [SerializeField] private List<PlayerSetupEntry> players = new();

    public IReadOnlyList<PlayerSetupEntry> Players => players;
    public int PlayerCount => players.Count;

    public PlayerSetupData()
    {
    }

    public PlayerSetupData(IEnumerable<PlayerSetupEntry> players)
    {
        if (players == null)
        {
            throw new ArgumentNullException(nameof(players));
        }

        this.players = new List<PlayerSetupEntry>();
        var pawnIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (PlayerSetupEntry player in players)
        {
            if (player == null)
            {
                throw new ArgumentException(
                    "Player setup data cannot contain a null player.", nameof(players));
            }

            if (!pawnIds.Add(player.PawnId))
            {
                throw new ArgumentException(
                    $"Pawn ID '{player.PawnId}' is assigned more than once.", nameof(players));
            }

            this.players.Add(player);
        }
    }
}

