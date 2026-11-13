using System;

public sealed class DebtTurnCoordinator : IDisposable
{
    private readonly RequiredPaymentService payments;
    private readonly TurnController turns;
    private readonly LocalGameSession session;
    private bool bankruptcyPending;

    public DebtTurnCoordinator(RequiredPaymentService payments, TurnController turns, LocalGameSession session)
    {
        this.payments = payments;
        this.turns = turns;
        this.session = session;
        payments.DebtChanged += HandleDebtChanged;
        payments.BankruptcySettled += HandleBankruptcy;
        turns.OnPhaseChanged += HandlePhaseChanged;
    }

    private void HandleDebtChanged()
    {
        if (payments.CurrentDebt != null) turns.SuspendForDebt();
        else turns.ResumeAfterDebt();
    }

    private void HandleBankruptcy(BankruptcyResult result)
    {
        session.GetPawnForPlayer(result.Debt.Debtor).gameObject.SetActive(false);
        bankruptcyPending = true;
        TryAdvance();
    }

    private void HandlePhaseChanged(TurnPhase phase) => TryAdvance();

    private void TryAdvance()
    {
        if (!bankruptcyPending || payments.CurrentDebt != null || session.IsGameOver) return;
        if (turns.Phase != TurnPhase.WaitingForEndTurn && turns.Phase != TurnPhase.WaitingForRoll &&
            turns.Phase != TurnPhase.WaitingForJailChoice) return;
        bankruptcyPending = false;
        if (session.CheckForGameEnd()) return;
        if (turns.ActivePlayer?.IsBankrupt == true && turns.Phase == TurnPhase.WaitingForEndTurn)
            turns.EndTurn();
    }

    public void Dispose()
    {
        payments.DebtChanged -= HandleDebtChanged;
        payments.BankruptcySettled -= HandleBankruptcy;
        turns.OnPhaseChanged -= HandlePhaseChanged;
    }
}
