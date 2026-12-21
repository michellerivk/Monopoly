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
    private LobbyPhase phase;
    private Guid matchId;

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
        phase != LobbyPhase.Open ? LobbyResult.AlreadyStarting :
        seats.Count < rules.MinimumPlayers ? LobbyResult.NotEnoughPlayers :
        seats.Any(seat => !seat.IsHost && !seat.IsReady) ? LobbyResult.PlayersNotReady : LobbyResult.Accepted;

    public LobbyResult Join(string key)
    {
        if (string.IsNullOrEmpty(key)) return LobbyResult.UnknownPlayer;
        if (kicked.Contains(key)) return LobbyResult.Kicked;
        if (IndexOf(key) >= 0) return LobbyResult.Unchanged;
        if (phase != LobbyPhase.Open) return LobbyResult.AlreadyStarting;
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
        return Reopen();
    }

    // A player who loses the connection while a match starts keeps the seat, but has to get ready again.
    public LobbyResult Drop(string key)
    {
        int index = IndexOf(key);
        if (index < 0) return LobbyResult.UnknownPlayer;

        seats[index] = seats[index].WithReady(false);
        return Reopen();
    }

    // A running match goes on without a player. The seat stays theirs until it ends.
    public LobbyResult MarkAway(string key, PlayerPresence presence = PlayerPresence.Away)
    {
        int index = IndexOf(key);
        if (index < 0) return LobbyResult.UnknownPlayer;
        if (phase != LobbyPhase.Playing) return LobbyResult.Unchanged;

        LobbySeat seat = seats[index];
        // Closing the connection follows leaving on purpose and must not hide it.
        if (seat.Presence == PlayerPresence.Left) presence = PlayerPresence.Left;
        return seat.Presence == presence && seat.Step == StartStep.None
            ? LobbyResult.Unchanged
            : Replace(index, seat.WithStep(StartStep.None).WithPresence(presence));
    }

    public LobbyResult Apply(string key, LobbyRequest request)
    {
        int index = IndexOf(key);
        if (index < 0) return LobbyResult.UnknownPlayer;
        if (request.Kind == LobbyRequestKind.ConfirmStart) return Confirm(index, request.MatchId, request.Step);
        if (request.Kind == LobbyRequestKind.LeaveMatch) return MarkAway(key, PlayerPresence.Left);
        if (phase != LobbyPhase.Open) return LobbyResult.AlreadyStarting;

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

        phase = LobbyPhase.Confirming;
        matchId = Guid.NewGuid();
        return Commit();
    }

    public LobbyResult CancelStart() => phase == LobbyPhase.Open ? LobbyResult.Unchanged : Reopen();

    // Late, repeated and foreign confirmations change nothing. The last player to confirm moves everyone on.
    private LobbyResult Confirm(int index, Guid match, StartStep step)
    {
        StartStep furthest = phase switch
        {
            LobbyPhase.Confirming => StartStep.PlayersKnown,
            // A player who returns to a running match goes through the same steps alone.
            LobbyPhase.Loading or LobbyPhase.Playing => StartStep.MatchShown,
            _ => StartStep.None
        };
        if (match != matchId || step <= seats[index].Step || step > furthest) return LobbyResult.Unchanged;

        seats[index] = seats[index].WithStep(step);
        if (phase == LobbyPhase.Playing)
        {
            if (step == StartStep.MatchShown) seats[index] = seats[index].WithPresence(PlayerPresence.Connected);
        }
        else if (seats.All(seat => seat.Step >= furthest)) phase++;
        return Commit();
    }

    // Everyone returns to the lobby together.
    private LobbyResult Reopen()
    {
        phase = LobbyPhase.Open;
        matchId = Guid.Empty;
        for (int index = 0; index < seats.Count; index++) 
            seats[index] = seats[index].WithStep(StartStep.None).WithPresence(PlayerPresence.Connected);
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
        State = new LobbyState(epoch, ++revision, phase, matchId, seats);
        return LobbyResult.Accepted;
    }

    private int IndexOf(string key) => seats.FindIndex(seat => seat.Key == key);
}
