using System;
using System.Collections.Generic;
using System.Linq;

// One player's view of the lobby. The host owns the roster. Guests send requests and show the host's latest state.
public sealed class OnlineLobby
{
    private readonly IRoomTransport transport;
    private readonly LobbyRoster roster;
    private readonly Dictionary<string, int> connections = new(StringComparer.Ordinal);
    // Players who are away and may come back, with the time their seat is given up. The next tick sets the time.
    private readonly Dictionary<string, double?> away = new(StringComparer.Ordinal);
    // Peers told to leave stay listed until their connection has closed.
    private readonly HashSet<int> removed = new();
    private readonly string localKey;
    private readonly double returnSeconds;
    private string wantedName;
    private LobbyState published;

    private OnlineLobby(IRoomTransport transport, string localKey, LobbyRoster roster, LobbyState state,
        double returnSeconds)
    {
        this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
        this.localKey = localKey;
        this.roster = roster;
        this.returnSeconds = returnSeconds;
        State = state;
        IsInContact = roster != null;
    }

    public LobbyState State { get; private set; }
    public LobbyResult LastResult { get; private set; }
    public SessionFailure Failure { get; private set; }
    public bool IsHost => roster != null;

    // A guest's first state proves that the host knows this connection. Earlier messages could get lost.
    public bool IsInContact { get; private set; }
    public LobbySeat LocalSeat => State?.Find(localKey);
    public LobbyResult CanStart => !IsHost ? LobbyResult.HostOnly
        : away.Count > 0 ? LobbyResult.PlayersNotReady : roster.CanStart;

    public event Action Changed;
    // Carries messages about the match, with the key of the sender on the host. The lobby does not read them.
    public event Action<string, byte[]> MatchMessageReceived;

    public static OnlineLobby Host(IRoomTransport transport, LobbyRules rules, string localKey, string name,
        double returnSeconds)
    {
        var roster = new LobbyRoster(rules, localKey, name);
        return new OnlineLobby(transport, localKey, roster, roster.State, returnSeconds);
    }

    public static OnlineLobby Join(IRoomTransport transport, string localKey, string name) =>
        new OnlineLobby(transport, localKey, null, null, 0) { wantedName = PlayerName.Normalize(name, null) };

    // Continues after the host was lost. The new host gives everyone else some time to come back.
    public static OnlineLobby Resume(IRoomTransport transport, LobbyRules rules, string localKey, LobbyState last,
        double returnSeconds, Guid shownMatch = default)
    {
        if (!transport.IsHost)
            return new OnlineLobby(transport, localKey, null, last, 0) { wantedName = last.Find(localKey)?.Name };

        LobbyRoster roster = LobbyRoster.Resume(rules, last, localKey, shownMatch);
        var lobby = new OnlineLobby(transport, localKey, roster, roster.State, returnSeconds);
        // A running match keeps every seat anyway. In the lobby they are only held for a while.
        if (roster.State.Phase == LobbyPhase.Open)
        {
            foreach (LobbySeat seat in roster.State.Seats)
                if (seat.Key != localKey) lobby.away.Add(seat.Key, null);
        }
        return lobby;
    }

    public void Submit(LobbyRequest request)
    {
        if (IsHost) Report(roster.Apply(localKey, request));
        else transport.Send(RoomPeer.Host, LobbyMessages.Encode(request));
    }

    public void Kick(string key)
    {
        if (!IsHost) return;

        LobbyResult result = roster.Kick(key);
        if (result == LobbyResult.Accepted) away.Remove(key);
        if (result == LobbyResult.Accepted && connections.TryGetValue(key, out int peer))
        {
            connections.Remove(key);
            Remove(peer, SessionFailure.Kicked);
        }

        Report(result);
    }

    public void Start()
    {
        if (!IsHost) return;

        LobbyResult result = CanStart;
        Report(result == LobbyResult.Accepted ? roster.Start() : result);
    }

    public void CancelStart()
    {
        if (IsHost) Report(roster.CancelStart());
    }

    // A player who leaves a running match on purpose says so, and nobody waits for them. The match itself goes on.
    public void SayGoodbye()
    {
        if (IsHost) roster.MarkAway(localKey, PlayerPresence.Left);
        else Submit(LobbyRequest.LeaveMatch());
    }

    public void SendToHost(byte[] data)
    {
        if (!IsHost) transport.Send(RoomPeer.Host, data);
    }

    public void SendToGuest(string key, byte[] data)
    {
        if (IsHost && connections.TryGetValue(key, out int peer)) transport.Send(peer, data);
    }

    public void SendToGuests(byte[] data)
    {
        if (!IsHost) return;
        foreach (int peer in connections.Values) transport.Send(peer, data);
    }

    public void Tick(double now)
    {
        if (IsHost)
        {
            SeatPeers(now);
            ReceiveRequests();
            Publish();
        }
        else ReceiveUpdates();
    }

