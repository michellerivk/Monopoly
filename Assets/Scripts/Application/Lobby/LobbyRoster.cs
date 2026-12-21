using System;
using System.Collections.Generic;
using System.Linq;

// The host's authority over the lobby. Calls run one at a time, so a pawn can never be given out twice.
public sealed class LobbyRoster
{
    private readonly LobbyRules rules;
    private readonly List<LobbySeat> seats = new();
    private readonly HashSet<string> kicked = new(StringComparer.Ordinal);
    private readonly int epoch;
    private int revision;
    private bool isStarting;

    public LobbyRoster(LobbyRules rules, string hostKey, string hostName)
    {
        this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
        epoch = 1;
        seats.Add(new LobbySeat(hostKey, PlayerName.Normalize(hostName, "Host"), rules.PawnIds[0], false, true));
        Commit();
    }

    private LobbyRoster(LobbyRules rules, LobbyState last, string newHostKey)
    {
        this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
        epoch = last.Epoch + 1;
        revision = last.Revision;
        seats.AddRange(last.Seats.Where(seat => !seat.IsHost || seat.Key == newHostKey)
            .Select(seat => seat.WithHost(seat.Key == newHostKey)));
        if (seats.All(seat => !seat.IsHost))
            throw new ArgumentException("The new host has no seat in this lobby.", nameof(newHostKey));
        Commit();
    }

    public LobbyState State { get; private set; }

    // Continues a lobby after its host was lost. Ready flags stay and a pending start is dropped.
    public static LobbyRoster Resume(LobbyRules rules, LobbyState last, string newHostKey) =>
        new(rules, last, newHostKey);

    public LobbyResult CanStart =>
        isStarting ? LobbyResult.AlreadyStarting :
        seats.Count < rules.MinimumPlayers ? LobbyResult.NotEnoughPlayers :
        seats.Any(seat => !seat.IsHost && !seat.IsReady) ? LobbyResult.PlayersNotReady : LobbyResult.Accepted;

    public LobbyResult Join(string key)
    {
        if (string.IsNullOrEmpty(key)) return LobbyResult.UnknownPlayer;
        if (kicked.Contains(key)) return LobbyResult.Kicked;
        if (IndexOf(key) >= 0) return LobbyResult.Unchanged;
        if (isStarting) return LobbyResult.AlreadyStarting;
        if (seats.Count >= rules.Capacity) return LobbyResult.LobbyFull;

        string pawn = rules.PawnIds.First(id => seats.All(seat => seat.PawnId != id));
        seats.Add(new LobbySeat(key, $"Player {seats.Count + 1}", pawn, false, false));
        return Commit();
    }

    public LobbyResult Leave(string key)
    {
        int index = IndexOf(key);
        if (index < 0) return LobbyResult.UnknownPlayer;

        seats.RemoveAt(index);
        isStarting = false;
        return Commit();
    }

    public LobbyResult Apply(string key, LobbyRequest request)
    {
        int index = IndexOf(key);
        if (index < 0) return LobbyResult.UnknownPlayer;
        if (isStarting) return LobbyResult.AlreadyStarting;

        return request.Kind switch
        {
            LobbyRequestKind.Rename => Rename(index, request.Value),
            LobbyRequestKind.ChoosePawn => ChoosePawn(index, request.Value),
            LobbyRequestKind.SetReady => SetReady(index, request.IsReady),
            _ => LobbyResult.Unchanged
        };
    }

    public LobbyResult Kick(string key)
    {
        int index = IndexOf(key);
        if (index < 0) return LobbyResult.UnknownPlayer;
        if (seats[index].IsHost) return LobbyResult.HostOnly;

        kicked.Add(key);
        return Leave(key);
    }

    public LobbyResult Start()
    {
        LobbyResult result = CanStart;
        if (result != LobbyResult.Accepted) return result;

        isStarting = true;
        return Commit();
    }

    public LobbyResult CancelStart()
    {
        if (!isStarting) return LobbyResult.Unchanged;

        isStarting = false;
        return Commit();
    }

    private LobbyResult Rename(int index, string value)
    {
        string name = PlayerName.Normalize(value, null);
        if (name == null) return LobbyResult.InvalidName;
        return name == seats[index].Name ? LobbyResult.Unchanged : Replace(index, seats[index].WithName(name));
    }

    private LobbyResult ChoosePawn(int index, string pawnId)
    {
        if (seats[index].PawnId == pawnId) return LobbyResult.Unchanged;
        if (!rules.PawnIds.Contains(pawnId) || seats.Any(seat => seat.PawnId == pawnId)) return LobbyResult.PawnUnavailable;
        return Replace(index, seats[index].WithPawn(pawnId));
    }

    private LobbyResult SetReady(int index, bool isReady) =>
        // The host shows readiness by starting the game.
        seats[index].IsHost || seats[index].IsReady == isReady
            ? LobbyResult.Unchanged
            : Replace(index, seats[index].WithReady(isReady));

    private LobbyResult Replace(int index, LobbySeat seat)
    {
        seats[index] = seat;
        return Commit();
    }

    private LobbyResult Commit()
    {
        State = new LobbyState(epoch, ++revision, isStarting, seats);
        return LobbyResult.Accepted;
    }

    private int IndexOf(string key) => seats.FindIndex(seat => seat.Key == key);
}
