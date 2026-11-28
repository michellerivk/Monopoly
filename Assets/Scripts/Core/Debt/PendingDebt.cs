using System;

public sealed class PendingDebt
{
    private Action<PaymentResult> completed;
    public Guid DecisionId { get; } = Guid.NewGuid();
    public PaymentRequest Payment { get; }

    public PendingDebt(PaymentRequest payment, Action<PaymentResult> completed)
    {
        Payment = payment;
        this.completed = completed;
    }

    internal void Complete(PaymentResult result)
    {
        Action<PaymentResult> callback = completed;
        completed = null;
        callback?.Invoke(result);
    }
}
