using System;

public sealed class TurnStateMachine
{
    private readonly IDoublesRule doublesRule;
    private readonly int maximumJailTurns;
    private DoublesRollOutcome doublesOutcome;
    private LogicalTurnPhase phaseBeforeDebt;
    private LogicalTurnPhase phaseBeforeTrade;

    public TurnStateMachine(IDoublesRule doublesRule, int maximumJailTurns)
    {
        this.doublesRule = doublesRule ?? throw new ArgumentNullException(nameof(doublesRule));
        if (maximumJailTurns < 1) throw new ArgumentOutOfRangeException(nameof(maximumJailTurns));
        this.maximumJailTurns = maximumJailTurns;
    }

    public LogicalTurnPhase Phase { get; private set; }
    public DiceRoll CurrentRoll { get; private set; }
    public event Action<LogicalTurnPhase> PhaseChanged;

    public TurnSnapshot Capture(Guid decisionId, string resolvedSpaceId) =>
        new(Phase, phaseBeforeDebt, phaseBeforeTrade, decisionId, resolvedSpaceId,
            CurrentRoll.DieA > 0 ? CurrentRoll : null, doublesRule.ConsecutiveDoubles, doublesOutcome);

    public void Restore(TurnSnapshot snapshot)
    {
        doublesRule.RestoreCounter(snapshot.ConsecutiveDoubles);
        CurrentRoll = snapshot.Roll.GetValueOrDefault();
        doublesOutcome = snapshot.DoublesOutcome;
        phaseBeforeDebt = snapshot.PhaseBeforeDebt;
        phaseBeforeTrade = snapshot.PhaseBeforeTrade;
        Phase = snapshot.Phase;
    }

    public void BeginTurn(bool isBankrupt, bool isInJail)
    {
        if (Phase != LogicalTurnPhase.Idle)
            throw new InvalidOperationException("A new turn cannot begin while another turn is running.");
        if (isBankrupt)
            throw new InvalidOperationException("A bankrupt player cannot begin a turn.");

        doublesRule.BeginTurn();
        doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
        CurrentRoll = default;
        ChangePhase(isInJail ? LogicalTurnPhase.WaitingForJailChoice : LogicalTurnPhase.WaitingForRoll);
    }

    public bool CanRoll(bool isInJail, bool isBankrupt) =>
        !isBankrupt && Phase == (isInJail ? LogicalTurnPhase.WaitingForJailChoice : LogicalTurnPhase.WaitingForRoll);

    public bool TryAcceptRoll(DiceRoll roll, bool isInJail, bool isBankrupt, int jailTurns, out TurnRollAction action)
    {
        action = default;
        if (!CanRoll(isInJail, isBankrupt)) return false;
        if (roll.DieA < 1 || roll.DieB < 1) throw new ArgumentOutOfRangeException(nameof(roll));

        CurrentRoll = roll;
        if (isInJail)
        {
            doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
            action = EvaluateJailRoll(roll, jailTurns);
        }
        else
        {
            doublesOutcome = doublesRule.Evaluate(roll);
            action = doublesOutcome == DoublesRollOutcome.GoDirectlyToJail
                ? TurnRollAction.GoDirectlyToJail
                : TurnRollAction.Advance;
        }

        ChangePhase(LogicalTurnPhase.ResolvingLanding);
        return true;
    }

    public bool CompleteLanding(bool isInJail, bool isBankrupt)
    {
        if (Phase != LogicalTurnPhase.ResolvingLanding) return false;

        bool extraRoll = doublesOutcome == DoublesRollOutcome.ExtraRollAfterResolution && !isInJail && !isBankrupt;
        doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
        ChangePhase(extraRoll ? LogicalTurnPhase.WaitingForRoll : LogicalTurnPhase.WaitingForEndTurn);
        return true;
    }

    public bool CompleteJailChoice()
    {
        if (Phase != LogicalTurnPhase.WaitingForJailChoice) return false;
        ChangePhase(LogicalTurnPhase.WaitingForRoll);
        return true;
    }

    public bool TryBeginTrade(bool isBankrupt, bool hasDebt)
    {
        if (isBankrupt || hasDebt ||
            Phase is not (LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForEndTurn)) return false;

        phaseBeforeTrade = Phase;
        ChangePhase(LogicalTurnPhase.Trading);
        return true;
    }

    public void EndTrade()
    {
        if (Phase == LogicalTurnPhase.Trading) ChangePhase(phaseBeforeTrade);
        else if (Phase == LogicalTurnPhase.ResolvingDebt && phaseBeforeDebt == LogicalTurnPhase.Trading)
            phaseBeforeDebt = phaseBeforeTrade;
    }

    public void SuspendForDebt()
    {
        if (Phase is LogicalTurnPhase.ResolvingDebt or LogicalTurnPhase.GameOver) return;
        phaseBeforeDebt = Phase;
        ChangePhase(LogicalTurnPhase.ResolvingDebt);
    }

    public void ResumeAfterDebt()
    {
        if (Phase == LogicalTurnPhase.ResolvingDebt) ChangePhase(phaseBeforeDebt);
    }

    public bool EndTurn()
    {
        if (Phase != LogicalTurnPhase.WaitingForEndTurn) return false;
        ChangePhase(LogicalTurnPhase.Idle);
        return true;
    }

    public void FinishGame() => ChangePhase(LogicalTurnPhase.GameOver);

    private TurnRollAction EvaluateJailRoll(DiceRoll roll, int jailTurns)
    {
        if (roll.DieA == roll.DieB) return TurnRollAction.LeaveJailAndAdvance;
        return jailTurns < maximumJailTurns - 1 ? TurnRollAction.StayInJail : TurnRollAction.RequestJailFine;
    }

    private void ChangePhase(LogicalTurnPhase phase)
    {
        if (Phase == phase) return;
        Phase = phase;
        PhaseChanged?.Invoke(phase);
    }
}
