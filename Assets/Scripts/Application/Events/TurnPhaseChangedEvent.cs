using System;

public sealed class TurnPhaseChangedEvent : MatchEvent
{
    public TurnPhaseChangedEvent(TurnPhase phase, int? playerId = null, Guid decisionId = default)
    {
        Phase = phase;
        PlayerId = playerId;
        DecisionId = decisionId;
    }

    public TurnPhase Phase { get; }
    public int? PlayerId { get; }

    // Set only while a player has to act.
    public Guid DecisionId { get; }
}
