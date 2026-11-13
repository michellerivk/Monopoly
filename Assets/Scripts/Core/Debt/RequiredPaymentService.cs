using System;

public sealed class RequiredPaymentService : IRequiredPaymentService
{
    private readonly IBankruptcySettlement bankruptcy;
    private bool settling;
    public PendingDebt CurrentDebt { get; private set; }
    public event Action DebtChanged;
    public event Action<BankruptcyResult> BankruptcySettled;
    public bool CanPay => !settling && CurrentDebt != null &&
        CurrentDebt.Payment.Debtor.Money >= CurrentDebt.Payment.Amount;
    public bool CanDeclareBankruptcy => !settling && CurrentDebt != null &&
        bankruptcy.GetLiquidationValue(CurrentDebt.Payment.Debtor) < CurrentDebt.Payment.Amount;

    public RequiredPaymentService(IBankruptcySettlement bankruptcy)
    {
        this.bankruptcy = bankruptcy ?? throw new ArgumentNullException(nameof(bankruptcy));
    }

    public void Request(PaymentRequest payment, Action<PaymentResult> completed)
    {
        if (payment == null) throw new ArgumentNullException(nameof(payment));
        if (completed == null) throw new ArgumentNullException(nameof(completed));
        if (CurrentDebt != null || settling) throw new InvalidOperationException("A debt is already being resolved.");
        if (payment.Debtor.IsBankrupt || payment.Creditor?.IsBankrupt == true)
            throw new InvalidOperationException("Bankrupt players cannot make or receive required payments.");
        if (payment.Debtor.Money >= payment.Amount)
        {
            Transfer(payment);
            completed(new PaymentResult(true, payment.Amount));
            return;
        }
        CurrentDebt = new PendingDebt(payment, completed);
        DebtChanged?.Invoke();
    }

    public bool TryPayDebt()
    {
        if (!CanPay) return false;
        PendingDebt debt = CurrentDebt;
        settling = true;
        try { Transfer(debt.Payment); }
        finally { settling = false; }
        Complete(debt, new PaymentResult(true, debt.Payment.Amount));
        return true;
    }

    public bool TryDeclareBankruptcy()
    {
        if (!CanDeclareBankruptcy) return false;
        PendingDebt debt = CurrentDebt;
        BankruptcyResult result;
        settling = true;
        try
        {
            result = bankruptcy.Settle(debt.Payment);
            RecordRent(debt.Payment, result.CashPaid);
        }
        finally { settling = false; }
        Complete(debt, new PaymentResult(false, result.CashPaid));
        BankruptcySettled?.Invoke(result);
        return true;
    }

    private void Complete(PendingDebt debt, PaymentResult result)
    {
        CurrentDebt = null;
        // Restore the suspended turn before the source board/card callback continues.
        DebtChanged?.Invoke();
        debt.Complete(result);
    }

    private static void Transfer(PaymentRequest payment)
    {
        if (payment.Creditor != null) checked { _ = payment.Creditor.Money + payment.Amount; }
        if (!payment.Debtor.TrySpendMoney(payment.Amount))
            throw new InvalidOperationException("Payment funds changed during settlement.");
        payment.Creditor?.AddMoney(payment.Amount);
        RecordRent(payment, payment.Amount);
    }

    private static void RecordRent(PaymentRequest payment, int amount)
    {
        if (payment.Reason == PaymentReason.Rent)
            payment.Creditor?.MatchStatistics.RecordRentCollected(amount);
    }
}
