using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Fusion.Sockets;

internal sealed class FusionRoomRoster
{
    private const int MessageId = 0x524F5354;

    private readonly NetworkRunner runner;
    private readonly string hostName;
    private readonly int capacity;
    private readonly List<PlayerRef> guests = new();
    private readonly List<PlayerRef> publishedGuests = new();
    private bool hasPublished;
    private int revision;

    public FusionRoomRoster(NetworkRunner runner, string playerName, int capacity)
    {
        this.runner = runner;
        this.capacity = capacity;
        hostName = RoomPlayerNames.Normalize(playerName, "Host");
    }

    public IReadOnlyList<string> PlayerNames { get; private set; } = Array.Empty<string>();

    public bool RefreshHost()
    {
        PlayerRef host = runner.LocalPlayer;
        guests.Clear();
        foreach (PlayerRef player in runner.CommittedPlayers)
            if (player != host) guests.Add(player);

        guests.Sort(static (left, right) => left.PlayerId.CompareTo(right.PlayerId));
        if (hasPublished && guests.SequenceEqual(publishedGuests)) return false;

        hasPublished = true;
        publishedGuests.Clear();
        publishedGuests.AddRange(guests);
        var names = new string[guests.Count + 1];
        names[0] = hostName;

        for (int index = 0; index < guests.Count; index++)
            names[index + 1] = RoomPlayerNames.DecodeToken(runner.GetPlayerConnectionToken(guests[index]),
                $"Player {index + 2}");

        PlayerNames = Array.AsReadOnly(names);
        if (guests.Count == 0) return true;

        byte[] data = RoomPlayerNames.EncodeRoster(names);
        revision++;
        foreach (PlayerRef guest in guests)
        {
            ReliableKey key = ReliableKey.FromInts(MessageId, revision, guest.PlayerId, 0);
            runner.SendReliableDataToPlayer(guest, key, data);
        }

        return true;
    }

    public bool Receive(ReliableKey key, ReadOnlySpan<byte> data)
    {
        key.GetInts(out int message, out int incomingRevision, out _, out _);
        if (message != MessageId || incomingRevision <= revision ||
            !RoomPlayerNames.TryDecodeRoster(data, capacity, out string[] names))
            return false;

        revision = incomingRevision;
        PlayerNames = Array.AsReadOnly(names);
        return true;
    }
}
