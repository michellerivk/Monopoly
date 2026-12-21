using System.Collections.Generic;
using System.Linq;

namespace Monopoly.Tests
{
    // An in-memory room. Messages arrive when the receiver next ticks.
    internal sealed class SimulatedRoom
    {
        private readonly Dictionary<int, SimulatedTransport> guests = new();
        private int nextId = 1;

        public SimulatedRoom() => Host = new SimulatedTransport(this, RoomPeer.Host, "host");

        public SimulatedTransport Host { get; private set; }
        public IReadOnlyList<RoomPeer> Peers => guests.Select(guest => new RoomPeer(guest.Key, guest.Value.Key)).ToArray();

        public SimulatedTransport Connect(string key)
        {
            var guest = new SimulatedTransport(this, ++nextId, key);
            guests.Add(guest.Id, guest);
            return guest;
        }

        public void Disconnect(SimulatedTransport guest) => guests.Remove(guest.Id);

        // Mirrors a host migration: one guest becomes the host of the same room and the others reconnect later.
        public SimulatedTransport Migrate(string newHostKey)
        {
            guests.Clear();
            Host = new SimulatedTransport(this, RoomPeer.Host, newHostKey);
            return Host;
        }

        public void Deliver(int from, int to, byte[] data)
        {
            if (to == RoomPeer.Host) Host.Enqueue(new RoomMessage(from, data));
            else if (guests.TryGetValue(to, out SimulatedTransport guest)) guest.Enqueue(new RoomMessage(from, data));
        }

        public void Remove(int peer, SessionFailure reason)
        {
            if (!guests.TryGetValue(peer, out SimulatedTransport guest)) return;
            guest.RemovedBecause = reason;
            guests.Remove(peer);
        }
    }
}
