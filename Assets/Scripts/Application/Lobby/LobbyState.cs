using System;
using System.Collections.Generic;
using System.Linq;

public sealed class LobbyState
{
    public LobbyState(int epoch, int revision, LobbyPhase phase, Guid matchId, IEnumerable<LobbySeat> seats)
    {
        Epoch = epoch;
        Revision = revision;
        Phase = phase;
        MatchId = matchId;
        Seats = Array.AsReadOnly(seats.ToArray());
    }

    // The epoch rises with every new host, the revision with every change.
    public int Epoch { get; }
    public int Revision { get; }
    public LobbyPhase Phase { get; }

    // Empty while the lobby is open.
    public Guid MatchId { get; }
    public IReadOnlyList<LobbySeat> Seats { get; }

    public bool IsStarting => Phase is LobbyPhase.Confirming or LobbyPhase.Loading;

    public bool HasEveryone(StartStep step) => Seats.All(seat => seat.Step >= step);

    public LobbySeat Find(string key) => Seats.FirstOrDefault(seat => seat.Key == key);

    public bool IsNewerThan(LobbyState other) =>
        other == null || Epoch > other.Epoch || (Epoch == other.Epoch && Revision > other.Revision);
}
