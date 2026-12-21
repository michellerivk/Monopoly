using System;
using System.Collections.Generic;

namespace Monopoly.Tests
{
    // Remembers the moves a guest wants to send. By default it belongs to a guest in the first seat.
    internal sealed class RecordingMatchLink : IMatchLink
    {
        private readonly List<GameCommand> sent = new();

        public bool IsHost { get; set; }
        public int LocalSeat { get; set; }
        public IReadOnlyList<GameCommand> Sent => sent;
        public int? AwaySeat { get; set; }

        public bool IsAway(int seat) => seat == AwaySeat;

        public void Send(GameCommand move, Action<GameCommandResult> completed) => sent.Add(move);
    }
}
