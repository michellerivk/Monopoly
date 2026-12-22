using System;

public sealed class DebtSnapshot
{
    public DebtSnapshot(
        Guid decisionId, int debtorId, int? creditorId, int amount, PaymentReason reason,
        PaymentContinuation continuation)
    {
        DecisionId = decisionId;
        DebtorId = debtorId;
        CreditorId = creditorId;
        Amount = amount;
        Reason = reason;
        Continuation = continuation;
    }

    public Guid DecisionId { get; }
    public int DebtorId { get; }
    public int? CreditorId { get; }
    public int Amount { get; }
    public PaymentReason Reason { get; }
    public PaymentContinuation Continuation { get; }
}