    private void SeatPeers(double now)
    {
        removed.IntersectWith(transport.Peers.Select(peer => peer.Id));
        RoomPeer[] peers = transport.Peers.Where(peer => !removed.Contains(peer.Id)).ToArray();
        foreach (RoomPeer peer in peers)
        {
            bool isKnown = connections.TryGetValue(peer.Key, out int connected);
            if (isKnown && connected == peer.Id) continue;
            // The newest connection of a player wins.
            if (isKnown && peers.Any(other => other.Id == connected)) Remove(connected, SessionFailure.ConnectionLost);

            // A new connection starts without the match on screen.
            if (isKnown && roster.State.Phase == LobbyPhase.Playing) roster.MarkAway(peer.Key);
            else if (isKnown && roster.State.Phase != LobbyPhase.Open) roster.Drop(peer.Key);

            LobbyResult result = roster.Join(peer.Key);
            if (result is LobbyResult.Accepted or LobbyResult.Unchanged)
            {
                connections[peer.Key] = peer.Id;
                away.Remove(peer.Key);
                // A returning player already has a seat, so their arrival alone does not change the lobby.
                transport.Send(peer.Id, LobbyMessages.Encode(roster.State));
            }
            else Remove(peer.Id, ReasonFor(result));
        }

        LobbyState before = roster.State;
        foreach (LobbySeat seat in before.Seats)
            if (!seat.IsHost && peers.All(peer => peer.Key != seat.Key)) MissPlayer(seat.Key, before.Phase, now);
    }

    private void MissPlayer(string key, LobbyPhase phase, double now)
    {
        connections.Remove(key);
        if (phase == LobbyPhase.Playing)
        {
            roster.MarkAway(key);
            return;
        }

        // Leaving an open lobby frees the seat at once. While a match starts it is kept for a while.
        if (!away.ContainsKey(key))
        {
            if (phase == LobbyPhase.Open)
            {
                roster.Leave(key);
                return;
            }

            roster.Drop(key);
            away.Add(key, null);
        }

        away[key] ??= now + returnSeconds;
        if (now < away[key]) return;

        away.Remove(key);
        roster.Leave(key);
    }

    private void ReceiveRequests()
    {
        while (transport.TryReceive(out RoomMessage message))
        {
            string key = connections.FirstOrDefault(entry => entry.Value == message.Sender).Key;
            if (key == null) continue;

            if (LobbyMessages.ReadType(message.Data) == LobbyMessageType.OtherVersion)
                Remove(message.Sender, SessionFailure.IncompatibleVersion);
            else if (LobbyMessages.TryDecode(message.Data, out LobbyRequest request))
                transport.Send(message.Sender, LobbyMessages.Encode(roster.Apply(key, request)));
            else MatchMessageReceived?.Invoke(key, message.Data);
        }
    }

    private void Publish()
    {
        if (published == roster.State) return;

        published = roster.State;
        byte[] data = LobbyMessages.Encode(published);
        foreach (int peer in connections.Values) transport.Send(peer, data);
        State = published;
        Changed?.Invoke();
    }

    private void ReceiveUpdates()
    {
        bool changed = false;
        while (transport.TryReceive(out RoomMessage message))
        {
            if (LobbyMessages.ReadType(message.Data) == LobbyMessageType.OtherVersion)
                Failure = SessionFailure.IncompatibleVersion;
            else if (LobbyMessages.TryDecode(message.Data, out LobbyState state))
            {
                // The first state on a connection always counts. After two lost hosts in a row the second one can know less.
                if (IsInContact && !state.IsNewerThan(State)) continue;
                IsInContact = true;
                State = state;
                SendWantedName();
            }
            else if (LobbyMessages.TryDecode(message.Data, out LobbyResult result))
                LastResult = result;
            else
            {
                MatchMessageReceived?.Invoke(null, message.Data);
                continue;
            }

            changed = true;
        }

        if (changed) Changed?.Invoke();
    }

    // The first state proves that the host has given this player a seat, so the name cannot get lost.
    private void SendWantedName()
    {
        if (wantedName == null || LocalSeat == null) return;

        string name = wantedName;
        wantedName = null;
        if (LocalSeat.Name != name) Submit(LobbyRequest.Rename(name));
    }

    private void Remove(int peer, SessionFailure reason)
    {
        if (removed.Add(peer)) transport.Remove(peer, reason);
    }

    private void Report(LobbyResult result)
    {
        LastResult = result;
        Changed?.Invoke();
    }

    private static SessionFailure ReasonFor(LobbyResult result) => result switch
    {
        LobbyResult.Kicked => SessionFailure.Kicked,
        LobbyResult.LobbyFull => SessionFailure.RoomFull,
        LobbyResult.AlreadyStarting => SessionFailure.RoomClosed,
        _ => SessionFailure.ConnectionFailed
    };
}
