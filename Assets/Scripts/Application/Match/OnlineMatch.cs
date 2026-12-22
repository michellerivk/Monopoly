using System;
using System.Collections.Generic;

// Shares one match between everyone in the room. Guests ask for moves, the host decides and shares the new state.
public sealed class OnlineMatch : IMatchLink
{
    private const long NothingShown = -1;

    private readonly OnlineLobby lobby;
    private readonly Queue<(string Player, GameCommand Move)> requests = new();
    private readonly Queue<SharedMatchState> states = new();
    private Guid matchId;
    private long shownRevision = NothingShown;
    private Guid sentMove;
    private Action<GameCommandResult> completeMove;
    private MoveAnswer answer;

    // The board stays open when the host is lost, so a new connection has to know what it shows.
    public OnlineMatch(OnlineLobby lobby, Guid shownMatch = default)
    {
        this.lobby = lobby ?? throw new ArgumentNullException(nameof(lobby));
        ShownMatch = shownMatch;
        lobby.MatchMessageReceived += Receive;
        // A board that is already open asks for its seat at once, before the first Tick.
        FollowTheLobby();
    }

    public bool IsHost => lobby.IsHost;
    // Fixed when the match begins, because the lobby can change while the match is being closed.
    public int LocalSeat { get; private set; } = -1;
    public bool IsAway(int seat) => seat >= 0 && lobby.State != null && seat < lobby.State.Seats.Count &&
        lobby.State.Seats[seat].Presence != PlayerPresence.Connected;

    // Whether this host has sent a state that is on screen now.
    public bool IsShown => shownRevision != NothingShown;

    // The match on this board, whichever host it came from.
    public Guid ShownMatch { get; private set; }

    public void Tick(IMatchScene scene)
    {
        FollowTheLobby();
        if (matchId == Guid.Empty || scene?.IsReady(matchId) != true) return;

        if (IsHost)
        {
            ShownMatch = matchId;
            DecideMoves(scene);
        }
        else
        {
            ShowStates(scene);
            CompleteMove();
        }
    }

    // Everyone receives the whole state, so a missed message is repaired by the next one.
    public void Share(SharedMatchState state)
    {
        if (IsHost) lobby.SendToGuests(MatchMessages.Encode(lobby.State.MatchId, state));
    }

    // For a player who returns to a running match.
    public void ShareWith(string player, SharedMatchState state) =>
        lobby.SendToGuest(player, MatchMessages.Encode(lobby.State.MatchId, state));

    public void Send(GameCommand move, Action<GameCommandResult> completed)
    {
        // One move at a time. The next one needs the state that follows from this one.
        if (IsHost || !IsShown || sentMove != Guid.Empty)
        {
            completed?.Invoke(new GameCommandResult(GameCommandStatus.Busy, shownRevision));
            return;
        }

        sentMove = move.CommandId;
        completeMove = completed;
        answer = null;
        lobby.SendToHost(MatchMessages.Encode(matchId, move));
    }

    private void FollowTheLobby()
    {
        Guid current = lobby.State?.MatchId ?? Guid.Empty;
        if (current == matchId) return;

        matchId = current;
        if (matchId != Guid.Empty) LocalSeat = SeatOf(lobby.LocalSeat?.Key);
        shownRevision = NothingShown;
        requests.Clear();
        states.Clear();
        sentMove = Guid.Empty;
        completeMove = null;
        answer = null;
    }

    private void Receive(string player, byte[] data)
    {
        if (IsHost)
        {
            if (MatchMessages.TryDecode(data, out Guid match, out GameCommand move) && match == lobby.State.MatchId)
                requests.Enqueue((player, move));
        }
        else if (MatchMessages.TryDecode(data, out Guid match, out SharedMatchState state))
        {
            if (match == matchId) states.Enqueue(state);
        }
        else if (MatchMessages.TryDecode(data, out MoveAnswer received) && received.CommandId == sentMove) answer = received;
    }

    // The seat comes from the connection, never from the message.
    private void DecideMoves(IMatchScene scene)
    {
        while (requests.TryDequeue(out var request))
        {
            int seat = SeatOf(request.Player);
            if (seat < 0) continue;

            GameCommandResult result = scene.Execute(seat, request.Move);
            lobby.SendToGuest(request.Player, MatchMessages.Encode(new MoveAnswer(request.Move.CommandId, result)));
        }
    }

    // Repeated and late states are skipped. The scene plays the next one and jumps over a gap.
    private void ShowStates(IMatchScene scene)
    {
        while (states.TryDequeue(out SharedMatchState state))
        {
            if (state.Revision <= shownRevision || !scene.TryShow(state)) continue;

            shownRevision = state.Revision;
            ShownMatch = matchId;
        }
    }

    // The answer can arrive before the state it belongs to.
    private void CompleteMove()
    {
        if (answer == null || (answer.Result.IsAccepted && answer.Result.Revision > shownRevision)) return;

        GameCommandResult result = answer.Result;
        Action<GameCommandResult> completed = completeMove;
        sentMove = Guid.Empty;
        completeMove = null;
        answer = null;
        completed?.Invoke(result);
    }

    private int SeatOf(string player)
    {
        LobbyState state = lobby.State;
        for (int seat = 0; state != null && player != null && seat < state.Seats.Count; seat++)
            if (state.Seats[seat].Key == player) return seat;
        return -1;
    }
}
