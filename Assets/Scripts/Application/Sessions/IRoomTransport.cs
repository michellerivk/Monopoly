using System.Collections.Generic;

// The session logic reads from this once per frame, so it never runs inside a network callback.
public interface IRoomTransport
{
    bool IsHost { get; }

    // The host sees every connected guest. Guests see nobody.
    IReadOnlyList<RoomPeer> Peers { get; }

    bool TryReceive(out RoomMessage message);
    void Send(int peerId, byte[] data);
    void Remove(int peerId, SessionFailure reason);
}
