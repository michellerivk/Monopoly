using System;
using System.Collections.Generic;
using System.Linq;

public sealed class LobbyState
{
    public LobbyState(int epoch, int revision, bool isStarting, IEnumerable<LobbySeat> seats)
    {
        Epoch = epoch;
        Revision = revision;
        IsStarting = isStarting;
        Seats = Array.AsReadOnly(seats.ToArray());
    }

    // The epoch rises with every new host, the revision with every change.
    public int Epoch { get; }
    public int Revision { get; }
    public bool IsStarting { get; }
    public IReadOnlyList<LobbySeat> Seats { get; }

    public LobbySeat Find(string key) => Seats.FirstOrDefault(seat => seat.Key == key);

    public bool IsNewerThan(LobbyState other) =>
        other == null || Epoch > other.Epoch || (Epoch == other.Epoch && Revision > other.Revision);
}
