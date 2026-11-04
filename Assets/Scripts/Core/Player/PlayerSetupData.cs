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

        this.players = new List<PlayerSetupEntry>(players);
    }
}
