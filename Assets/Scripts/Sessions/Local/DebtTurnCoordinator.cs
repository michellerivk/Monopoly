using System;

public sealed class DebtTurnCoordinator : IDisposable
{
    private readonly RequiredPaymentService payments;
    private readonly TurnController turns;
    private readonly LocalGameSession session;
    private readonly Action cancelTradeForDebt;
    private readonly MatchProgress progress;

    public DebtTurnCoordinator(RequiredPaymentService payments, TurnController turns, LocalGameSession session,
        Action cancelTradeForDebt, MatchProgress progress)
    {
        this.payments = payments;
        this.turns = turns;
        this.session = session;
        this.cancelTradeForDebt = cancelTradeForDebt;
        this.progress = progress;
        payments.DebtChangedForRules += HandleDebtChanged;
        payments.BankruptcySettledForRules += HandleBankruptcy;
        turns.LogicalPhaseChangedForRules += HandlePhaseChanged;
    }

    private void HandleDebtChanged()
    {
        if (payments.CurrentDebt != null) turns.Presentation.Run(() =>
        {
            turns.SuspendForDebt();
            cancelTradeForDebt();
        });
        else turns.ResumeAfterDebt();
    }

    private void HandleBankruptcy(BankruptcyResult result)
    {
        PawnController pawn = session.GetPawnForPlayer(result.Debt.Debtor);
        turns.Presentation.Run(() =>
        {
            turns.Presentation.Show(() =>
            {
                if (pawn != null) pawn.gameObject.SetActive(false);
            });
            if (!session.IsGameOver)
            {
                progress.BankruptcyPending = true;
                TryAdvance();
            }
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
