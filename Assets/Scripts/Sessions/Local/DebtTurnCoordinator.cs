using System;

public sealed class DebtTurnCoordinator : IDisposable
{
    private readonly RequiredPaymentService payments;
    private readonly TurnController turns;
    private readonly LocalGameSession session;
    private readonly Action cancelTradeForDebt;
    private bool bankruptcyPending;

    public DebtTurnCoordinator(RequiredPaymentService payments, TurnController turns, LocalGameSession session,
        Action cancelTradeForDebt)
    {
        this.payments = payments;
        this.turns = turns;
        this.session = session;
        this.cancelTradeForDebt = cancelTradeForDebt;
        payments.DebtChanged += HandleDebtChanged;
        payments.BankruptcySettled += HandleBankruptcy;
        turns.LogicalPhaseChanged += HandlePhaseChanged;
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
            bankruptcyPending = true;
            TryAdvance();
        });
    }

    private void HandlePhaseChanged(LogicalTurnPhase phase) => TryAdvance();

    private void TryAdvance()
    {
        if (!bankruptcyPending || payments.CurrentDebt != null || session.IsGameOver) return;
        if (turns.LogicalPhase is not (LogicalTurnPhase.WaitingForEndTurn or LogicalTurnPhase.WaitingForRoll
            or LogicalTurnPhase.WaitingForJailChoice)) return;
        bankruptcyPending = false;
        if (session.CheckForGameEnd()) return;
        turns.EndBankruptTurn();
    }

    public void Dispose()
    {
        payments.DebtChanged -= HandleDebtChanged;
        payments.BankruptcySettled -= HandleBankruptcy;
        turns.LogicalPhaseChanged -= HandlePhaseChanged;
    }
}
