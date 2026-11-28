using System;

public sealed class TurnSnapshot
{
    public TurnSnapshot(
        LogicalTurnPhase phase, LogicalTurnPhase phaseBeforeDebt, LogicalTurnPhase phaseBeforeTrade,
        Guid decisionId, string resolvedSpaceId, DiceRoll? roll, int consecutiveDoubles,
        DoublesRollOutcome doublesOutcome)
    {
        Phase = phase;
        PhaseBeforeDebt = phaseBeforeDebt;
        PhaseBeforeTrade = phaseBeforeTrade;
        DecisionId = decisionId;
        ResolvedSpaceId = resolvedSpaceId;
        Roll = roll;
        ConsecutiveDoubles = consecutiveDoubles;
        DoublesOutcome = doublesOutcome;
    }

    public LogicalTurnPhase Phase { get; }
    public LogicalTurnPhase PhaseBeforeDebt { get; }
    public LogicalTurnPhase PhaseBeforeTrade { get; }
    public Guid DecisionId { get; }
    public string ResolvedSpaceId { get; }
    public DiceRoll? Roll { get; }
    public int ConsecutiveDoubles { get; }
    public DoublesRollOutcome DoublesOutcome { get; }
}
