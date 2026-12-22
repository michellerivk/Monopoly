using System;
using System.Collections.Generic;

namespace Monopoly.Tests
{
    internal sealed class SimulatedTransport : IRoomTransport
    {
        private readonly SimulatedRoom room;
        private readonly Queue<RoomMessage> inbox = new();

        public SimulatedTransport(SimulatedRoom room, int id, string key)
        {
            this.room = room;
            Id = id;
            Key = key;
        }

        public int Id { get; }
        public string Key { get; }
        public SessionFailure RemovedBecause { get; set; }
        public bool IsHost => Id == RoomPeer.Host;
        public IReadOnlyList<RoomPeer> Peers => IsHost ? room.Peers : Array.Empty<RoomPeer>();

        public void Enqueue(RoomMessage message) => inbox.Enqueue(message);
        public bool TryReceive(out RoomMessage message) => inbox.TryDequeue(out message);
        public void Send(int peerId, byte[] data) => room.Deliver(Id, peerId, data);
        public void Remove(int peerId, SessionFailure reason) => room.Remove(peerId, reason);
    }
}
