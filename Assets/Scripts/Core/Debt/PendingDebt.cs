using System;

public sealed class PendingDebt
{
    public Guid DecisionId { get; }
    public PaymentRequest Payment { get; }
    public PaymentContinuation Continuation { get; }

    public PendingDebt(PaymentRequest payment, PaymentContinuation continuation, Guid decisionId)
    {
        Payment = payment;
        Continuation = continuation;
        DecisionId = decisionId;
    }
}
