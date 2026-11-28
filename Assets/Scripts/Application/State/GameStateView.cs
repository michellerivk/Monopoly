using System;
using System.Collections.Generic;
using System.Linq;

public sealed class GameStateView
{
    public GameStateView(
        long revision, LogicalTurnPhase phase, int activeSeatId, bool isGameOver, int? winnerId,
        IEnumerable<PlayerSnapshot> players, IEnumerable<PropertySnapshot> properties, Guid? decisionId)
    {
        Revision = revision;
        Phase = phase;
        ActiveSeatId = activeSeatId;
        IsGameOver = isGameOver;
        WinnerId = winnerId;
        Players = Array.AsReadOnly(players.ToArray());
        Properties = Array.AsReadOnly(properties.ToArray());
        DecisionId = decisionId;
    }

    public long Revision { get; }
    public LogicalTurnPhase Phase { get; }
    public int ActiveSeatId { get; }
    public bool IsGameOver { get; }
    public int? WinnerId { get; }
    public IReadOnlyList<PlayerSnapshot> Players { get; }
    public IReadOnlyList<PropertySnapshot> Properties { get; }
    public Guid? DecisionId { get; }
}
