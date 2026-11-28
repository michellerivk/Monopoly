using System;

public sealed class PaymentContinuation
{
    public PaymentContinuation(
        PaymentContinuationKind kind, Guid sourceId)
    {
        Kind = kind;
        SourceId = sourceId;
    }

    public PaymentContinuationKind Kind { get; }
    public Guid SourceId { get; }
}
