using System;
using System.Collections.Generic;
using System.Linq;

public sealed class PawnMovedEvent : MatchEvent
{
    public PawnMovedEvent(int playerId, IEnumerable<int> path)
    {
        PlayerId = playerId;
        Path = Array.AsReadOnly(path.ToArray());
    }

    public int PlayerId { get; }

    // Every space the pawn touches. A direct move has a single entry.
    public IReadOnlyList<int> Path { get; }
}
