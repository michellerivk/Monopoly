using System;

public sealed class PaymentRequest
{
    public PlayerState Debtor { get; }
    public PlayerState Creditor { get; }
    public int Amount { get; }
    public PaymentReason Reason { get; }

    public PaymentRequest(PlayerState debtor, PlayerState creditor, int amount, PaymentReason reason)
    {
        Debtor = debtor ?? throw new ArgumentNullException(nameof(debtor));
        if (creditor == debtor) throw new ArgumentException("A player cannot owe themselves.", nameof(creditor));
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Creditor = creditor;
        Amount = amount;
        Reason = reason;
    }
}
