using System;
using System.Collections.Generic;
using System.Linq;

// One player's view of the lobby. The host owns the roster. Guests send requests and show the host's latest state.
public sealed class OnlineLobby
{
    private readonly IRoomTransport transport;
    private readonly LobbyRoster roster;
    private readonly Dictionary<string, int> connections = new(StringComparer.Ordinal);
    private readonly HashSet<string> returning = new(StringComparer.Ordinal);
    // Peers told to leave stay listed until their connection has closed.
    private readonly HashSet<int> removed = new();
    private readonly string localKey;
    private readonly double returnSeconds;
    private double? returnDeadline;
    private string wantedName;
    private LobbyState published;

    private OnlineLobby(IRoomTransport transport, string localKey, LobbyRoster roster, LobbyState state,
        double returnSeconds = 0)
    {
        this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
        this.localKey = localKey;
        this.roster = roster;
        this.returnSeconds = returnSeconds;
        State = state;
    }

    public LobbyState State { get; private set; }
    public LobbyResult LastResult { get; private set; }
    public SessionFailure Failure { get; private set; }
    public bool IsHost => roster != null;
    public LobbySeat LocalSeat => State?.Find(localKey);
    public LobbyResult CanStart => roster?.CanStart ?? LobbyResult.HostOnly;

    public event Action Changed;

    public static OnlineLobby Host(IRoomTransport transport, LobbyRules rules, string localKey, string name)
    {
        var roster = new LobbyRoster(rules, localKey, name);
        return new OnlineLobby(transport, localKey, roster, roster.State);
    }

    public static OnlineLobby Join(IRoomTransport transport, string localKey, string name) =>
        new OnlineLobby(transport, localKey, null, null) { wantedName = PlayerName.Normalize(name, null) };

    // Continues after the host was lost. The new host gives everyone else some time to come back.
    public static OnlineLobby Resume(IRoomTransport transport, LobbyRules rules, string localKey, LobbyState last,
        double returnSeconds)
    {
        if (!transport.IsHost)
            return new OnlineLobby(transport, localKey, null, last) { wantedName = last.Find(localKey)?.Name };

        LobbyRoster roster = LobbyRoster.Resume(rules, last, localKey);
        var lobby = new OnlineLobby(transport, localKey, roster, roster.State, returnSeconds);
        lobby.returning.UnionWith(roster.State.Seats.Select(seat => seat.Key).Where(key => key != localKey));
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
        if (result == LobbyResult.Accepted && connections.TryGetValue(key, out int peer))
        {
            connections.Remove(key);
            Remove(peer, SessionFailure.Kicked);
        }

        Report(result);
    }

    public void Start()
    {
        if (IsHost) Report(roster.Start());
    }

    public void CancelStart()
    {
        if (IsHost) Report(roster.CancelStart());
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
        returnDeadline ??= now + returnSeconds;
        removed.IntersectWith(transport.Peers.Select(peer => peer.Id));
        RoomPeer[] peers = transport.Peers.Where(peer => !removed.Contains(peer.Id)).ToArray();
        foreach (RoomPeer peer in peers)
        {
            bool isKnown = connections.TryGetValue(peer.Key, out int connected);
            if (isKnown && connected == peer.Id) continue;
            // The newest connection of a player wins.
            if (isKnown && peers.Any(other => other.Id == connected)) Remove(connected, SessionFailure.ConnectionLost);

            LobbyResult result = roster.Join(peer.Key);
            if (result is LobbyResult.Accepted or LobbyResult.Unchanged)
            {
                connections[peer.Key] = peer.Id;
                returning.Remove(peer.Key);
                // A returning player already has a seat, so their arrival alone does not change the lobby.
                transport.Send(peer.Id, LobbyMessages.Encode(roster.State));
            }
            else Remove(peer.Id, ReasonFor(result));
        }

        if (now >= returnDeadline) returning.Clear();
        foreach (LobbySeat seat in roster.State.Seats)
        {
            if (seat.IsHost || returning.Contains(seat.Key) || peers.Any(peer => peer.Key == seat.Key)) continue;
            connections.Remove(seat.Key);
            roster.Leave(seat.Key);
        }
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
                if (!state.IsNewerThan(State)) continue;
                State = state;
                SendWantedName();
            }
            else if (LobbyMessages.TryDecode(message.Data, out LobbyResult result))
                LastResult = result;
            else continue;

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
