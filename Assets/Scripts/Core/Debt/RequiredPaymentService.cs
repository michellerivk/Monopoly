using System;

public sealed class RequiredPaymentService : IRequiredPaymentService, IRequiredPaymentReader
{
    private readonly IBankruptcySettlement bankruptcy;
    private bool settling;
    private Action<PaymentResult> transientObserver;
    public PendingDebt CurrentDebt { get; private set; }
    public event Action DebtChanged;
    public event Action<BankruptcyResult> BankruptcySettled;
    public event Action<PendingDebt, PaymentResult> PaymentResolved;
    internal event Action DebtChangedForRules;
    internal event Action<BankruptcyResult> BankruptcySettledForRules;
    internal event Action<PendingDebt, PaymentResult> PaymentResolvedForRules;
    internal IMatchNotifications Notifications { get; set; }
    internal Action<PaymentResult> TransientObserver => transientObserver;
    internal bool HasTransientObserver => transientObserver != null;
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
        if (completed == null) throw new ArgumentNullException(nameof(completed));
        Request(payment, new PaymentContinuation(PaymentContinuationKind.None, Guid.Empty), completed);
    }

    public void Request(PaymentRequest payment, PaymentContinuation continuation)
    {
        if (continuation == null) throw new ArgumentNullException(nameof(continuation));
        Request(payment, continuation, null);
    }

    private void Request(PaymentRequest payment, PaymentContinuation continuation, Action<PaymentResult> observer)
    {
        if (payment == null) throw new ArgumentNullException(nameof(payment));
        if (CurrentDebt != null || settling) throw new InvalidOperationException("A debt is already being resolved.");
        if (payment.Debtor.IsBankrupt || payment.Creditor?.IsBankrupt == true)
            throw new InvalidOperationException("Bankrupt players cannot make or receive required payments.");
        PendingDebt debt = new(payment, continuation, Guid.NewGuid());
        if (payment.Debtor.Money >= payment.Amount)
        {
            Transfer(payment);
            PublishResolution(debt, new PaymentResult(true, payment.Amount), observer);
            return;
        }
        CurrentDebt = debt;
        transientObserver = observer;
        PublishDebtChanged();
    }

    internal void Restore(PendingDebt debt, Action<PaymentResult> observer = null)
    {
        CurrentDebt = debt;
        transientObserver = observer;
    }

    internal void AnnounceRestored() => Notifications.Notify(DebtChanged);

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
        BankruptcySettledForRules?.Invoke(result);
        Notifications.Notify(BankruptcySettled, handler => handler(result));
        return true;
    }

    private void Complete(PendingDebt debt, PaymentResult result)
    {
        Action<PaymentResult> observer = transientObserver;
        transientObserver = null;
        CurrentDebt = null;
        // Restore the suspended turn before the source operation continues.
        PublishDebtChanged();
        PublishResolution(debt, result, observer);
    }

    private void PublishDebtChanged()
    {
        DebtChangedForRules?.Invoke();
        Notifications.Notify(DebtChanged);
    }

    private void PublishResolution(PendingDebt debt, PaymentResult result, Action<PaymentResult> observer)
    {
        if (debt.Continuation.Kind != PaymentContinuationKind.None)
        {
            PaymentResolvedForRules?.Invoke(debt, result);
            Notifications.Notify(PaymentResolved, handler => handler(debt, result));
        }
        observer?.Invoke(result);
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
