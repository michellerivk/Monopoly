using System;
using System.Collections.Generic;
using System.Linq;

public sealed class LobbyRules
{
    public LobbyRules(int minimumPlayers, int maximumPlayers, IEnumerable<string> pawnIds)
    {
        PawnIds = Array.AsReadOnly((pawnIds ?? throw new ArgumentNullException(nameof(pawnIds)))
            .Distinct(StringComparer.Ordinal).ToArray());
        MinimumPlayers = minimumPlayers;
        // Every player needs a pawn of their own.
        Capacity = Math.Min(maximumPlayers, PawnIds.Count);
        if (minimumPlayers < 2 || Capacity < minimumPlayers)
            throw new ArgumentException("The lobby needs at least two players and a unique pawn for each of them.");
    }

    public int MinimumPlayers { get; }
    public int Capacity { get; }
    public IReadOnlyList<string> PawnIds { get; }
}
