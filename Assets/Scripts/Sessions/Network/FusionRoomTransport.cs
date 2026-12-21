using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;

internal sealed class FusionRoomTransport : IRoomTransport
{
    private const int MessageId = 0x4C4F4242;

    private readonly NetworkRunner runner;
    private readonly Queue<RoomMessage> inbox = new();
    private readonly Dictionary<PlayerRef, string> keys = new();
    private readonly List<RoomPeer> peers = new();
    private int sent;

    public FusionRoomTransport(NetworkRunner runner) => this.runner = runner;

    public bool IsHost => runner.IsServer;

    public IReadOnlyList<RoomPeer> Peers
    {
        get
        {
            peers.Clear();
            if (!IsHost) return peers;

            // Unlike ActivePlayers, this leaves out players who have just left.
            foreach (PlayerRef player in runner.CommittedPlayers)
            {
                if (player == runner.LocalPlayer) continue;
                if (!keys.TryGetValue(player, out string key))
                    keys[player] = key = ConnectionSecret.Hash(runner.GetPlayerConnectionToken(player));
                if (key != null) peers.Add(new RoomPeer(player.PlayerId, key));
            }

            return peers;
        }
    }

    public static SessionFailure ReadRemoval(NetworkRunner runner)
    {
        byte[] token = runner.DisconnectInfo?.Token;
        return token is { Length: 1 } && Enum.IsDefined(typeof(SessionFailure), (int)token[0])
            ? (SessionFailure)token[0]
            : SessionFailure.None;
    }

    // Fusion gives a player's number to someone else later, so remembered keys expire with every change.
    public void PlayersChanged() => keys.Clear();

    public void Enqueue(PlayerRef sender, ReliableKey key, ReadOnlySpan<byte> data)
    {
        key.GetInts(out int message, out _, out _, out _);
        if (message != MessageId || data.Length > MessageFormat.MaximumSize) return;

        inbox.Enqueue(new RoomMessage(IsHost ? sender.PlayerId : RoomPeer.Host, data.ToArray()));
    }

    public bool TryReceive(out RoomMessage message) => inbox.TryDequeue(out message);

    public void Send(int peerId, byte[] data)
    {
        ReliableKey key = ReliableKey.FromInts(MessageId, ++sent, 0, 0);
        if (peerId == RoomPeer.Host) runner.SendReliableDataToServer(key, data);
        else if (TryFind(peerId, out PlayerRef player)) runner.SendReliableDataToPlayer(player, key, data);
    }

    public void Remove(int peerId, SessionFailure reason)
    {
        if (TryFind(peerId, out PlayerRef player)) runner.Disconnect(player, new[] { (byte)reason });
    }

    private bool TryFind(int peerId, out PlayerRef player)
    {
        foreach (PlayerRef candidate in runner.ActivePlayers)
        {
            if (candidate.PlayerId != peerId) continue;
            player = candidate;
            return true;
        }

        player = default;
        return false;
    }
}
