using System;

public sealed class DebtTurnCoordinator : IDisposable
{
    private readonly RequiredPaymentService payments;
    private readonly TurnController turns;
    private readonly LocalGameSession session;
    private readonly Action cancelTradeForDebt;
    private readonly MatchProgress progress;
    private readonly IMatchEventRecorder events;

    public DebtTurnCoordinator(RequiredPaymentService payments, TurnController turns, LocalGameSession session,
        Action cancelTradeForDebt, MatchProgress progress, IMatchEventRecorder events)
    {
        this.payments = payments;
        this.turns = turns;
        this.session = session;
        this.cancelTradeForDebt = cancelTradeForDebt;
        this.progress = progress;
        this.events = events;
        payments.DebtChangedForRules += HandleDebtChanged;
        payments.BankruptcySettledForRules += HandleBankruptcy;
        turns.LogicalPhaseChangedForRules += HandlePhaseChanged;
    }

    private void HandleDebtChanged()
    {
        if (payments.CurrentDebt != null) events.Together(() =>
        {
            turns.SuspendForDebt();
            cancelTradeForDebt();
        });
        else turns.ResumeAfterDebt();
    }

    private void HandleBankruptcy(BankruptcyResult result)
    {
        int debtor = result.Debt.Debtor.PlayerId;
        events.Together(() =>
        {
            events.Record(new PlayerEliminatedEvent(debtor));
            if (!session.IsGameOver)
            {
                progress.BankruptcyPending = true;
                TryAdvance();
            }
            events.Record(new BankruptcySettledEvent(debtor, result.Debt.Creditor?.PlayerId));
        });
    }

    private void HandlePhaseChanged(LogicalTurnPhase phase) => TryAdvance();

    private void TryAdvance()
    {
        if (!progress.BankruptcyPending || payments.CurrentDebt != null || session.IsGameOver) return;
        if (turns.LogicalPhase is not (LogicalTurnPhase.WaitingForEndTurn or LogicalTurnPhase.WaitingForRoll
            or LogicalTurnPhase.WaitingForJailChoice)) return;
        progress.BankruptcyPending = false;
        if (session.CheckForGameEnd()) return;
        turns.EndBankruptTurn();
    }

    public void Dispose()
    {
        payments.DebtChangedForRules -= HandleDebtChanged;
        payments.BankruptcySettledForRules -= HandleBankruptcy;
        turns.LogicalPhaseChangedForRules -= HandlePhaseChanged;
    }
}
